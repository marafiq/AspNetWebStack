// <system.web> on .NET 10. The generated machine.config (WebConfigurationManager) declares <system.web> as 4.8's machine.config
// did: a SystemWebSectionGroup whose sections are the 4.8 section classes of this assembly, followed by the <system.web>
// defaults of 4.8's machine.config and root web.config (trust levels, compilation assemblies and expression builders, pages
// namespaces and controls, httpModules, ...). OpenWebConfiguration(...).GetSection("system.web/...") is answered by
// System.Configuration from those declarations.
//
// WebConfigurationManager.GetSection("system.web/...", path) is answered here, the way 4.8's configuration hierarchy built a
// section for a path: starting from the machine-level defaults, each level is applied over its parent (Reset(parent), then
// DeserializeSection) - every web.config from the application root down to the path's folder, and every <location path="...">
// whose target contains the path, ordered by the depth of its target and then of the file that holds it. The result is
// read-only and cached per section and set of levels, as 4.8 cached a path's config record.
#nullable disable
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Hosting;
using System.Xml;
using System.Xml.Linq;

namespace System.Web.Configuration {
    internal static class SystemWebConfig {
        const string SystemWeb = "system.web";
        const string Cm = "System.Configuration.ConfigurationManager";

        // <system.web> sections declared with a section class of this assembly, as 4.8's machine.config declared them.
        static readonly (string Name, Type Type)[] s_sections = {
            ("anonymousIdentification", typeof(AnonymousIdentificationSection)),
            ("authentication", typeof(AuthenticationSection)),
            ("authorization", typeof(AuthorizationSection)),
            ("clientTarget", typeof(ClientTargetSection)),
            ("compilation", typeof(CompilationSection)),
            ("customErrors", typeof(CustomErrorsSection)),
            ("deployment", typeof(DeploymentSection)),
            ("fullTrustAssemblies", typeof(FullTrustAssembliesSection)),
            ("globalization", typeof(GlobalizationSection)),
            ("healthMonitoring", typeof(HealthMonitoringSection)),
            ("hostingEnvironment", typeof(HostingEnvironmentSection)),
            ("httpCookies", typeof(HttpCookiesSection)),
            ("httpHandlers", typeof(HttpHandlersSection)),
            ("httpModules", typeof(HttpModulesSection)),
            ("httpRuntime", typeof(HttpRuntimeSection)),
            ("identity", typeof(IdentitySection)),
            ("machineKey", typeof(MachineKeySection)),
            ("membership", typeof(MembershipSection)),
            ("pages", typeof(PagesSection)),
            ("partialTrustVisibleAssemblies", typeof(PartialTrustVisibleAssembliesSection)),
            ("processModel", typeof(ProcessModelSection)),
            ("profile", typeof(ProfileSection)),
            ("roleManager", typeof(RoleManagerSection)),
            ("securityPolicy", typeof(SecurityPolicySection)),
            ("sessionPageState", typeof(SessionPageStateSection)),
            ("sessionState", typeof(SessionStateSection)),
            ("siteMap", typeof(SiteMapSection)),
            ("trace", typeof(TraceSection)),
            ("trust", typeof(TrustSection)),
            ("urlMappings", typeof(UrlMappingsSection)),
            ("webControls", typeof(WebControlsSection)),
            ("webParts", typeof(WebPartsSection)),
            ("xhtmlConformance", typeof(XhtmlConformanceSection)),
        };

        static readonly (string Name, Type Type)[] s_cachingSections = {
            ("cache", typeof(CacheSection)),
            ("outputCache", typeof(OutputCacheSection)),
            ("outputCacheSettings", typeof(OutputCacheSettingsSection)),
            ("sqlCacheDependency", typeof(SqlCacheDependencySection)),
        };

        // 4.8 declared these with IConfigurationSectionHandler types (HttpCapabilitiesSectionHandler, ProtocolsConfigurationHandler)
        // or with types of assemblies .NET 10 does not have (System.Web.Mobile, System.Web.Services). The configuration API shows
        // such sections as DefaultSection, as 4.8's did (SystemWebSectionGroup.BrowserCaps, .DeviceFilters, .Protocols).
        static readonly string[] s_defaultSections = { "browserCaps", "deviceFilters", "mobileControls", "protocols", "webServices" };

