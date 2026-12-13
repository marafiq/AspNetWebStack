// Ported from the .NET Framework 4.8 reference source (System.Web/Configuration/HttpCapabilitiesEvaluator.cs).
// HttpCapabilitiesProvider is the extension point for Request.Browser (HttpCapabilitiesBase.BrowserCapabilitiesProvider or
// <browserCaps provider="...">); HttpCapabilitiesDefaultProvider is 4.8's evaluator of the <browserCaps> section.
// Changes from 4.8:
//  - The browser definitions come from BrowserCapabilitiesFactory (the built-in .browser data), or from a registered
//    IBrowserCapabilitiesFactory that derives from BrowserCapabilitiesFactoryBase; App_Browsers files are not compiled.
//  - The legacy <browserCaps> <filter>/<case> rules that AddRuleList receives are kept but not evaluated (4.8's CapabilitiesRule
//    engine is not ported); <use var="..."> dependencies still take part in the cache key.
//  - Request.ClientTarget (<clientTarget> aliases) is not applied to the user agent.
//  - Results are cached in a MemoryCache owned by the provider instead of the ASP.NET internal cache.
#nullable disable

using System.Collections;
using System.Globalization;
using System.Text;
using System.Threading;
using Microsoft.Extensions.Caching.Memory;

namespace System.Web.Configuration;

public abstract class HttpCapabilitiesProvider
{
    public abstract HttpBrowserCapabilities GetBrowserCapabilities(HttpRequest request);
}

public class HttpCapabilitiesDefaultProvider : HttpCapabilitiesProvider
{
    internal ArrayList _rule;
    internal Hashtable _variables;
    internal Type _resultType;
    internal TimeSpan _cachetime;
    internal string _cacheKeyPrefix;

    private int _userAgentCacheKeyLength;
    private static int _idCounter;
    private static readonly object _disableOptimisticCachingSingleton = new object();
    private const int _defaultUserAgentCacheKeyLength = 64;
    private string _browserCapabilitiesProviderType = null;
    private HttpCapabilitiesProvider _browserCapabilitiesProvider = null;
    private readonly MemoryCache _cache = new MemoryCache(new MemoryCacheOptions());

    private static readonly BrowserCapabilitiesFactory s_factory = new BrowserCapabilitiesFactory();

    // Set by System.Web: the evaluator built from the application's <browserCaps> sections (4.8's RuntimeConfig.GetAppConfig().BrowserCaps).
    internal static Func<HttpCapabilitiesDefaultProvider> AppConfigResolver;

    public int UserAgentCacheKeyLength
    {
        get => _userAgentCacheKeyLength;
        set => _userAgentCacheKeyLength = value;
    }

    public Type ResultType
    {
        get => _resultType;
        set => _resultType = value;
    }

    public TimeSpan CacheTime
    {
        get => _cachetime;
        set => _cachetime = value;
    }

    internal string BrowserCapabilitiesProviderType
    {
        get => _browserCapabilitiesProviderType;
        set => _browserCapabilitiesProviderType = value;
    }

    internal HttpCapabilitiesProvider BrowserCapabilitiesProvider
    {
        get
        {
            if (_browserCapabilitiesProvider == null)
            {
                if (BrowserCapabilitiesProviderType != null)
                {
                    Type t = HttpCapabilitiesSectionHandler.ResolveType(BrowserCapabilitiesProviderType) ?? Type.GetType(BrowserCapabilitiesProviderType, true, true);
                    _browserCapabilitiesProvider = (HttpCapabilitiesProvider)Activator.CreateInstance(t);
                }
            }
            return _browserCapabilitiesProvider;
        }
        set => _browserCapabilitiesProvider = value;
    }

    public HttpCapabilitiesDefaultProvider() : this(AppConfigResolver?.Invoke())
    {
        HttpCapabilitiesDefaultProvider appConfig = AppConfigResolver?.Invoke();
        if (appConfig != null)
        {
            _userAgentCacheKeyLength = appConfig.UserAgentCacheKeyLength;
        }
        else
        {
            // 4.8's machine.config <browserCaps> declared <result type="System.Web.HttpBrowserCapabilities" />.
            _resultType = typeof(HttpBrowserCapabilities);
        }
        if (_userAgentCacheKeyLength == 0)
        {
            _userAgentCacheKeyLength = _defaultUserAgentCacheKeyLength;
        }
    }

