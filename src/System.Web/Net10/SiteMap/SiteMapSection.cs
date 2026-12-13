// 4.8's System.Web.Configuration.SiteMapSection (<system.web><siteMap>). This runtime reads <system.web> itself rather than through
// System.Configuration's section handlers, so GetAppSection() takes the <siteMap> element from the application's root web.config and
// deserializes it into this section, behind the provider 4.8's root web.config declares (AspNetXmlSiteMapProvider over web.sitemap),
// so <add>, <remove> and <clear/> in the application's <providers> work as they did. A missing <siteMap> gives 4.8's defaults.
using System.Collections.Specialized;
using System.Configuration;
using System.Configuration.Provider;
using System.IO;
using System.Web.Compilation;
using System.Web.Hosting;
using System.Xml;
using System.Xml.Linq;

namespace System.Web.Configuration {
  public sealed class SiteMapSection : ConfigurationSection {
    internal const string DefaultProviderName = "AspNetXmlSiteMapProvider";

    static readonly ConfigurationPropertyCollection _properties;
    static readonly ConfigurationProperty _propDefaultProvider =
      new("defaultProvider", typeof(string), DefaultProviderName, null, new StringValidator(1), ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propEnabled = new("enabled", typeof(bool), true, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propProviders = new("providers", typeof(ProviderSettingsCollection), null, ConfigurationPropertyOptions.None);

    static readonly object _appSectionLock = new();
    static SiteMapSection _appSection;

    SiteMapProviderCollection _siteMapProviders;
    string _sourceFile;

    static SiteMapSection() {
      _properties = new ConfigurationPropertyCollection { _propDefaultProvider, _propEnabled, _propProviders };
    }

    public SiteMapSection() { }

    protected override ConfigurationPropertyCollection Properties => _properties;

    [ConfigurationProperty("defaultProvider", DefaultValue = DefaultProviderName)]
    [StringValidator(MinLength = 1)]
    public string DefaultProvider {
      get => (string)base[_propDefaultProvider];
      set => base[_propDefaultProvider] = value;
    }

    [ConfigurationProperty("enabled", DefaultValue = true)]
    public bool Enabled {
      get => (bool)base[_propEnabled];
      set => base[_propEnabled] = value;
    }

    [ConfigurationProperty("providers")]
    public ProviderSettingsCollection Providers => (ProviderSettingsCollection)base[_propProviders];

    internal SiteMapProviderCollection ProvidersInternal {
      get {
        if (_siteMapProviders == null) {
          lock (this) {
            if (_siteMapProviders == null) {
              var siteMapProviders = new SiteMapProviderCollection();
              InstantiateProviders(Providers, siteMapProviders, typeof(SiteMapProvider));
              _siteMapProviders = siteMapProviders;
            }
          }
        }
        return _siteMapProviders;
      }
    }

    internal void ValidateDefaultProvider() {
      // make sure the specified provider has a provider entry in the collection
      if (!string.IsNullOrEmpty(DefaultProvider) && Providers[DefaultProvider] == null)
        throw new ConfigurationErrorsException(SiteMapSR.Format(SiteMapSR.Config_provider_must_exist, DefaultProvider), _sourceFile, 0);
    }

    // The application-level section, as 4.8's RuntimeConfig.GetAppConfig().SiteMap. Read once, as 4.8 did (a web.config
    // change restarted the application there).
    internal static SiteMapSection GetAppSection() {
      if (_appSection != null) return _appSection;
      lock (_appSectionLock) {
        return _appSection ??= Load();
      }
    }

    static SiteMapSection Load() {
      XElement appElement = null;
      string file = null;
      var root = HostingEnvironment.ApplicationPhysicalPath;
      if (root != null) {
        file = Path.Combine(root, "Web.config");
        if (!File.Exists(file)) file = Path.Combine(root, "web.config");
        if (File.Exists(file)) {
          try {
            appElement = XDocument.Load(file).Root?.Element("system.web")?.Element("siteMap");
          }
          catch (XmlException e) {
            throw new ConfigurationErrorsException(e.Message, e, file, e.LineNumber);
          }
        }
        else {
          file = null;
        }
      }

      // 4.8's root web.config <siteMap>, then the application's attributes and <providers> entries on top of it.
      var merged = new XElement("siteMap");
      var providers = new XElement("providers",
        new XElement("add",
          new XAttribute("name", DefaultProviderName),
          new XAttribute("description", SiteMapSR.XmlSiteMapProvider_Description),
          new XAttribute("type", typeof(XmlSiteMapProvider).AssemblyQualifiedName),
          new XAttribute("siteMapFile", "web.sitemap")));
      if (appElement != null) {
        foreach (var a in appElement.Attributes()) if (!a.IsNamespaceDeclaration) merged.Add(new XAttribute(a.Name.LocalName, a.Value));
        foreach (var child in appElement.Elements()) {
          if (child.Name.LocalName == "providers") providers.Add(child.Nodes());
          else merged.Add(new XElement(child.Name.LocalName, child.Attributes(), child.Nodes()));
        }
      }
      merged.AddFirst(providers);

      var section = new SiteMapSection { _sourceFile = file };
      try {
        using var reader = XmlReader.Create(new StringReader(merged.ToString(SaveOptions.DisableFormatting)));
        section.DeserializeSection(reader);
      }
      catch (ConfigurationErrorsException e) when (file != null && e.Filename == null) {
        throw new ConfigurationErrorsException(e.BareMessage, e, file, 0);
      }
      return section;
    }

    // 4.8's ProvidersHelper.InstantiateProviders / InstantiateProvider.
    static void InstantiateProviders(ProviderSettingsCollection configProviders, ProviderCollection providers, Type providerType) {
      foreach (ProviderSettings ps in configProviders) providers.Add(InstantiateProvider(ps, providerType));
    }

    static ProviderBase InstantiateProvider(ProviderSettings providerSettings, Type providerType) {
      try {
        var typeName = providerSettings.Type?.Trim();
        if (string.IsNullOrEmpty(typeName)) throw new ArgumentException(SiteMapSR.Provider_no_type_name);
        var t = BuildManager.GetType(typeName, true, true);
        if (!providerType.IsAssignableFrom(t)) throw new ArgumentException(SiteMapSR.Format(SiteMapSR.Provider_must_implement_type, providerType.ToString()));
        // 4.8's HttpRuntime.CreatePublicInstanceByWebObjectActivator.
        var provider = (ProviderBase)(HttpRuntime.WebObjectActivator?.GetService(t) ?? Activator.CreateInstance(t));
        var pars = providerSettings.Parameters;
        var cloneParams = new NameValueCollection(pars.Count, StringComparer.Ordinal);
        foreach (string key in pars) cloneParams[key] = pars[key];
        provider.Initialize(providerSettings.Name, cloneParams);
        return provider;
      }
      catch (Exception e) when (e is not ConfigurationException) {
        throw new ConfigurationErrorsException(e.Message, e);
      }
    }
  }
}