        // Sections whose GetSection is answered by their own readers; WebConfigurationManager handles them before or after this.
        static readonly HashSet<string> s_handledElsewhere = new(StringComparer.OrdinalIgnoreCase) {
            "system.web/siteMap", "system.web/membership", "system.web/roleManager", "system.web/anonymousIdentification",
            "system.web/profile", "system.web/sessionState", "system.web/caching/outputCache", "system.web/caching/outputCacheSettings",
        };

        static readonly Dictionary<string, Type> s_types = BuildTypeMap();

        static Dictionary<string, Type> BuildTypeMap() {
            var map = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
            foreach (var (name, type) in s_sections) map[SystemWeb + "/" + name] = type;
            foreach (var (name, type) in s_cachingSections) map[SystemWeb + "/caching/" + name] = type;
            return map;
        }

        // The <sectionGroup name="system.web"> declaration for machine.config's <configSections>.
        internal static string Declarations() {
            var sb = new Text.StringBuilder();
            sb.Append($"<sectionGroup name=\"{SystemWeb}\" type=\"{typeof(SystemWebSectionGroup).AssemblyQualifiedName}\">");
            foreach (var (name, type) in s_sections)
                sb.Append($"<section name=\"{name}\" type=\"{type.AssemblyQualifiedName}\" allowLocation=\"true\" allowDefinition=\"Everywhere\" />");
            foreach (var name in s_defaultSections)
                sb.Append($"<section name=\"{name}\" type=\"System.Configuration.DefaultSection, {Cm}\" allowLocation=\"true\" allowDefinition=\"Everywhere\" />");
            sb.Append($"<sectionGroup name=\"caching\" type=\"{typeof(SystemWebCachingSectionGroup).AssemblyQualifiedName}\">");
            foreach (var (name, type) in s_cachingSections)
                sb.Append($"<section name=\"{name}\" type=\"{type.AssemblyQualifiedName}\" allowLocation=\"true\" allowDefinition=\"Everywhere\" />");
            sb.Append("</sectionGroup></sectionGroup>");
            return sb.ToString();
        }

        const string Fx = "Version=4.0.0.0, Culture=neutral, PublicKeyToken=";
        const string Ecma = Fx + "b77a5c561934e089";
        const string Msft = Fx + "b03f5f7f11d50a3a";
        const string Net = Fx + "31bf3856ad364e35";

