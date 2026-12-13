// 4.8's page output cache on .NET 10. OutputCacheSupport.Apply is Page.InitOutputCache (what MVC's [OutputCache] runs through
// its OutputCachedPage), with <outputCacheSettings> profiles and <outputCache enableOutputCache>. OutputCacheModule is 4.8's
// OutputCacheModule: on UpdateRequestCache it stores responses the cache policy marks as server-cacheable, keyed by path and
// the VaryByParam/VaryByHeader/VaryByCustom values; on ResolveRequestCache it serves a stored copy and ends the request.
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Configuration.Provider;
using System.Web.Caching;
using System.Web.Hosting;
using System.Web.UI;
using System.Xml.Linq;
using Microsoft.AspNetCore.SystemWebAdapters.Features;

namespace System.Web.Net10 {
  public static class OutputCacheSupport {
    static readonly char[] _varySeparator = { ';' };

    sealed record Profile(bool Enabled, int Duration, string VaryByContentEncoding, string VaryByHeader, string VaryByCustom, string VaryByParam, string VaryByControl, bool NoStore, OutputCacheLocation Location);

    static readonly Lazy<(bool Enabled, Dictionary<string, Profile> Profiles)> _config = new(() => {
      var profiles = new Dictionary<string, Profile>(StringComparer.OrdinalIgnoreCase);
      bool enabled = true;
      try {
        var root = HostingEnvironment.ApplicationPhysicalPath;
        var file = Path.Combine(root, "Web.config");
        if (!File.Exists(file)) file = Path.Combine(root, "web.config");
        var caching = File.Exists(file) ? XDocument.Load(file).Root?.Element("system.web")?.Element("caching") : null;
        if ((string)caching?.Element("outputCache")?.Attribute("enableOutputCache") is { } e) enabled = bool.Parse(e);
        foreach (var add in caching?.Element("outputCacheSettings")?.Element("outputCacheProfiles")?.Elements("add") ?? Enumerable.Empty<XElement>()) {
          string A(string n) => (string)add.Attribute(n);
          profiles[A("name")] = new Profile(A("enabled") is { } en ? bool.Parse(en) : true, A("duration") is { } d ? int.Parse(d) : -1,
            A("varyByContentEncoding"), A("varyByHeader"), A("varyByCustom"), A("varyByParam"), A("varyByControl"),
            A("noStore") is { } ns && bool.Parse(ns), A("location") is { } l ? Enum.Parse<OutputCacheLocation>(l, true) : (OutputCacheLocation)(-1));
        }
      } catch { }
      return (enabled, profiles);
    });

    static string Null(string s) => string.IsNullOrEmpty(s) ? null : s;

