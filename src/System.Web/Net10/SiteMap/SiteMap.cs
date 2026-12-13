// 4.8's System.Web.SiteMap: the static entry point to the providers configured in <system.web><siteMap>, plus
// SiteMapProviderCollection, SiteMapResolveEventHandler and SiteMapResolveEventArgs (all in SiteMap.cs in the reference source).
// The configuration comes from SiteMapSection.GetAppSection(), which reads the application's web.config.
using System.Configuration.Provider;
using System.Web.Configuration;

namespace System.Web {
  public static class SiteMap {
    internal const string SectionName = "system.web/siteMap";

    static SiteMapProviderCollection _providers;
    static SiteMapProvider _provider;
    static readonly object _lockObject = new();

    static bool _configEnabledEvaluated;
    static bool _enabled;

    public static SiteMapNode CurrentNode => Provider.CurrentNode;

    public static bool Enabled {
      get {
        if (!_configEnabledEvaluated) {
          var config = SiteMapSection.GetAppSection();
          _enabled = config != null && config.Enabled;
          _configEnabledEvaluated = true;
        }
        return _enabled;
      }
    }

    public static SiteMapProvider Provider {
      get {
        Initialize();
        return _provider;
      }
    }

    public static SiteMapProviderCollection Providers {
      get {
        Initialize();
        return _providers;
      }
    }

    public static SiteMapNode RootNode {
      get {
        var rootProvider = Provider.RootProvider;
        var rootNode = rootProvider.RootNode;
        if (rootNode == null) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.SiteMapProvider_Invalid_RootNode, ((ProviderBase)rootProvider).Name));
        return rootNode;
      }
    }

    public static event SiteMapResolveEventHandler SiteMapResolve {
      add => Provider.SiteMapResolve += value;
      remove => Provider.SiteMapResolve -= value;
    }

    static void Initialize() {
      if (_providers != null) return;
      lock (_lockObject) {
        if (_providers != null) return;
        var config = SiteMapSection.GetAppSection();
        if (config == null) {
          _providers = new SiteMapProviderCollection();
          return;
        }
        if (!config.Enabled) throw new InvalidOperationException(SiteMapSR.Format(SiteMapSR.SiteMap_feature_disabled, SectionName));
        config.ValidateDefaultProvider();
        var providers = config.ProvidersInternal;
        _provider = providers[config.DefaultProvider];
        providers.SetReadOnly();
        _providers = providers;
      }
    }
  }

  public sealed class SiteMapProviderCollection : ProviderCollection {
    public override void Add(ProviderBase provider) {
      if (provider == null) throw new ArgumentNullException(nameof(provider));
      if (provider is not SiteMapProvider siteMapProvider)
        throw new ArgumentException(SiteMapSR.Format(SiteMapSR.Provider_must_implement_the_interface, provider.GetType().Name, typeof(SiteMapProvider).Name), nameof(provider));
      Add(siteMapProvider);
    }

    public void Add(SiteMapProvider provider) {
      if (provider == null) throw new ArgumentNullException(nameof(provider));
      base.Add(provider);
    }

    public void AddArray(SiteMapProvider[] providerArray) {
      if (providerArray == null) throw new ArgumentNullException(nameof(providerArray));
      foreach (var provider in providerArray) {
        if (this[provider.Name] != null) throw new ArgumentException(SiteMapSR.Format(SiteMapSR.SiteMapProvider_Multiple_Providers_With_Identical_Name, provider.Name));
        Add(provider);
      }
    }

    public new SiteMapProvider this[string name] => (SiteMapProvider)base[name];
  }

  public delegate SiteMapNode SiteMapResolveEventHandler(object sender, SiteMapResolveEventArgs e);

  public class SiteMapResolveEventArgs : EventArgs {
    readonly HttpContext _context;
    readonly SiteMapProvider _provider;

    public SiteMapResolveEventArgs(HttpContext context, SiteMapProvider provider) {
      _context = context;
      _provider = provider;
    }

    public SiteMapProvider Provider => _provider;

    public HttpContext Context => _context;
  }
}
