// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Globalization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SystemWebAdapters;
using Microsoft.AspNetCore.SystemWebAdapters.Features;
using Microsoft.Extensions.DependencyInjection;

namespace System.Web.Configuration;

public partial class HttpCapabilitiesBase
{
    private readonly HttpContextCore _context;

    private FeatureReference<IHttpBrowserCapabilityFeature> _capability;

    private protected HttpCapabilitiesBase(HttpContextCore context)
    {
        _context = context;
        _capability = FeatureReference<IHttpBrowserCapabilityFeature>.Default;
    }

    // System.Web 4.8 public constructor: an object not tied to a request, filled by InitInternal or through Capabilities.
    public HttpCapabilitiesBase()
        : this(new Microsoft.AspNetCore.Http.DefaultHttpContext())
    {
        _ownsContext = true;
    }

    private readonly bool _ownsContext;
    private static HttpCapabilitiesProvider? _browserCapabilitiesProvider;

    // System.Web 4.8: when set, Request.Browser comes from this provider (ahead of <browserCaps provider="...">).
    public static HttpCapabilitiesProvider? BrowserCapabilitiesProvider
    {
        get => _browserCapabilitiesProvider;
        set => _browserCapabilitiesProvider = value;
    }

    // Set by System.Web: the provider named by <system.web><browserCaps provider="..."> (null when none is configured).
    internal static Func<HttpCapabilitiesProvider?>? ConfiguredProviderResolver;

    // Request.Browser: HttpCapabilitiesBase.BrowserCapabilitiesProvider, else the configured provider, else null (built-in caps).
    internal static HttpBrowserCapabilities? GetBrowserCapabilitiesFromProvider(HttpRequest request)
    {
        var provider = BrowserCapabilitiesProvider ?? ConfiguredProviderResolver?.Invoke();
        return provider?.GetBrowserCapabilities(request);
    }

    // 4.8: copies the evaluated capabilities into the object of the <browserCaps> result type, then calls Init().
    internal void InitInternal(HttpBrowserCapabilities browserCaps)
    {
        _capabilities = browserCaps._capabilities;
        _browsers = browserCaps._browsers;
        _useOptimizedCacheKey = browserCaps._useOptimizedCacheKey;
        if (_ownsContext && _capabilities?[string.Empty] is string userAgent)
        {
            _context.Request.Headers.UserAgent = userAgent;
        }

        Init();
    }

    private IHttpBrowserCapabilityFeature Capability
    {
        get
        {
            if (_capability.Fetch(_context.Features) is { } existing)
            {
                return existing;
            }

            if (_capabilities is { Count: > 0 })
            {
                return new DictionaryCapabilities(_capabilities);
            }

            var factory = _context.RequestServices?.GetService<IBrowserCapabilitiesFactory>() ?? new BrowserCapabilitiesFactory();
            return _capability.Update(_context.Features, factory.Create(_context.Request));
        }
    }

    private System.Collections.IDictionary? _capabilities;

    // System.Web 4.8 public surface: the raw capability dictionary.
    public System.Collections.IDictionary Capabilities
    {
        get => _capabilities ??= new System.Collections.Hashtable(StringComparer.OrdinalIgnoreCase);
        set => _capabilities = value;
    }

    internal void SetCapabilityFeature(IHttpBrowserCapabilityFeature feature)
    {
        _capabilities = null;
        _capability.Update(_context.Features, feature);
    }

    private sealed class DictionaryCapabilities(System.Collections.IDictionary values) : IHttpBrowserCapabilityFeature
    {
        public string? this[string key] => values.Contains(key) ? values[key] as string : null;
    }

    public string? Browser => Capability["browser"];

    public string? Version => Capability["version"];

    public int MajorVersion => GetInt("majorversion");

    public double MinorVersion => GetDouble("minorversion");

    public string? Platform => Capability["platform"];

    public bool Crawler => GetBoolean("crawler");

    public bool Cookies => GetBoolean("cookies");

    public string? Type => Capability["type"];

    public virtual string? PreferredRequestEncoding => Capability["preferredRequestEncoding"];

    public virtual string? this[string key] => Capability[key];

    public Version EcmaScriptVersion => GetVersion("ecmascriptversion");

    public Version MSDomVersion => GetVersion("msdomversion");

    public Version W3CDomVersion => GetVersion("w3cdomversion");

    public virtual bool SupportsCallback => GetBoolean("supportsCallback");

    public virtual bool IsMobileDevice => GetBoolean("isMobileDevice");

    private int GetInt(string key) => int.TryParse(Capability[key], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? result : throw new HttpUnhandledException($"Invalid string from browser capabilities '{key}'");

    private bool GetBoolean(string key) => bool.TryParse(Capability[key], out var result) && result;

    private double GetDouble(string key)
    {
        const NumberStyles Style = NumberStyles.Float | NumberStyles.AllowDecimalPoint;

        var value = Capability[key];

        if (value is not null)
        {
            if (double.TryParse(value, Style, CultureInfo.InvariantCulture, out var result))
            {
                return result;
            }

            // Handle if there's more than one decimal i.e. .4.1 -> .4
            var firstDecimal = value.IndexOf('.', StringComparison.Ordinal);

            if (firstDecimal != -1)
            {
                var nextDecimal = value.IndexOf('.', firstDecimal + 1);

                if (nextDecimal != -1)
                {
                    if (double.TryParse(value.AsSpan()[..nextDecimal], Style, CultureInfo.InvariantCulture, out var result2))
                    {
                        return result2;
                    }
                }
            }
        }

        throw new HttpUnhandledException($"Invalid string from browser capabilities '{key}'");
    }

    private Version GetVersion(string key)
    {
        var result = Capability[key];
        if (result is not null)
        {
            return new Version(result);
        }
        else
        {
            throw new ArgumentNullException(nameof(key));
        }
    }
}