    public HttpCapabilitiesDefaultProvider(HttpCapabilitiesDefaultProvider parent)
    {
        int id = Interlocked.Increment(ref _idCounter);
        _cacheKeyPrefix = "e" + id.ToString(CultureInfo.InvariantCulture);

        if (parent == null)
        {
            ClearParent();
        }
        else
        {
            _rule = parent._rule;

            if (parent._variables == null)
                _variables = null;
            else
                _variables = new Hashtable(parent._variables);

            _cachetime = parent._cachetime;
            _resultType = parent._resultType;
        }

        AddDependency(string.Empty);
    }

    internal BrowserCapabilitiesFactoryBase BrowserCapFactory => s_factory;

    // remove inheritance for <result inherit="false" />
    internal void ClearParent()
    {
        _rule = null;
        _cachetime = TimeSpan.FromSeconds(60); // one minute default expiry
        _variables = new Hashtable();
        _resultType = typeof(HttpCapabilitiesBase);
    }

    // add a dependency when we encounter a <use var="HTTP_ACCEPT_LANGUAGE" as="lang" />
    public void AddDependency(string variable)
    {
        if (variable.Equals("HTTP_USER_AGENT"))
            variable = string.Empty;

        _variables[variable] = true;
    }

    // sets the set of rules (kept, not evaluated: see the header)
    public virtual void AddRuleList(ArrayList ruleList)
    {
        if (ruleList.Count == 0)
            return;

        ArrayList rules = _rule != null ? new ArrayList(_rule) : new ArrayList();
        rules.AddRange(ruleList);
        _rule = rules;
    }

    internal static string GetUserAgent(HttpRequest request)
    {
        // 4.8 replaced the user agent with the one of the <clientTarget> alias named by Request.ClientTarget; not ported.
        string userAgent = request.UserAgent;

        // Protect against attacks with long User-Agent headers
        if (userAgent != null && userAgent.Length > 512)
        {
            userAgent = userAgent.Substring(0, 512);
        }

        return userAgent;
    }

    private void CacheBrowserCapResult(ref HttpCapabilitiesBase result)
    {
        // Use the previously cached browserCap object if an identical browserCap is found.
        if (result.Capabilities == null)
        {
            return;
        }

        StringBuilder builder = new StringBuilder("h");
        foreach (object key in result.Capabilities.Keys)
        {
            string attribute = key as string;
            // Ignore useragent that is stored with empty key.
            if (string.IsNullOrEmpty(attribute))
            {
                continue;
            }

            if (result.Capabilities[attribute] is string value)
            {
                builder.Append(attribute);
                builder.Append('$');
                builder.Append(value);
                builder.Append('$');
            }
        }
        string hashKey = builder.ToString();

        if (_cache.Get(hashKey) is HttpCapabilitiesBase newResult)
        {
            result = newResult;
        }
        else
        {
            // cache it and respect cachetime
            _cache.Set(hashKey, result, new MemoryCacheEntryOptions { SlidingExpiration = PositiveCacheTime });
        }
    }

    private TimeSpan PositiveCacheTime => _cachetime > TimeSpan.Zero ? _cachetime : TimeSpan.FromTicks(1);

    public override HttpBrowserCapabilities GetBrowserCapabilities(HttpRequest request)
    {
        return (HttpBrowserCapabilities)Evaluate(request);
    }

