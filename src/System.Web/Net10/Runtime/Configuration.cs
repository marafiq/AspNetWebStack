// Web.config on .NET 10: each folder's web.config is read with System.Configuration (the same section classes as 4.8),
// over a generated machine.config that declares the sections 4.8's machine.config declared. GetSection(name, path) walks from the
// path's folder up to the application root, as 4.8's configuration hierarchy did; appSettings merge parent to child.
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Web.Hosting;

namespace System.Web.Configuration {
  public static class WebConfigurationManager {
    static readonly ConcurrentDictionary<string, System.Configuration.Configuration> _files = new(StringComparer.OrdinalIgnoreCase);
    static readonly Lazy<string> _machineConfig = new(WriteMachineConfig);

    static string AppRoot => HostingEnvironment.ApplicationPhysicalPath;

    static string WriteMachineConfig() {
      const string cm = "System.Configuration.ConfigurationManager";
      var ignore = $"System.Configuration.IgnoreSection, {cm}";
      var ignored = new[] { "system.webServer", "runtime", "system.codedom", "system.net", "system.serviceModel", "system.transactions", "system.data",
        "system.diagnostics", "system.xml.serialization", "system.web.extensions", "mscorlib", "startup", "uri", "satelliteassemblies", "windows", "system.identityModel",
        "system.identityModel.services", "system.runtime.caching", "system.runtime.serialization", "system.serviceModel.activation", "system.data.dataset", "location" };
      var sb = new Text.StringBuilder("<?xml version=\"1.0\"?><configuration><configSections>");
      sb.Append($"<section name=\"appSettings\" type=\"System.Configuration.AppSettingsSection, {cm}\" restartOnExternalChanges=\"false\" requirePermission=\"false\" />");
      sb.Append($"<section name=\"connectionStrings\" type=\"System.Configuration.ConnectionStringsSection, {cm}\" requirePermission=\"false\" />");
      foreach (var s in ignored) if (s != "location") sb.Append($"<section name=\"{s}\" type=\"{ignore}\" allowLocation=\"true\" allowDefinition=\"Everywhere\" />");
      sb.Append(SystemWebConfig.Declarations());
      sb.Append("</configSections>").Append(SystemWebConfig.DefaultsXml).Append("</configuration>");
      var path = Path.Combine(Compilation.BuildManager.CodegenDirectory, "machine.config");
      File.WriteAllText(path, sb.ToString());
      return path;
    }

    // machine.config holds 4.8's root web.config settings too.
    internal static string MachineConfigurationFilePath => _machineConfig.Value;
    internal static string RootWebConfigurationFilePath => _machineConfig.Value;

    static System.Configuration.Configuration Open(string webConfigPath) => _files.GetOrAdd(webConfigPath, p =>
      ConfigurationManager.OpenMappedExeConfiguration(new ExeConfigurationFileMap(_machineConfig.Value) { ExeConfigFilename = p }, ConfigurationUserLevel.None));

    // web.config files from the application root down to the folder of virtualPath.
    internal static List<string> Chain(string virtualPath) {
      var list = new List<string>();
      var root = AppRoot;
      if (root == null) return list;
      var dir = root;
      if (!string.IsNullOrEmpty(virtualPath)) {
        var physical = HostingEnvironment.MapPath(VirtualPathUtility.ToAbsolute(virtualPath));
        if (physical != null) dir = Directory.Exists(physical) ? physical : Path.GetDirectoryName(physical);
      }
      var full = Path.GetFullPath(dir); root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar);
      for (var d = full; d != null && d.StartsWith(root, StringComparison.OrdinalIgnoreCase); d = Path.GetDirectoryName(d)) {
        var f = Path.Combine(d, "web.config");
        if (!File.Exists(f)) f = Path.Combine(d, "Web.config");
        if (File.Exists(f)) list.Insert(0, f);
        if (d.Length <= root.Length) break;
      }
      return list;
    }

    public static NameValueCollection AppSettings => (NameValueCollection)GetSection("appSettings");
    public static ConnectionStringSettingsCollection ConnectionStrings => ((ConnectionStringsSection)GetSection("connectionStrings"))?.ConnectionStrings ?? new ConnectionStringSettingsCollection();
    public static object GetSection(string sectionName) => GetSection(sectionName, CurrentPath);
    // During Application_Start the context hides Request (as 4.8's integrated pipeline did); configuration then reads the app root.
    static string CurrentPath => HttpContext.Current is { HideRequestResponse: false } c ? c.Request.Path : null;
    public static object GetWebApplicationSection(string sectionName) => GetSection(sectionName, "~/");

    public static object GetSection(string sectionName, string path) {
      if (string.Equals(sectionName, "system.web/siteMap", StringComparison.OrdinalIgnoreCase)) return SiteMapSection.GetAppSection();
      if (string.Equals(sectionName, "system.web/membership", StringComparison.OrdinalIgnoreCase)) return MembershipSection.GetAppSection();
      if (string.Equals(sectionName, "system.web/roleManager", StringComparison.OrdinalIgnoreCase)) return RoleManagerSection.GetAppSection();
      if (string.Equals(sectionName, "system.web/anonymousIdentification", StringComparison.OrdinalIgnoreCase)) return AnonymousIdentificationSection.GetAppSection();
      if (string.Equals(sectionName, "system.web/profile", StringComparison.OrdinalIgnoreCase)) return ProfileSection.GetAppSection();
      if (SystemWebConfig.Handles(sectionName)) return SystemWebConfig.GetSection(sectionName, path, Chain(path));
      var chain = Chain(path);
      if (sectionName == "appSettings") {
        var merged = new NameValueCollection(StringComparer.OrdinalIgnoreCase);
        foreach (var f in chain)
          if (Open(f).GetSection("appSettings") is AppSettingsSection s) foreach (KeyValueConfigurationElement e in s.Settings) merged[e.Key] = e.Value;
        return merged;
      }
      for (var i = chain.Count - 1; i >= 0; i--) {
        var section = Open(chain[i]).GetSection(sectionName);
        if (section is DefaultSection && LegacyHandlerType(section) is { } handlerType)
          return _legacy.GetOrAdd(sectionName + "|" + string.Join("|", chain), _ => CreateLegacy(sectionName, handlerType, chain));
        if (section != null && (section.ElementInformation.IsPresent || i == 0)) return section is IgnoreSection ? null : section;
      }
      return null;
    }