    public static void Apply(HttpContext context, OutputCacheParameters cacheSettings) {
      ArgumentNullException.ThrowIfNull(cacheSettings);
      if (!_config.Value.Enabled) return;
      Profile profile = null;
      if (!string.IsNullOrEmpty(cacheSettings.CacheProfile)) {
        if (!_config.Value.Profiles.TryGetValue(cacheSettings.CacheProfile, out profile))
          throw new HttpException(SR.GetString(SR.CacheProfile_Not_Found, cacheSettings.CacheProfile));
        if (!profile.Enabled) return;
      }
      var cache = context.Response.Cache;
      var location = (OutputCacheLocation)(-1);
      int duration = 0;
      string varyByContentEncoding = null, varyByHeader = null, varyByCustom = null, varyByParam = null, varyByControl = null;
      bool noStore = false;
      if (profile != null) {
        duration = profile.Duration;
        varyByContentEncoding = Null(profile.VaryByContentEncoding); varyByHeader = Null(profile.VaryByHeader); varyByCustom = Null(profile.VaryByCustom);
        varyByParam = Null(profile.VaryByParam); varyByControl = Null(profile.VaryByControl);
        noStore = profile.NoStore; location = profile.Location;
        if (string.Equals(varyByParam, "none", StringComparison.OrdinalIgnoreCase)) varyByParam = null;
        if (string.Equals(varyByControl, "none", StringComparison.OrdinalIgnoreCase)) varyByControl = null;
      }
      if (cacheSettings.IsParameterSet(OutputCacheParameter.Duration)) duration = cacheSettings.Duration;
      if (cacheSettings.IsParameterSet(OutputCacheParameter.VaryByContentEncoding)) varyByContentEncoding = cacheSettings.VaryByContentEncoding;
      if (cacheSettings.IsParameterSet(OutputCacheParameter.VaryByHeader)) varyByHeader = cacheSettings.VaryByHeader;
      if (cacheSettings.IsParameterSet(OutputCacheParameter.VaryByCustom)) varyByCustom = cacheSettings.VaryByCustom;
      if (cacheSettings.IsParameterSet(OutputCacheParameter.VaryByControl)) varyByControl = cacheSettings.VaryByControl;
      if (cacheSettings.IsParameterSet(OutputCacheParameter.VaryByParam)) varyByParam = cacheSettings.VaryByParam;
      if (cacheSettings.IsParameterSet(OutputCacheParameter.NoStore)) noStore = cacheSettings.NoStore;
      if (cacheSettings.IsParameterSet(OutputCacheParameter.Location)) location = cacheSettings.Location;
      if (location == (OutputCacheLocation)(-1)) location = OutputCacheLocation.Any;

      if (location != OutputCacheLocation.None) {
        if ((profile == null || profile.Duration == -1) && !cacheSettings.IsParameterSet(OutputCacheParameter.Duration))
          throw new HttpException(SR.GetString(SR.Missing_output_cache_attr, "duration"));
        if ((profile == null || (profile.VaryByParam == null && profile.VaryByControl == null)) &&
            !cacheSettings.IsParameterSet(OutputCacheParameter.VaryByParam) && !cacheSettings.IsParameterSet(OutputCacheParameter.VaryByControl))
          throw new HttpException(SR.GetString(SR.Missing_output_cache_attr, "varyByParam"));
      }

      if (noStore) cache.SetNoStore();
      HttpCacheability cacheability;
      switch (location) {
        case OutputCacheLocation.Any: cacheability = HttpCacheability.Public; break;
        case OutputCacheLocation.Server: cacheability = HttpCacheability.ServerAndNoCache; break;
        case OutputCacheLocation.ServerAndClient: cacheability = HttpCacheability.ServerAndPrivate; break;
        case OutputCacheLocation.Client: cacheability = HttpCacheability.Private; break;
        case OutputCacheLocation.Downstream: cacheability = HttpCacheability.Public; cache.SetNoServerCaching(); break;
        case OutputCacheLocation.None: cacheability = HttpCacheability.NoCache; break;
        default: throw new ArgumentOutOfRangeException(nameof(cacheSettings), SR.GetString(SR.Invalid_cache_settings_location));
      }
      cache.SetCacheability(cacheability);
      if (location == OutputCacheLocation.None) return;
      cache.SetExpires(context.Timestamp.AddSeconds(duration));
      cache.SetMaxAge(new TimeSpan(0, 0, duration));
      cache.SetValidUntilExpires(true);
      cache.SetLastModified(context.Timestamp);
      if (location == OutputCacheLocation.Client) return;
      if (varyByContentEncoding != null) foreach (var s in varyByContentEncoding.Split(_varySeparator)) cache.VaryByContentEncodings[s.Trim()] = true;
      if (varyByHeader != null) foreach (var s in varyByHeader.Split(_varySeparator)) cache.VaryByHeaders[s.Trim()] = true;
      if (location == OutputCacheLocation.Downstream) return;
      if (varyByCustom != null) cache.SetVaryByCustom(varyByCustom);
      if (string.IsNullOrEmpty(varyByParam) && string.IsNullOrEmpty(varyByControl)) cache.VaryByParams.IgnoreParams = true;
      else {
        if (!string.IsNullOrEmpty(varyByParam)) foreach (var s in varyByParam.Split(_varySeparator)) cache.VaryByParams[s.Trim()] = true;
        if (!string.IsNullOrEmpty(varyByControl)) foreach (var s in varyByControl.Split(_varySeparator)) cache.VaryByParams[s.Trim()] = true;
      }
    }
  }

  // 4.8's OutputCacheModule. Keys are 4.8's: "a2" (GET and HEAD) or "a1" (POST) and the lower-cased path; under that key sits
  // either the response or, when it varies, a CachedVary naming what it varies by, which gives the key of the response. Entries go
  // to the output cache provider HttpApplication.GetOutputCacheProviderName names (Add/Get/Set/Remove, as 4.8's
  // OutputCache.InsertResponse/Get) or, for "AspNetInternalProvider", to an in-memory store that honours the response's live
  // cache dependencies and sliding expiration.
  public sealed class OutputCacheModule : IHttpModule {
    const string KeyPrefixPost = "a1";
    const string KeyPrefixGet = "a2";
    const string KeyPrefixDependencies = "aD";
    const string NullVaryByValue = "+n+";
    const string ErrorVaryByValue = "+e+";

