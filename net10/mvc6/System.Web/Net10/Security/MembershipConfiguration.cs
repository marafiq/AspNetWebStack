// 4.8's <system.web><membership>, <roleManager> and <anonymousIdentification> sections, and ProvidersHelper. As with
// SiteMapSection, this runtime reads <system.web> itself: GetAppSection() takes the element from the application's root
// web.config and deserializes it into the 4.8 section class, over the providers 4.8's root web.config declares
// (AspNetSqlMembershipProvider, AspNetSqlRoleProvider), so <add>, <remove> and <clear/> in the application's <providers> work
// as they did. A missing element gives 4.8's defaults. These sections are application-level in 4.8 (MachineToApplication).
#nullable disable
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Configuration;
using System.Configuration.Provider;
using System.IO;
using System.Web.Compilation;
using System.Web.Hosting;
using System.Web.Security;
using System.Xml;
using System.Xml.Linq;

namespace System.Web.Security {
  public enum CookieProtection { None, Validation, Encryption, All }

  // 4.8's CookieProtectionHelper. In 4.8's default (4.5) crypto mode every value is encrypted and signed under a purpose whatever
  // the CookieProtection setting says; here MachineKey does the same. Values are URL-token encoded, as in 4.8.
  internal static class CookieProtectionHelper {
    internal static string Encode(CookieProtection cookieProtection, byte[] buf, string purpose)
      => HttpServerUtility.UrlTokenEncode(MachineKey.Protect(buf, purpose));

    internal static byte[] Decode(CookieProtection cookieProtection, string data, string purpose) {
      byte[] buf = HttpServerUtility.UrlTokenDecode(data);
      if (buf == null) return null;
      try { return MachineKey.Unprotect(buf, purpose); }
      catch (global::System.Security.Cryptography.CryptographicException) { return null; }
    }
  }
}

namespace System.Web.Configuration {
  public static class ProvidersHelper {
    public static ProviderBase InstantiateProvider(ProviderSettings providerSettings, Type providerType) {
      try {
        var typeName = providerSettings.Type?.Trim();
        if (string.IsNullOrEmpty(typeName)) throw new ArgumentException(MembershipSR.Provider_no_type_name);
        var t = BuildManager.GetType(typeName, true, true);
        if (!providerType.IsAssignableFrom(t)) throw new ArgumentException(MembershipSR.Format(MembershipSR.Provider_must_implement_type, providerType.ToString()));
        // 4.8's HttpRuntime.CreatePublicInstanceByWebObjectActivator.
        var provider = (ProviderBase)(HttpRuntime.WebObjectActivator?.GetService(t) ?? Activator.CreateInstance(t));
        var pars = providerSettings.Parameters;
        var cloneParams = new NameValueCollection(pars.Count, StringComparer.Ordinal);
        foreach (string key in pars) cloneParams[key] = pars[key];
        provider.Initialize(providerSettings.Name, cloneParams);
        return provider;
      }
      catch (Exception e) when (e is not ConfigurationException) {
        throw new ConfigurationErrorsException(e.Message, e, providerSettings.ElementInformation.Properties["type"]?.Source, providerSettings.ElementInformation.Properties["type"]?.LineNumber ?? 0);
      }
    }

    public static void InstantiateProviders(ProviderSettingsCollection configProviders, ProviderCollection providers, Type providerType) {
      foreach (ProviderSettings ps in configProviders) providers.Add(InstantiateProvider(ps, providerType));
    }
  }

  // Reads one application-level <system.web> element from the application's root web.config into its section class.
  internal static class AppConfigSections {
    internal static T Load<T>(string elementName, Func<T> create, IEnumerable<XElement> defaultProviders, Action<T, string> setSource) where T : ConfigurationSection {
      XElement appElement = null;
      string file = null;
      var root = HostingEnvironment.ApplicationPhysicalPath;
      if (root != null) {
        file = Path.Combine(root, "Web.config");
        if (!File.Exists(file)) file = Path.Combine(root, "web.config");
        if (File.Exists(file)) {
          try {
            appElement = XDocument.Load(file).Root?.Element("system.web")?.Element(elementName);
          }
          catch (XmlException e) {
            throw new ConfigurationErrorsException(e.Message, e, file, e.LineNumber);
          }
        }
        else {
          file = null;
        }
      }
      return FromElement(elementName, appElement, file, create, defaultProviders, setSource);
    }