    // Sections declared with a .NET 1.x-style IConfigurationSectionHandler (Elmah, log4net, ...): the configuration object model
    // returns them as DefaultSection; 4.8's runtime configuration called the handler instead, from the root web.config down,
    // passing each level the result of the level above.
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, object> _legacy = new(StringComparer.OrdinalIgnoreCase);

    static Type LegacyHandlerType(ConfigurationSection section) {
      var typeName = section.SectionInformation.Type;
      if (string.IsNullOrEmpty(typeName)) return null;
      var t = Type.GetType(typeName, an => AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == an.Name) ?? System.Reflection.Assembly.Load(an), null, false);
      return t != null && typeof(IConfigurationSectionHandler).IsAssignableFrom(t) ? t : null;
    }

    static object CreateLegacy(string sectionName, Type handlerType, List<string> chain) {
      object result = null;
      foreach (var file in chain) {
        var section = Open(file).GetSection(sectionName);
        if (section == null || !section.ElementInformation.IsPresent) continue;
        var raw = section.SectionInformation.GetRawXml();
        if (string.IsNullOrEmpty(raw)) continue;
        var doc = new System.Xml.XmlDocument();
        doc.LoadXml(raw);
        var handler = (IConfigurationSectionHandler)Activator.CreateInstance(handlerType, true);
        result = handler.Create(result, null, doc.DocumentElement);
      }
      return result;
    }

    public static System.Configuration.Configuration OpenWebConfiguration(string path) => OpenWebConfiguration(path, null);
    public static System.Configuration.Configuration OpenWebConfiguration(string path, string site) => OpenWebConfiguration(path, site, null);
    public static System.Configuration.Configuration OpenWebConfiguration(string path, string site, string locationSubPath) => OpenWebConfiguration(path, site, locationSubPath, null);
    public static System.Configuration.Configuration OpenWebConfiguration(string path, string site, string locationSubPath, string server) {
      var chain = Chain(path ?? "~/");
      return chain.Count > 0 ? Open(chain[^1]) : ConfigurationManager.OpenMachineConfiguration();
    }
    public static System.Configuration.Configuration OpenWebConfiguration(string path, string site, string locationSubPath, string server, string userName, string password) => OpenWebConfiguration(path, site, locationSubPath, server);
    public static System.Configuration.Configuration OpenWebConfiguration(string path, string site, string locationSubPath, string server, IntPtr userToken) => OpenWebConfiguration(path, site, locationSubPath, server);
    public static System.Configuration.Configuration OpenMappedWebConfiguration(WebConfigurationFileMap fileMap, string path) => OpenWebConfiguration(path);
    public static System.Configuration.Configuration OpenMappedWebConfiguration(WebConfigurationFileMap fileMap, string path, string site) => OpenWebConfiguration(path);
    public static System.Configuration.Configuration OpenMappedWebConfiguration(WebConfigurationFileMap fileMap, string path, string site, string locationSubPath) => OpenWebConfiguration(path);
    public static System.Configuration.Configuration OpenMachineConfiguration() => ConfigurationManager.OpenMachineConfiguration();
    public static System.Configuration.Configuration OpenMachineConfiguration(string locationSubPath) => ConfigurationManager.OpenMachineConfiguration();
    public static System.Configuration.Configuration OpenMachineConfiguration(string locationSubPath, string server) => ConfigurationManager.OpenMachineConfiguration();
    public static System.Configuration.Configuration OpenMachineConfiguration(string locationSubPath, string server, string userName, string password) => ConfigurationManager.OpenMachineConfiguration();
    public static System.Configuration.Configuration OpenMachineConfiguration(string locationSubPath, string server, IntPtr userToken) => ConfigurationManager.OpenMachineConfiguration();
    public static System.Configuration.Configuration OpenMappedMachineConfiguration(ConfigurationFileMap fileMap) => ConfigurationManager.OpenMappedMachineConfiguration(fileMap);
    public static System.Configuration.Configuration OpenMappedMachineConfiguration(ConfigurationFileMap fileMap, string locationSubPath) => ConfigurationManager.OpenMappedMachineConfiguration(fileMap);
  }
}

namespace System.Web.Configuration {
  using System.Configuration.Internal;
  using System.Reflection;

  // 4.8's HttpRuntime replaced System.Configuration's config system with the web one, so ConfigurationManager.AppSettings,
  // ConnectionStrings and GetSection (used by EF, OWIN, logging and most libraries) read web.config, not an exe's .config file.
  internal sealed class HttpConfigurationSystem : IInternalConfigSystem {
    static bool _installed;
    public static void EnsureInit() {
      if (_installed) return;
      _installed = true;
      var set = typeof(ConfigurationManager).GetMethod("SetConfigurationSystem", BindingFlags.Static | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("System.Configuration.ConfigurationManager.SetConfigurationSystem was not found.");
      set.Invoke(null, new object[] { new HttpConfigurationSystem(), true });
    }
    public object GetSection(string configKey) => WebConfigurationManager.GetSection(configKey);
    public void RefreshConfig(string sectionName) { }
    public bool SupportsUserConfig => false;
  }
}