    // Actually computes the browser capabilities
    internal HttpCapabilitiesBase Evaluate(HttpRequest request)
    {
        HttpCapabilitiesBase result;

        // 1) grab UA and do optimistic cache lookup (if UA is in dependency list)
        string userAgent = GetUserAgent(request);
        string userAgentCacheKey = userAgent;

        // Trim the useragent string based on <browserCaps> config
        int keyLength = UserAgentCacheKeyLength > 0 ? UserAgentCacheKeyLength : _defaultUserAgentCacheKeyLength;
        if (userAgentCacheKey != null && userAgentCacheKey.Length > keyLength)
        {
            userAgentCacheKey = userAgentCacheKey.Substring(0, keyLength);
        }

        bool doFullCacheKeyLookup = false;
        string optimisticCacheKey = _cacheKeyPrefix + "o" + userAgentCacheKey;
        object optimisticCacheResult = _cache.Get(optimisticCacheKey);

        // optimize for common case (desktop browser)
        result = optimisticCacheResult as HttpCapabilitiesBase;
        if (result != null)
        {
            return result;
        }

        // 1.1) optimistic cache entry could tell us to do full cache lookup
        if (optimisticCacheResult == _disableOptimisticCachingSingleton)
        {
            doFullCacheKeyLookup = true;
        }
        else
        {
            // cache it and respect _cachetime
            result = EvaluateFinal(request, true);

            // Optimized cache key is disabled if the request matches any headers defined within identifications.
            if (result.UseOptimizedCacheKey)
            {
                CacheBrowserCapResult(ref result);
                _cache.Set(optimisticCacheKey, result, new MemoryCacheEntryOptions { SlidingExpiration = PositiveCacheTime });
                return result;
            }
        }

        // 2) mobile UA, never-seen UA or custom dependencies: build the full key from the dependencies and matched headers.
        IDictionaryEnumerator de = _variables.GetEnumerator();
        StringBuilder sb = new StringBuilder(_cacheKeyPrefix);
        sb.Append('f');

        while (de.MoveNext())
        {
            string key = (string)de.Key;
            string value;

            if (key.Length == 0)
            {
                value = userAgent;
            }
            else
            {
                try
                {
                    value = request.ServerVariables[key];
                }
                catch (InvalidOperationException)
                {
                    value = request.Headers[key.StartsWith("HTTP_", StringComparison.OrdinalIgnoreCase) ? key.Substring(5).Replace('_', '-') : key];
                }
            }

            if (value != null)
            {
                sb.Append(value);
            }
        }

        sb.Append(BrowserCapabilitiesFactoryBase.GetBrowserCapKey(BrowserCapFactory.InternalGetMatchedHeaders(), request));
        string fullCacheKey = sb.ToString();

        if (userAgent == null || doFullCacheKeyLookup)
        {
            result = _cache.Get(fullCacheKey) as HttpCapabilitiesBase;

            if (result != null)
                return result;
        }

        result = EvaluateFinal(request, false);

        CacheBrowserCapResult(ref result);

        _cache.Set(fullCacheKey, result, new MemoryCacheEntryOptions { SlidingExpiration = PositiveCacheTime });
        _cache.Set(optimisticCacheKey, _disableOptimisticCachingSingleton, new MemoryCacheEntryOptions { SlidingExpiration = PositiveCacheTime });

        return result;
    }

    internal HttpCapabilitiesBase EvaluateFinal(HttpRequest request, bool onlyEvaluateUserAgent)
    {
        // 4.8 used the factory compiled from the .browser files; an application-registered IBrowserCapabilitiesFactory that
        // derives from BrowserCapabilitiesFactoryBase takes that place here.
        BrowserCapabilitiesFactoryBase factory =
            request.Request.HttpContext.RequestServices?.GetService(typeof(Microsoft.AspNetCore.SystemWebAdapters.Features.IBrowserCapabilitiesFactory)) as BrowserCapabilitiesFactoryBase
            ?? BrowserCapFactory;
        HttpBrowserCapabilities browserCaps = factory.GetHttpBrowserCapabilities(request);

        // 4.8 evaluated the <browserCaps> rules (_rule) here, and disabled the optimized cache key when they set
        // isMobileDevice to true; see the header.

        // create the new type
        HttpCapabilitiesBase result = (HttpCapabilitiesBase)Activator.CreateInstance(_resultType ?? typeof(HttpBrowserCapabilities), nonPublic: true);
        result.InitInternal(browserCaps);

        return result;
    }
}