        // The <system.web> settings of 4.8's machine.config and root web.config (Framework64\v4.0.30319\Config) that the ported
        // section classes do not already have as property defaults. Not here: browserCaps (.browser files), webParts' transformers,
        // compilation's buildProviders and folderLevelBuildProviders, and httpHandlers - they name WebForms and IIS types that this
        // runtime does not have or use.
        internal static readonly string DefaultsXml =
            "<system.web>" +
            "<processModel autoConfig=\"true\" />" +
            "<securityPolicy>" +
                "<trustLevel name=\"Full\" policyFile=\"internal\" />" +
                "<trustLevel name=\"High\" policyFile=\"web_hightrust.config\" />" +
                "<trustLevel name=\"Medium\" policyFile=\"web_mediumtrust.config\" />" +
                "<trustLevel name=\"Low\" policyFile=\"web_lowtrust.config\" />" +
                "<trustLevel name=\"Minimal\" policyFile=\"web_minimaltrust.config\" />" +
            "</securityPolicy>" +
            "<trust level=\"Full\" originUrl=\"\" />" +
            "<authorization><allow users=\"*\" /></authorization>" +
            "<clientTarget>" +
                "<add alias=\"ie5\" userAgent=\"Mozilla/4.0 (compatible; MSIE 5.5; Windows NT 4.0)\" />" +
                "<add alias=\"ie4\" userAgent=\"Mozilla/4.0 (compatible; MSIE 4.0; Windows NT 4.0)\" />" +
                "<add alias=\"uplevel\" userAgent=\"Mozilla/4.0 (compatible; MSIE 5.5; Windows NT 4.0)\" />" +
                "<add alias=\"downlevel\" userAgent=\"Generic Downlevel\" />" +
            "</clientTarget>" +
            "<compilation>" +
                "<assemblies>" +
                    "<add assembly=\"mscorlib\" />" +
                    "<add assembly=\"Microsoft.CSharp, " + Msft + "\" />" +
                    "<add assembly=\"System, " + Ecma + "\" />" +
                    "<add assembly=\"System.Configuration, " + Msft + "\" />" +
                    "<add assembly=\"System.Web, " + Msft + "\" />" +
                    "<add assembly=\"System.Data, " + Ecma + "\" />" +
                    "<add assembly=\"System.Web.Services, " + Msft + "\" />" +
                    "<add assembly=\"System.Xml, " + Ecma + "\" />" +
                    "<add assembly=\"System.Drawing, " + Msft + "\" />" +
                    "<add assembly=\"System.EnterpriseServices, " + Msft + "\" />" +
                    "<add assembly=\"System.IdentityModel, " + Ecma + "\" />" +
                    "<add assembly=\"System.Runtime.Serialization, " + Ecma + "\" />" +
                    "<add assembly=\"System.ServiceModel, " + Ecma + "\" />" +
                    "<add assembly=\"System.ServiceModel.Activation, " + Net + "\" />" +
                    "<add assembly=\"System.ServiceModel.Web, " + Net + "\" />" +
                    "<add assembly=\"System.Activities, " + Net + "\" />" +
                    "<add assembly=\"System.ServiceModel.Activities, " + Net + "\" />" +
                    "<add assembly=\"System.WorkflowServices, " + Net + "\" />" +
                    "<add assembly=\"System.Core, " + Ecma + "\" />" +
                    "<add assembly=\"System.Web.Extensions, " + Net + "\" />" +
                    "<add assembly=\"System.Data.DataSetExtensions, " + Ecma + "\" />" +
                    "<add assembly=\"System.Xml.Linq, " + Ecma + "\" />" +
                    "<add assembly=\"System.ComponentModel.DataAnnotations, " + Net + "\" />" +
                    "<add assembly=\"System.Web.DynamicData, " + Net + "\" />" +
                    "<add assembly=\"System.Web.ApplicationServices, " + Net + "\" />" +
                    "<add assembly=\"*\" />" +
                "</assemblies>" +
                "<expressionBuilders>" +
                    "<add expressionPrefix=\"Resources\" type=\"System.Web.Compilation.ResourceExpressionBuilder\" />" +
                    "<add expressionPrefix=\"ConnectionStrings\" type=\"System.Web.Compilation.ConnectionStringsExpressionBuilder\" />" +
                    "<add expressionPrefix=\"AppSettings\" type=\"System.Web.Compilation.AppSettingsExpressionBuilder\" />" +
                    "<add expressionPrefix=\"RouteUrl\" type=\"System.Web.Compilation.RouteUrlExpressionBuilder\" />" +
                    "<add expressionPrefix=\"RouteValue\" type=\"System.Web.Compilation.RouteValueExpressionBuilder\" />" +
                "</expressionBuilders>" +
            "</compilation>" +
            "<pages>" +
                "<namespaces>" +
                    "<add namespace=\"System\" />" +
                    "<add namespace=\"System.Collections\" />" +
                    "<add namespace=\"System.Collections.Generic\" />" +
                    "<add namespace=\"System.Collections.Specialized\" />" +
                    "<add namespace=\"System.ComponentModel.DataAnnotations\" />" +
                    "<add namespace=\"System.Configuration\" />" +
                    "<add namespace=\"System.Linq\" />" +
                    "<add namespace=\"System.Text\" />" +
                    "<add namespace=\"System.Text.RegularExpressions\" />" +
                    "<add namespace=\"System.Web\" />" +
                    "<add namespace=\"System.Web.Caching\" />" +
                    "<add namespace=\"System.Web.DynamicData\" />" +
                    "<add namespace=\"System.Web.SessionState\" />" +
                    "<add namespace=\"System.Web.Security\" />" +
                    "<add namespace=\"System.Web.Profile\" />" +
                    "<add namespace=\"System.Web.UI\" />" +
                    "<add namespace=\"System.Web.UI.WebControls\" />" +
                    "<add namespace=\"System.Web.UI.WebControls.WebParts\" />" +
                    "<add namespace=\"System.Web.UI.HtmlControls\" />" +
                    "<add namespace=\"System.Xml.Linq\" />" +
                "</namespaces>" +
                "<controls>" +
                    "<add tagPrefix=\"asp\" namespace=\"System.Web.UI\" assembly=\"System.Web.Extensions, " + Net + "\" />" +
                    "<add tagPrefix=\"asp\" namespace=\"System.Web.UI.WebControls\" assembly=\"System.Web.Extensions, " + Net + "\" />" +
                    "<add tagPrefix=\"asp\" namespace=\"System.Web.DynamicData\" assembly=\"System.Web.DynamicData, " + Net + "\" />" +
                "</controls>" +
            "</pages>" +
            "<httpModules>" +
                "<add name=\"OutputCache\" type=\"System.Web.Caching.OutputCacheModule\" />" +
                "<add name=\"Session\" type=\"System.Web.SessionState.SessionStateModule\" />" +
                "<add name=\"WindowsAuthentication\" type=\"System.Web.Security.WindowsAuthenticationModule\" />" +
                "<add name=\"FormsAuthentication\" type=\"System.Web.Security.FormsAuthenticationModule\" />" +
                "<add name=\"PassportAuthentication\" type=\"System.Web.Security.PassportAuthenticationModule\" />" +
                "<add name=\"RoleManager\" type=\"System.Web.Security.RoleManagerModule\" />" +
                "<add name=\"UrlAuthorization\" type=\"System.Web.Security.UrlAuthorizationModule\" />" +
                "<add name=\"FileAuthorization\" type=\"System.Web.Security.FileAuthorizationModule\" />" +
                "<add name=\"AnonymousIdentification\" type=\"System.Web.Security.AnonymousIdentificationModule\" />" +
                "<add name=\"Profile\" type=\"System.Web.Profile.ProfileModule\" />" +
                "<add name=\"ErrorHandlerModule\" type=\"System.Web.Mobile.ErrorHandlerModule, System.Web.Mobile, " + Msft + "\" />" +
                "<add name=\"ServiceModel\" type=\"System.ServiceModel.Activation.HttpModule, System.ServiceModel.Activation, " + Net + "\" />" +
                "<add name=\"UrlRoutingModule-4.0\" type=\"System.Web.Routing.UrlRoutingModule\" />" +
                "<add name=\"ScriptModule-4.0\" type=\"System.Web.Handlers.ScriptModule, System.Web.Extensions, " + Net + "\" />" +
            "</httpModules>" +
            "<healthMonitoring>" +
                "<bufferModes>" +
                    "<add name=\"Critical Notification\" maxBufferSize=\"100\" maxFlushSize=\"20\" urgentFlushThreshold=\"1\" regularFlushInterval=\"Infinite\" urgentFlushInterval=\"00:01:00\" maxBufferThreads=\"1\" />" +
                    "<add name=\"Notification\" maxBufferSize=\"300\" maxFlushSize=\"20\" urgentFlushThreshold=\"1\" regularFlushInterval=\"Infinite\" urgentFlushInterval=\"00:01:00\" maxBufferThreads=\"1\" />" +
                    "<add name=\"Analysis\" maxBufferSize=\"1000\" maxFlushSize=\"100\" urgentFlushThreshold=\"100\" regularFlushInterval=\"00:05:00\" urgentFlushInterval=\"00:01:00\" maxBufferThreads=\"1\" />" +
                    "<add name=\"Logging\" maxBufferSize=\"1000\" maxFlushSize=\"200\" urgentFlushThreshold=\"800\" regularFlushInterval=\"00:30:00\" urgentFlushInterval=\"00:05:00\" maxBufferThreads=\"1\" />" +
                "</bufferModes>" +
                "<providers>" +
                    "<add name=\"EventLogProvider\" type=\"System.Web.Management.EventLogWebEventProvider, System.Web, " + Msft + "\" />" +
                    "<add name=\"SqlWebEventProvider\" type=\"System.Web.Management.SqlWebEventProvider, System.Web, " + Msft + "\" connectionStringName=\"LocalSqlServer\" maxEventDetailsLength=\"1073741823\" buffer=\"false\" bufferMode=\"Notification\" />" +
                    "<add name=\"WmiWebEventProvider\" type=\"System.Web.Management.WmiWebEventProvider, System.Web, " + Msft + "\" />" +
                "</providers>" +
                "<eventMappings>" +
                    "<add name=\"All Events\" type=\"System.Web.Management.WebBaseEvent, System.Web, " + Msft + "\" />" +
                    "<add name=\"Heartbeats\" type=\"System.Web.Management.WebHeartbeatEvent, System.Web, " + Msft + "\" />" +
                    "<add name=\"Application Lifetime Events\" type=\"System.Web.Management.WebApplicationLifetimeEvent, System.Web, " + Msft + "\" />" +
                    "<add name=\"Request Processing Events\" type=\"System.Web.Management.WebRequestEvent, System.Web, " + Msft + "\" />" +
                    "<add name=\"All Errors\" type=\"System.Web.Management.WebBaseErrorEvent, System.Web, " + Msft + "\" />" +
                    "<add name=\"Infrastructure Errors\" type=\"System.Web.Management.WebErrorEvent, System.Web, " + Msft + "\" />" +
                    "<add name=\"Request Processing Errors\" type=\"System.Web.Management.WebRequestErrorEvent, System.Web, " + Msft + "\" />" +
                    "<add name=\"All Audits\" type=\"System.Web.Management.WebAuditEvent, System.Web, " + Msft + "\" />" +
                    "<add name=\"Failure Audits\" type=\"System.Web.Management.WebFailureAuditEvent, System.Web, " + Msft + "\" />" +
                    "<add name=\"Success Audits\" type=\"System.Web.Management.WebSuccessAuditEvent, System.Web, " + Msft + "\" />" +
                "</eventMappings>" +
                "<profiles>" +
                    "<add name=\"Default\" minInstances=\"1\" maxLimit=\"Infinite\" minInterval=\"00:01:00\" />" +
                    "<add name=\"Critical\" minInstances=\"1\" maxLimit=\"Infinite\" minInterval=\"00:00:00\" />" +
                "</profiles>" +
                "<rules>" +
                    "<add name=\"All Errors Default\" eventName=\"All Errors\" provider=\"EventLogProvider\" profile=\"Default\" minInterval=\"00:01:00\" />" +
                    "<add name=\"Failure Audits Default\" eventName=\"Failure Audits\" provider=\"EventLogProvider\" profile=\"Default\" minInterval=\"00:01:00\" />" +
                "</rules>" +
            "</healthMonitoring>" +
            "<profile><providers>" +
                "<add name=\"AspNetSqlProfileProvider\" connectionStringName=\"LocalSqlServer\" applicationName=\"/\" type=\"System.Web.Profile.SqlProfileProvider, System.Web, " + Msft + "\" />" +
            "</providers></profile>" +
            "</system.web>";