    static readonly HashSet<string> _skipHeaders = new(StringComparer.OrdinalIgnoreCase) {
      "Set-Cookie", "Cache-Control", "Expires", "Content-Length", "Date", "Last-Modified", "Vary", "Server", "Transfer-Encoding",
    };
    const long MaxBody = 4 * 1024 * 1024;

    public void Init(HttpApplication app) {
      app.ResolveRequestCache += OnEnter;
      app.UpdateRequestCache += OnLeave;
    }
    public void Dispose() { }

    // ------------------------------------------------------------------ stores
    sealed class Slot {
      public object Value; public DateTime UtcAbsoluteExpiry; public TimeSpan Sliding; public DateTime UtcSlidingExpiry;
    }

    // The "AspNetInternalProvider" store (4.8 used HttpRuntime.Cache's internal cache).
    static class Internal {
      static readonly ConcurrentDictionary<string, Slot> _items = new(StringComparer.Ordinal);

      public static object Get(string key) {
        if (!_items.TryGetValue(key, out var slot)) return null;
        var now = DateTime.UtcNow;
        if (now >= slot.UtcAbsoluteExpiry || (slot.Sliding > TimeSpan.Zero && now >= slot.UtcSlidingExpiry) ||
            (slot.Value is OutputCacheEntry { Dependency: { HasChanged: true } })) {
          Remove(key);
          return null;
        }
        if (slot.Sliding > TimeSpan.Zero) slot.UtcSlidingExpiry = now + slot.Sliding;
        return slot.Value;
      }

      public static object Add(string key, object value) {
        var existing = Get(key);
        if (existing != null) return existing;
        var slot = _items.GetOrAdd(key, _ => new Slot { Value = value, UtcAbsoluteExpiry = DateTime.MaxValue });
        return ReferenceEquals(slot.Value, value) ? null : slot.Value;
      }

      public static void Insert(string key, object value, DateTime utcAbsoluteExpiry, TimeSpan sliding) {
        var slot = new Slot { Value = value, UtcAbsoluteExpiry = utcAbsoluteExpiry, Sliding = sliding, UtcSlidingExpiry = DateTime.UtcNow + sliding };
        _items.AddOrUpdate(key, slot, (_, old) => { (old.Value as OutputCacheEntry)?.Dependency?.Dispose(); return slot; });
      }

      public static void Remove(string key) {
        if (_items.TryRemove(key, out var slot)) (slot.Value as OutputCacheEntry)?.Dependency?.Dispose();
      }

      // Removing a path's CachedVary makes its varied responses unreachable (4.8 tied them with a cache key dependency).
      public static void RemoveVaried(string baseKey) {
        foreach (var key in _items.Keys) if (key.Length > baseKey.Length && key.StartsWith(baseKey, StringComparison.Ordinal) && key[baseKey.Length] == 'H') Remove(key);
      }
    }

    // Live file dependencies of entries held by a provider, by their "aD"+uniqueID key (4.8 kept them in the internal cache).
    static readonly ConcurrentDictionary<string, CacheDependency> _providerDependencies = new(StringComparer.Ordinal);

    // 4.8's OutputCache.HasDependencyChanged: an entry from a provider is stale when its files changed since it was stored.
    static bool HasDependencyChanged(OutputCacheEntry oce) {
      var depKey = oce.DependenciesKey;
      if (depKey == null) return false;
      if (_providerDependencies.TryGetValue(depKey, out var live)) {
        if (!live.HasChanged) return false;
        _providerDependencies.TryRemove(depKey, out _);
        live.Dispose();
        return true;
      }
      var dep = new CacheDependency(oce.Dependencies ?? Array.Empty<string>());
      if (string.Equals(dep.GetUniqueID(), depKey.Substring(KeyPrefixDependencies.Length), StringComparison.Ordinal)) {
        if (!_providerDependencies.TryAdd(depKey, dep)) dep.Dispose();
        return false;
      }
      dep.Dispose();
      return true;
    }

    static object Get(OutputCacheProvider provider, string key) {
      if (provider == null) return Internal.Get(key);
      var result = provider.Get(key);
      if (result is OutputCacheEntry oce && HasDependencyChanged(oce)) {
        provider.Remove(key);
        return null;
      }
      return result;
    }

    static void Remove(OutputCacheProvider provider, string key) {
      if (provider == null) Internal.Remove(key); else provider.Remove(key);
    }