    // The 4.8 root web.config's <providers> entries, then the application's attributes and <providers> changes on top of them.
    internal static T FromElement<T>(string elementName, XElement appElement, string file, Func<T> create, IEnumerable<XElement> defaultProviders, Action<T, string> setSource) where T : ConfigurationSection {
      var merged = new XElement(elementName);
      XElement providers = defaultProviders == null ? null : new XElement("providers", defaultProviders);
      var names = new HashSet<string>(StringComparer.Ordinal);
      if (providers != null) foreach (var a in providers.Elements("add")) names.Add((string)a.Attribute("name"));
      if (appElement != null) {
        foreach (var a in appElement.Attributes()) if (!a.IsNamespaceDeclaration) merged.Add(new XAttribute(a.Name.LocalName, a.Value));
        foreach (var child in appElement.Elements()) {
          if (child.Name.LocalName == "providers") {
            providers ??= new XElement("providers");
            foreach (var e in child.Elements()) {
              var name = (string)e.Attribute("name");
              switch (e.Name.LocalName) {
                case "clear": names.Clear(); break;
                // A <remove> of a 4.8 root provider this runtime does not have (WindowsTokenRoleProvider and the like) is a no-op.
                case "remove": if (name == null || !names.Remove(name)) continue; break;
                case "add": if (name != null) names.Add(name); break;
              }
              providers.Add(new XElement(e.Name.LocalName, e.Attributes(), e.Nodes()));
            }
          }
          else merged.Add(new XElement(child.Name.LocalName, child.Attributes(), child.Nodes()));
        }
      }
      if (providers != null) merged.AddFirst(providers);

      var section = create();
      setSource(section, file);
      try {
        using var reader = XmlReader.Create(new StringReader(merged.ToString(SaveOptions.DisableFormatting)));
        switch (section) {
          case MembershipSection m: m.Deserialize(reader); break;
          case RoleManagerSection r: r.Deserialize(reader); break;
          case AnonymousIdentificationSection a: a.Deserialize(reader); break;
          case ProfileSection p: p.Deserialize(reader); break;
          default: throw new NotSupportedException(typeof(T).FullName);
        }
      }
      catch (ConfigurationErrorsException e) when (file != null && e.Filename == null) {
        throw new ConfigurationErrorsException(e.BareMessage, e, file, 0);
      }
      return section;
    }
  }