        static readonly Lazy<XElement> s_defaults = new(() => XElement.Parse(DefaultsXml));

        internal static bool Handles(string sectionName) =>
            sectionName != null && !s_handledElsewhere.Contains(sectionName) && s_types.ContainsKey(sectionName);

        // One level of the hierarchy: a section element and where it came from.
        sealed class Level {
            internal string Id;
            internal XElement Element;
            internal string File;
            internal string VirtualDirectory;   // app-relative ("~/", "~/Reports"): the base of relative paths in the section
        }

        sealed class ConfigFile {
            internal XElement Root;
            internal string Directory;          // app-relative virtual directory of the file
            internal int Depth;
        }

        static readonly ConcurrentDictionary<string, ConfigFile> s_files = new(StringComparer.OrdinalIgnoreCase);
        static readonly ConcurrentDictionary<string, ConfigurationSection> s_sectionsCache = new(StringComparer.OrdinalIgnoreCase);

        internal static object GetSection(string sectionName, string path, List<string> chain) {
            var type = s_types[sectionName];
            var appRelative = AppRelative(path);
            var levels = Levels(sectionName, appRelative, chain);
            var key = sectionName + "|" + string.Join("|", levels.Select(l => l.Id));
            return s_sectionsCache.GetOrAdd(key, _ => Build(type, levels));
        }