    // 4.8's OutputCache.InsertResponse.
    static void InsertResponse(OutputCacheProvider provider, string cachedVaryKey, CachedVary cachedVary, string entryKey, OutputCacheEntry entry,
                               CacheDependency dependencies, DateTime absExp, TimeSpan slidingExp) {
      if (provider != null) {
        bool canUseProvider = entry.ValidationCallbacks.All(cb => cb.Key.Method.IsStatic && cb.Key.Target == null)
                              && slidingExp == Cache.NoSlidingExpiration
                              && (dependencies == null || OutputCache.IsFileDependency(dependencies));
        if (!canUseProvider) throw new ProviderException(CachingSR.Format(CachingSR.Provider_does_not_support_policy_for_responses, provider.Name));
      }
      if (cachedVary != null) {
        var inCache = (CachedVary)(provider == null ? Internal.Add(cachedVaryKey, cachedVary) : provider.Add(cachedVaryKey, cachedVary, Cache.NoAbsoluteExpiration));
        if (inCache != null) {
          if (!cachedVary.Equals(inCache)) {
            if (provider == null) { Internal.Remove(cachedVaryKey); Internal.Insert(cachedVaryKey, cachedVary, DateTime.MaxValue, TimeSpan.Zero); }
            else provider.Set(cachedVaryKey, cachedVary, Cache.NoAbsoluteExpiration);
          }
          else cachedVary = inCache;
        }
        entry.CachedVaryId = cachedVary.CachedVaryId;
      }
      if (provider == null) {
        entry.Dependency = dependencies;
        Internal.Insert(entryKey, entry, absExp, slidingExp == Cache.NoSlidingExpiration ? TimeSpan.Zero : slidingExp);
        return;
      }
      if (dependencies != null) {
        entry.DependenciesKey = KeyPrefixDependencies + dependencies.GetUniqueID();
        entry.Dependencies = dependencies.GetFileDependencies();
      }
      provider.Set(entryKey, entry, absExp);
      if (dependencies != null && !_providerDependencies.TryAdd(entry.DependenciesKey, dependencies)) dependencies.Dispose();
    }

    // HttpResponse.RemoveOutputCacheItem(path, providerName): with no provider name, from the internal cache and every provider.
    internal static void RemoveItem(string path, string providerName) {
      foreach (var key in new[] { KeyPrefixGet + path.ToLowerInvariant(), KeyPrefixPost + path.ToLowerInvariant() }) {
        if (providerName == null) {
          Internal.Remove(key);
          Internal.RemoveVaried(key);
          if (OutputCache.Providers is { } providers) foreach (OutputCacheProvider p in providers) p.Remove(key);
        }
        else OutputCache.GetProviderByName(providerName).Remove(key);
      }
    }

    // ------------------------------------------------------------------ keys
    static string BaseKey(HttpRequest r) => (r.HttpMethod == "POST" ? KeyPrefixPost : KeyPrefixGet) + r.Path.ToLowerInvariant();

    // 4.8's CreateOutputCachedItemKey for a CachedVary: H(eaders) Q(uery) F(orm) C(ustom) D(ata) E(ncoding).
    static string VariedKey(HttpContext context, string baseKey, CachedVary vary) {
      var r = context.Request;
      bool post = r.HttpMethod == "POST";
      var sb = new StringBuilder(baseKey);
      for (int j = 0; j <= 2; j++) {
        string[] names = null;
        System.Collections.Specialized.NameValueCollection col = null;
        bool all = false;
        if (j == 0) {
          sb.Append('H');
          names = vary.Headers;
          col = r.Headers;
        }
        else {
          sb.Append(j == 1 ? 'Q' : 'F');
          var source = j == 1 ? r.QueryString : post ? r.Form : null;
          if (source != null && !vary.IgnoreParams) {
            if (vary.Params != null) { names = vary.Params; col = source.Count > 0 ? source : null; }
            else { all = true; col = source; }
          }
        }
        if (all) names = col.Count > 0 ? col.AllKeys.Where(k => k != null).Select(k => k.ToLowerInvariant()).OrderBy(k => k, StringComparer.Ordinal).ToArray() : null;
        if (names == null) continue;
        foreach (var name in names) sb.Append('N').Append(name).Append('V').Append(col?[name] ?? NullVaryByValue);
      }
      sb.Append('C');
      if (vary.Custom != null) {
        string value;
        try {
          value = context.ApplicationInstance != null ? context.ApplicationInstance.GetVaryByCustomString(context, vary.Custom)
                : string.Equals(vary.Custom, "browser", StringComparison.OrdinalIgnoreCase) ? r.Browser.Type : null;
          value ??= NullVaryByValue;
        }
        catch (Exception) { value = ErrorVaryByValue; }
        sb.Append('N').Append(vary.Custom).Append('V').Append(value);
      }
      sb.Append('D');
      // VaryByParam="*" on a POST without form fields: 4.8 hashed the body; such responses aren't cached here.
      if (post && !vary.IgnoreParams && vary.Params == null && r.Form.Count == 0 && r.ContentLength != 0) return null;
      sb.Append('E');
      return sb.ToString();
    }