  public sealed class MembershipSection : ConfigurationSection {
    internal const string DefaultProviderName = "AspNetSqlMembershipProvider";
    static readonly ConfigurationPropertyCollection _properties;
    static readonly ConfigurationProperty _propProviders = new("providers", typeof(ProviderSettingsCollection), null, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propDefaultProvider = new("defaultProvider", typeof(string), DefaultProviderName, null, new StringValidator(1), ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propUserIsOnlineTimeWindow = new("userIsOnlineTimeWindow", typeof(TimeSpan), TimeSpan.FromMinutes(15.0),
      new TimeSpanMinutesConverter(), new TimeSpanValidator(TimeSpan.FromMinutes(1), TimeSpan.MaxValue), ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propHashAlgorithmType = new("hashAlgorithmType", typeof(string), string.Empty, ConfigurationPropertyOptions.None);

    static MembershipSection() {
      _properties = new ConfigurationPropertyCollection { _propProviders, _propDefaultProvider, _propUserIsOnlineTimeWindow, _propHashAlgorithmType };
    }

    public MembershipSection() { }

    protected override ConfigurationPropertyCollection Properties => _properties;

    [ConfigurationProperty("providers")]
    public ProviderSettingsCollection Providers => (ProviderSettingsCollection)base[_propProviders];

    [ConfigurationProperty("defaultProvider", DefaultValue = DefaultProviderName)]
    [StringValidator(MinLength = 1)]
    public string DefaultProvider { get => (string)base[_propDefaultProvider]; set => base[_propDefaultProvider] = value; }

    [ConfigurationProperty("hashAlgorithmType", DefaultValue = "")]
    public string HashAlgorithmType { get => (string)base[_propHashAlgorithmType]; set => base[_propHashAlgorithmType] = value; }

    [ConfigurationProperty("userIsOnlineTimeWindow", DefaultValue = "00:15:00")]
    [TypeConverter(typeof(TimeSpanMinutesConverter))]
    [TimeSpanValidator(MinValueString = "00:01:00", MaxValueString = TimeSpanValidatorAttribute.TimeSpanMaxValue)]
    public TimeSpan UserIsOnlineTimeWindow { get => (TimeSpan)base[_propUserIsOnlineTimeWindow]; set => base[_propUserIsOnlineTimeWindow] = value; }

    internal string SourceFile { get; set; }

    static readonly object _lock = new();
    static MembershipSection _appSection;

    // 4.8's RuntimeConfig.GetAppConfig().Membership. Read once, as 4.8 did (a web.config change restarted the application there).
    internal static MembershipSection GetAppSection() {
      if (_appSection != null) return _appSection;
      lock (_lock) return _appSection ??= AppConfigSections.Load("membership", () => new MembershipSection(), DefaultProviders(), (s, f) => s.SourceFile = f);
    }

    internal static void ResetAppSection() { lock (_lock) _appSection = null; }

    static IEnumerable<XElement> DefaultProviders() {
      yield return new XElement("add",
        new XAttribute("name", DefaultProviderName),
        new XAttribute("type", typeof(SqlMembershipProvider).AssemblyQualifiedName),
        new XAttribute("connectionStringName", "LocalSqlServer"),
        new XAttribute("enablePasswordRetrieval", "false"),
        new XAttribute("enablePasswordReset", "true"),
        new XAttribute("requiresQuestionAndAnswer", "true"),
        new XAttribute("applicationName", "/"),
        new XAttribute("requiresUniqueEmail", "false"),
        new XAttribute("passwordFormat", "Hashed"),
        new XAttribute("maxInvalidPasswordAttempts", "5"),
        new XAttribute("minRequiredPasswordLength", "7"),
        new XAttribute("minRequiredNonalphanumericCharacters", "1"),
        new XAttribute("passwordAttemptWindow", "10"),
        new XAttribute("passwordStrengthRegularExpression", ""));
    }

    internal void Deserialize(XmlReader reader) => DeserializeSection(reader);
  }

  public sealed class RoleManagerSection : ConfigurationSection {
    internal const string DefaultProviderName = "AspNetSqlRoleProvider";
    static readonly ConfigurationPropertyCollection _properties;
    static readonly ConfigurationProperty _propEnabled = new("enabled", typeof(bool), false, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propUseCookies = new("cacheRolesInCookie", typeof(bool), false, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCookieName = new("cookieName", typeof(string), ".ASPXROLES", new WhiteSpaceTrimStringConverter(), new StringValidator(1), ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCookieTimeout = new("cookieTimeout", typeof(TimeSpan), TimeSpan.FromMinutes(30.0),
      new TimeSpanMinutesOrInfiniteConverter(), new PositiveTimeSpanValidator(), ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCookiePath = new("cookiePath", typeof(string), "/", new WhiteSpaceTrimStringConverter(), new StringValidator(1), ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCookieRequireSSL = new("cookieRequireSSL", typeof(bool), false, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCookieSlidingExpiration = new("cookieSlidingExpiration", typeof(bool), true, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCookieProtection = new("cookieProtection", typeof(CookieProtection), CookieProtection.All, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propDefaultProvider = new("defaultProvider", typeof(string), DefaultProviderName, null, new StringValidator(1), ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propProviders = new("providers", typeof(ProviderSettingsCollection), null, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCreatePersistentCookie = new("createPersistentCookie", typeof(bool), false, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propDomain = new("domain", typeof(string), null, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propMaxCachedResults = new("maxCachedResults", typeof(int), 25, ConfigurationPropertyOptions.None);

    static RoleManagerSection() {
      _properties = new ConfigurationPropertyCollection {
        _propEnabled, _propUseCookies, _propCookieName, _propCookieTimeout, _propCookiePath, _propCookieRequireSSL, _propCookieSlidingExpiration,
        _propCookieProtection, _propDefaultProvider, _propProviders, _propCreatePersistentCookie, _propDomain, _propMaxCachedResults,
      };
    }

    public RoleManagerSection() { }

    protected override ConfigurationPropertyCollection Properties => _properties;

    [ConfigurationProperty("enabled", DefaultValue = false)]
    public bool Enabled { get => (bool)base[_propEnabled]; set => base[_propEnabled] = value; }

    [ConfigurationProperty("createPersistentCookie", DefaultValue = false)]
    public bool CreatePersistentCookie { get => (bool)base[_propCreatePersistentCookie]; set => base[_propCreatePersistentCookie] = value; }

    [ConfigurationProperty("cacheRolesInCookie", DefaultValue = false)]
    public bool CacheRolesInCookie { get => (bool)base[_propUseCookies]; set => base[_propUseCookies] = value; }

    [ConfigurationProperty("cookieName", DefaultValue = ".ASPXROLES")]
    [TypeConverter(typeof(WhiteSpaceTrimStringConverter))]
    [StringValidator(MinLength = 1)]
    public string CookieName { get => (string)base[_propCookieName]; set => base[_propCookieName] = value; }

    [ConfigurationProperty("cookieTimeout", DefaultValue = "00:30:00")]
    [TypeConverter(typeof(TimeSpanMinutesOrInfiniteConverter))]
    [TimeSpanValidator(MinValueString = "00:00:00", MaxValueString = TimeSpanValidatorAttribute.TimeSpanMaxValue)]
    public TimeSpan CookieTimeout { get => (TimeSpan)base[_propCookieTimeout]; set => base[_propCookieTimeout] = value; }

    [ConfigurationProperty("cookiePath", DefaultValue = "/")]
    [TypeConverter(typeof(WhiteSpaceTrimStringConverter))]
    [StringValidator(MinLength = 1)]
    public string CookiePath { get => (string)base[_propCookiePath]; set => base[_propCookiePath] = value; }

    [ConfigurationProperty("cookieRequireSSL", DefaultValue = false)]
    public bool CookieRequireSSL { get => (bool)base[_propCookieRequireSSL]; set => base[_propCookieRequireSSL] = value; }

    [ConfigurationProperty("cookieSlidingExpiration", DefaultValue = true)]
    public bool CookieSlidingExpiration { get => (bool)base[_propCookieSlidingExpiration]; set => base[_propCookieSlidingExpiration] = value; }

    [ConfigurationProperty("cookieProtection", DefaultValue = CookieProtection.All)]
    public CookieProtection CookieProtection { get => (CookieProtection)base[_propCookieProtection]; set => base[_propCookieProtection] = value; }

    [ConfigurationProperty("defaultProvider", DefaultValue = DefaultProviderName)]
    [TypeConverter(typeof(WhiteSpaceTrimStringConverter))]
    [StringValidator(MinLength = 1)]
    public string DefaultProvider { get => (string)base[_propDefaultProvider]; set => base[_propDefaultProvider] = value; }

    [ConfigurationProperty("providers")]
    public ProviderSettingsCollection Providers => (ProviderSettingsCollection)base[_propProviders];

    [ConfigurationProperty("domain")]
    public string Domain { get => (string)base[_propDomain]; set => base[_propDomain] = value; }

    [ConfigurationProperty("maxCachedResults", DefaultValue = 25)]
    public int MaxCachedResults { get => (int)base[_propMaxCachedResults]; set => base[_propMaxCachedResults] = value; }

    internal string SourceFile { get; set; }

    static readonly object _lock = new();
    static RoleManagerSection _appSection;

    internal static RoleManagerSection GetAppSection() {
      if (_appSection != null) return _appSection;
      lock (_lock) return _appSection ??= AppConfigSections.Load("roleManager", () => new RoleManagerSection(), DefaultProviders(), (s, f) => s.SourceFile = f);
    }

    internal static void ResetAppSection() { lock (_lock) _appSection = null; }

    // 4.8's root web.config also declares AspNetWindowsTokenRoleProvider; this runtime has no WindowsTokenRoleProvider.
    static IEnumerable<XElement> DefaultProviders() {
      yield return new XElement("add",
        new XAttribute("name", DefaultProviderName),
        new XAttribute("type", typeof(SqlRoleProvider).AssemblyQualifiedName),
        new XAttribute("connectionStringName", "LocalSqlServer"),
        new XAttribute("applicationName", "/"));
    }

    internal void Deserialize(XmlReader reader) => DeserializeSection(reader);
  }

  public sealed class AnonymousIdentificationSection : ConfigurationSection {
    static readonly ConfigurationPropertyCollection _properties;
    static readonly ConfigurationProperty _propEnabled = new("enabled", typeof(bool), false, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCookieName = new("cookieName", typeof(string), ".ASPXANONYMOUS", null, new StringValidator(1), ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCookieTimeout = new("cookieTimeout", typeof(TimeSpan), TimeSpan.FromMinutes(100000.0),
      new TimeSpanMinutesOrInfiniteConverter(), new PositiveTimeSpanValidator(), ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCookiePath = new("cookiePath", typeof(string), "/", null, new StringValidator(1), ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCookieRequireSSL = new("cookieRequireSSL", typeof(bool), false, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCookieSlidingExpiration = new("cookieSlidingExpiration", typeof(bool), true, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCookieProtection = new("cookieProtection", typeof(CookieProtection), CookieProtection.Validation, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propCookieless = new("cookieless", typeof(HttpCookieMode), HttpCookieMode.UseCookies, ConfigurationPropertyOptions.None);
    static readonly ConfigurationProperty _propDomain = new("domain", typeof(string), null, ConfigurationPropertyOptions.None);

    static AnonymousIdentificationSection() {
      _properties = new ConfigurationPropertyCollection {
        _propEnabled, _propCookieName, _propCookieTimeout, _propCookiePath, _propCookieRequireSSL, _propCookieSlidingExpiration,
        _propCookieProtection, _propCookieless, _propDomain,
      };
    }

    public AnonymousIdentificationSection() { }

    protected override ConfigurationPropertyCollection Properties => _properties;

    [ConfigurationProperty("enabled", DefaultValue = false)]
    public bool Enabled { get => (bool)base[_propEnabled]; set => base[_propEnabled] = value; }

    [ConfigurationProperty("cookieName", DefaultValue = ".ASPXANONYMOUS")]
    [StringValidator(MinLength = 1)]
    public string CookieName { get => (string)base[_propCookieName]; set => base[_propCookieName] = value; }

    [ConfigurationProperty("cookieTimeout", DefaultValue = "69.10:40:00")]
    [TimeSpanValidator(MinValueString = "00:00:00", MaxValueString = TimeSpanValidatorAttribute.TimeSpanMaxValue)]
    [TypeConverter(typeof(TimeSpanMinutesOrInfiniteConverter))]
    public TimeSpan CookieTimeout { get => (TimeSpan)base[_propCookieTimeout]; set => base[_propCookieTimeout] = value; }

    [ConfigurationProperty("cookiePath", DefaultValue = "/")]
    [StringValidator(MinLength = 1)]
    public string CookiePath { get => (string)base[_propCookiePath]; set => base[_propCookiePath] = value; }

    [ConfigurationProperty("cookieRequireSSL", DefaultValue = false)]
    public bool CookieRequireSSL { get => (bool)base[_propCookieRequireSSL]; set => base[_propCookieRequireSSL] = value; }

    [ConfigurationProperty("cookieSlidingExpiration", DefaultValue = true)]
    public bool CookieSlidingExpiration { get => (bool)base[_propCookieSlidingExpiration]; set => base[_propCookieSlidingExpiration] = value; }

    [ConfigurationProperty("cookieProtection", DefaultValue = CookieProtection.Validation)]
    public CookieProtection CookieProtection { get => (CookieProtection)base[_propCookieProtection]; set => base[_propCookieProtection] = value; }

    [ConfigurationProperty("cookieless", DefaultValue = HttpCookieMode.UseCookies)]
    public HttpCookieMode Cookieless { get => (HttpCookieMode)base[_propCookieless]; set => base[_propCookieless] = value; }

    [ConfigurationProperty("domain")]
    public string Domain { get => (string)base[_propDomain]; set => base[_propDomain] = value; }

    internal string SourceFile { get; set; }

    static readonly object _lock = new();
    static AnonymousIdentificationSection _appSection;

    internal static AnonymousIdentificationSection GetAppSection() {
      if (_appSection != null) return _appSection;
      lock (_lock) return _appSection ??= AppConfigSections.Load("anonymousIdentification", () => new AnonymousIdentificationSection(), null, (s, f) => s.SourceFile = f);
    }

    internal static void ResetAppSection() { lock (_lock) _appSection = null; }

    internal void Deserialize(XmlReader reader) => DeserializeSection(reader);
  }
}