        static string AppRelative(string path) {
            if (string.IsNullOrEmpty(path)) return "~/";
            var q = path.IndexOfAny(new[] { '?', '#' });
            if (q >= 0) path = path.Substring(0, q);
            path = path.Replace('\\', '/');
            string rel;
            if (path.StartsWith("~", StringComparison.Ordinal)) rel = path;
            else if (path.StartsWith("/", StringComparison.Ordinal)) rel = VirtualPathUtility.ToAppRelative(path);
            else rel = "~/" + path;
            if (rel == "~") rel = "~/";
            if (rel.Length > 2 && rel.EndsWith("/", StringComparison.Ordinal)) rel = rel.TrimEnd('/');
            return rel;
        }

        static string[] Segments(string appRelative) =>
            appRelative.Length <= 2 ? Array.Empty<string>() : appRelative.Substring(2).Split('/', StringSplitOptions.RemoveEmptyEntries);

        // Whether the target (app-relative) is the path or one of its ancestors.
        static bool Contains(string[] target, string[] path) {
            if (target.Length > path.Length) return false;
            for (var i = 0; i < target.Length; i++)
                if (!string.Equals(target[i], path[i], StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        static List<Level> Levels(string sectionName, string appRelative, List<string> chain) {
            var parts = sectionName.Split('/');     // "system.web", ["caching",] "name"
            var path = Segments(appRelative);
            var levels = new List<Level>();
            var machine = Find(s_defaults.Value, parts);
            if (machine != null) levels.Add(new Level { Id = "machine", Element = machine, VirtualDirectory = "~/" });

            var found = new List<(int TargetDepth, int FileDepth, int Order, Level Level)>();
            var order = 0;
            foreach (var file in chain) {
                var cf = Load(file);
                if (cf == null) continue;
                var main = Find(cf.Root, parts);
                if (main != null)
                    found.Add((cf.Depth, cf.Depth, order++, new Level { Id = file, Element = main, File = file, VirtualDirectory = cf.Directory }));
                var index = 0;
                foreach (var location in cf.Root.Elements("location")) {
                    index++;
                    var element = Find(location, parts);
                    if (element == null) continue;
                    var target = LocationTarget(cf.Directory, (string)location.Attribute("path"));
                    var segments = Segments(target);
                    if (!Contains(segments, path)) continue;
                    found.Add((segments.Length, cf.Depth, order++, new Level { Id = file + "#location" + index, Element = element, File = file, VirtualDirectory = target }));
                }
            }
            foreach (var f in found.OrderBy(f => f.TargetDepth).ThenBy(f => f.FileDepth).ThenBy(f => f.Order)) levels.Add(f.Level);
            return levels;
        }

        static string LocationTarget(string directory, string locationPath) {
            if (string.IsNullOrWhiteSpace(locationPath) || locationPath.Trim() == ".") return directory;
            var p = locationPath.Trim().Replace('\\', '/').Trim('/');
            return directory == "~/" ? "~/" + p : directory + "/" + p;
        }

        // configuration/system.web/[caching/]name under a <configuration> or <location> element.
        static XElement Find(XElement container, string[] parts) {
            var e = container;
            if (e.Name.LocalName != parts[0]) e = e.Element(parts[0]);
            for (var i = 1; e != null && i < parts.Length; i++) e = e.Element(parts[i]);
            return e;
        }

        static ConfigFile Load(string file) => s_files.GetOrAdd(file, f => {
            XElement root;
            try {
                root = Strip(XDocument.Load(f, LoadOptions.SetLineInfo).Root);
            }
            catch (XmlException e) {
                throw new ConfigurationErrorsException(e.Message, e, f, e.LineNumber);
            }
            var appRoot = Path.GetFullPath(HostingEnvironment.ApplicationPhysicalPath ?? Path.GetDirectoryName(f));
            var rel = Path.GetRelativePath(appRoot, Path.GetDirectoryName(Path.GetFullPath(f))).Replace('\\', '/');
            var dir = rel == "." ? "~/" : "~/" + rel.Trim('/');
            return new ConfigFile { Root = root, Directory = dir, Depth = Segments(dir).Length };
        });

        // The element without XML namespaces (web.config files may carry the .NetConfiguration/v2.0 namespace) and without
        // attributes of other namespaces (xdt:Transform and the like), as System.Configuration reads it.
        static XElement Strip(XElement e) {
            var copy = new XElement(e.Name.LocalName);
            foreach (var a in e.Attributes())
                if (!a.IsNamespaceDeclaration && a.Name.Namespace == XNamespace.None) copy.Add(new XAttribute(a.Name.LocalName, a.Value));
            foreach (var n in e.Nodes()) {
                if (n is XElement c) copy.Add(Strip(c));
                else if (n is XText t && n is not XCData) copy.Add(new XText(t.Value));
                else if (n is XCData cd) copy.Add(new XCData(cd.Value));
            }
            return copy;
        }

        static readonly MethodInfo s_init = typeof(ConfigurationElement).GetMethod("CallInit", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? typeof(ConfigurationElement).GetMethod("Init", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly MethodInfo s_reset = typeof(ConfigurationElement).GetMethod("Reset", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(ConfigurationElement) }, null);
        static readonly MethodInfo s_deserialize = typeof(ConfigurationSection).GetMethod("DeserializeSection", BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(XmlReader) }, null);
        static readonly MethodInfo s_setReadOnly = typeof(ConfigurationElement).GetMethod("SetReadOnly", BindingFlags.Instance | BindingFlags.NonPublic, null, Type.EmptyTypes, null);

        static ConfigurationSection Build(Type type, List<Level> levels) {
            ConfigurationSection parent = Create(type);
            foreach (var level in levels) {
                var section = Create(type);
                Invoke(s_reset, section, parent);
                var element = level.Element;
                var configSource = (string)element.Attribute("configSource");
                var source = level.File;
                if (!string.IsNullOrEmpty(configSource) && level.File != null) {
                    source = Path.Combine(Path.GetDirectoryName(level.File), configSource.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar));
                    try {
                        element = Strip(XDocument.Load(source, LoadOptions.SetLineInfo).Root);
                    }
                    catch (Exception e) when (e is XmlException || e is IOException) {
                        throw new ConfigurationErrorsException(e.Message, e, source, (e as XmlException)?.LineNumber ?? 0);
                    }
                }
                element = new XElement(element.Name, element.Attributes().Where(a => a.Name != "configSource"), element.Nodes());
                try {
                    using var reader = XmlReader.Create(new StringReader(element.ToString(SaveOptions.DisableFormatting)));
                    Invoke(s_deserialize, section, reader);
                }
                catch (ConfigurationException e) when (source != null && string.IsNullOrEmpty(e.Filename)) {
                    throw new ConfigurationErrorsException(e.BareMessage, e, source, LineOf(level.Element));
                }
                if (section is CustomErrorsSection customErrors)
                    customErrors.BasePath = VirtualPathUtility.ToAbsolute(level.VirtualDirectory == "~/" ? "~/" : level.VirtualDirectory + "/");
                parent = section;
            }
            Invoke(s_setReadOnly, parent);
            return parent;
        }

        static int LineOf(XElement e) => ((IXmlLineInfo)e).HasLineInfo() ? ((IXmlLineInfo)e).LineNumber : 0;

        static ConfigurationSection Create(Type type) {
            var section = (ConfigurationSection)Activator.CreateInstance(type, nonPublic: true);
            Invoke(s_init, section);
            return section;
        }

        static void Invoke(MethodInfo method, object target, params object[] args) {
            try {
                method.Invoke(target, args);
            }
            catch (TargetInvocationException e) when (e.InnerException != null) {
                Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            }
        }
    }
}