    // ------------------------------------------------------------------ ResolveRequestCache
    void OnEnter(object source, EventArgs e) {
      var app = (HttpApplication)source;
      var context = app.Context;
      var request = context.Request;
      if (request.HttpMethod is not ("GET" or "HEAD" or "POST")) return;
      var provider = OutputCache.GetProvider(context);
      var key = BaseKey(request);
      var item = Get(provider, key);
      if (item == null) return;
      var cachedVary = item as CachedVary;
      if (cachedVary != null) {
        var variedKey = VariedKey(context, key, cachedVary);
        if (variedKey == null) return;
        key = variedKey;
        item = Get(provider, key);
        if (item is not OutputCacheEntry found || found.CachedVaryId != cachedVary.CachedVaryId) {
          if (item != null) Remove(provider, key);
          return;
        }
      }
      if (item is not OutputCacheEntry entry) return;
      if (cachedVary == null && !entry.IgnoreParams && (request.HttpMethod == "POST" || request.QueryString.Count > 0)) return;
      if (DateTime.UtcNow >= entry.UtcAbsoluteExpiry) { Remove(provider, key); return; }

      // Without a validation policy the client may ask for a fresh response (4.8: Cache-Control no-cache/no-store, Pragma no-cache).
      if (!entry.ValidUntilExpires && entry.ValidationCallbacks.Count == 0) {
        if (request.Headers["Cache-Control"] is { } cc && (cc.Contains("no-cache", StringComparison.OrdinalIgnoreCase) || cc.Contains("no-store", StringComparison.OrdinalIgnoreCase))) return;
        if (request.Headers["Pragma"] is { } pragma && pragma.Contains("no-cache", StringComparison.OrdinalIgnoreCase)) return;
      }

      foreach (var cb in entry.ValidationCallbacks) {
        var status = HttpValidationStatus.Valid;
        cb.Key(context, cb.Value, ref status);
        if (status == HttpValidationStatus.Invalid) { Remove(provider, key); return; }
        if (status == HttpValidationStatus.IgnoreThisRequest) return;
      }

      var response = context.Response;
      response.Clear();
      response.StatusCode = entry.StatusCode;
      if (entry.StatusDescription != null) response.StatusDescription = entry.StatusDescription;
      foreach (var h in entry.HeaderElements) {
        if (string.Equals(h.Name, "Content-Type", StringComparison.OrdinalIgnoreCase)) response.ContentType = h.Value;
        else response.AppendHeader(h.Name, h.Value);
      }
      var cache = response.Cache;
      cache.SetCacheability(entry.Cacheability);
      if (entry.UtcExpires != DateTime.MinValue) cache.SetExpires(entry.UtcExpires);
      if (entry.MaxAge > TimeSpan.Zero) {
        var remaining = entry.UtcExpires != DateTime.MinValue ? entry.UtcExpires - DateTime.UtcNow : entry.MaxAge;
        cache.SetMaxAge(remaining < entry.MaxAge ? (remaining > TimeSpan.Zero ? new TimeSpan(remaining.Ticks / TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond) : TimeSpan.Zero) : entry.MaxAge);
      }
      if (entry.UtcLastModified != DateTime.MinValue) cache.SetLastModified(entry.UtcLastModified);
      foreach (var h in entry.VaryHeaders ?? Array.Empty<string>()) cache.VaryByHeaders[h] = true;
      if (entry.IgnoreParams) cache.VaryByParams.IgnoreParams = true;
      else if (cachedVary?.Params != null) foreach (var p in cachedVary.Params) cache.VaryByParams[p] = true;
      if (request.HttpMethod != "HEAD") foreach (var element in entry.ResponseElements) OutputCacheUtility.WriteElement(response, context, element);
      app.CompleteRequest();
    }

    // ------------------------------------------------------------------ UpdateRequestCache
    void OnLeave(object source, EventArgs e) {
      var context = ((HttpApplication)source).Context;
      var request = context.Request;
      var response = context.Response;
      if (request.HttpMethod is not ("GET" or "POST") || response.StatusCode != 200) return;
      var cache = response.Cache;
      var cacheability = cache.GetCacheability();
      if (cacheability is not (HttpCacheability.Public or HttpCacheability.ServerAndPrivate or HttpCacheability.ServerAndNoCache)) return;
      if (cache.GetNoServerCaching() || cache.GetNoStore()) return;
      if (response.Cookies.Count > 0) return;
      var maxAge = cache.GetMaxAge();
      var expires = cache.GetExpires();
      bool sliding = cache.HasSlidingExpiration();
      if (expires == DateTime.MinValue && maxAge <= TimeSpan.Zero) return;
      var headers = cache.VaryByHeaders.GetHeaders();
      if (headers != null && headers.Contains("*")) return;
      var varyParams = cache.VaryByParams;
      var paramList = varyParams.GetParams();
      bool acceptsParams = varyParams.IgnoreParams || paramList is { Length: > 0 };
      if (!acceptsParams && (request.HttpMethod == "POST" || request.QueryString.Count > 0)) return;

      var now = DateTime.UtcNow;
      DateTime absExp = Cache.NoAbsoluteExpiration;
      TimeSpan slidingExp = Cache.NoSlidingExpiration;
      if (sliding) slidingExp = maxAge > TimeSpan.Zero ? maxAge : expires - now;
      else if (maxAge > TimeSpan.Zero) absExp = now + maxAge;
      else absExp = expires;
      if (sliding ? slidingExp <= TimeSpan.Zero : absExp <= now) return;

      string[] varyByParams = varyParams.IgnoreParams ? null : paramList is { Length: > 0 } ? paramList : null;
      var custom = cache.GetVaryByCustom();
      var baseKey = BaseKey(request);
      string entryKey = baseKey;
      CachedVary cachedVary = null;
      if (headers is { Length: > 0 } || varyByParams != null || custom != null) {
        bool allParams = varyByParams is { Length: 1 } && varyByParams[0] == "*";
        cachedVary = new CachedVary {
          Headers = headers is { Length: > 0 } ? headers : null,
          Params = varyByParams == null || allParams ? null : varyByParams.Select(p => p.ToLowerInvariant()).ToArray(),
          IgnoreParams = varyByParams == null,
          Custom = custom,
        };
        entryKey = VariedKey(context, baseKey, cachedVary);
        if (entryKey == null) return;
      }

      try { response.Output.Flush(); } catch (Exception) { return; }
      var body = ((Microsoft.AspNetCore.Http.HttpContext)context).Features.Get<IHttpResponseCaptureFeature>()?.GetBufferedContent();
      if (body == null || body.Length > MaxBody) return;

      var entry = new OutputCacheEntry {
        StatusCode = response.StatusCode, StatusDescription = response.StatusDescription, UtcExpires = expires, UtcLastModified = cache.GetUtcLastModified(),
        Cacheability = cacheability, MaxAge = maxAge, VaryHeaders = headers ?? Array.Empty<string>(), IgnoreParams = varyParams.IgnoreParams,
        ValidUntilExpires = cache.IsValidUntilExpires(), UtcAbsoluteExpiry = absExp,
        ValidationCallbacks = new List<KeyValuePair<HttpCacheValidateHandler, object>>(cache.ValidationCallbacks),
      };
      if (response.ContentType != null) entry.HeaderElements.Add(new HeaderElement("Content-Type", response.ContentType));
      foreach (var name in response.Headers.AllKeys) {
        if (name == null || _skipHeaders.Contains(name) || string.Equals(name, "Content-Type", StringComparison.OrdinalIgnoreCase)) continue;
        foreach (var v in response.Headers.GetValues(name) ?? Array.Empty<string>()) entry.HeaderElements.Add(new HeaderElement(name, v));
      }
      entry.ResponseElements.Add(new MemoryResponseElement(body, body.Length));

      var provider = OutputCache.GetProvider(context);
      var dependencies = OutputCacheUtility.CreateCacheDependency(response);
      try {
        InsertResponse(provider, baseKey, cachedVary, entryKey, entry, dependencies, absExp, slidingExp);
      }
      catch {
        dependencies?.Dispose();
        throw;
      }
    }
  }
}
