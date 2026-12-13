// The handler mappings of 4.8 and IIS: the application's own <system.webServer><handlers> entries first (IIS puts a child's
// entries before the inherited ones), then its <system.web><httpHandlers> entries (classic mode, still honored here so apps
// that only declare them keep working), then the defaults 4.8's root web.config and IIS's applicationHost.config gave every
// application for System.Web's own handlers:
//   AssemblyResourceLoader-Integrated    path="WebResource.axd" verb="GET,DEBUG"           System.Web.Handlers.AssemblyResourceLoader
//   TraceHandler-Integrated              path="trace.axd"       verb="GET,HEAD,POST,DEBUG" System.Web.Handlers.TraceHandler
// <remove name|path verb> and <clear/> take entries away as on IIS. A request that no module mapped to a handler by
// MapRequestHandler (UrlRoutingModule maps routed requests earlier, at PostResolveRequestCache, and an
// IgnoreRoute("{resource}.axd/{*pathInfo}") leaves .axd requests alone) gets the first entry whose path and verb match, as IIS:
// a path without a slash ("errors.axd", "*.ext", "*") matches the request's file name in any folder, a path with a slash
// ("api/*.ext") the path below the application root; resourceType="File" needs the file to exist. Entries that name no
// managed type (IIS's StaticFileModule, ISAPI script maps), the TransferRequestHandler of the MVC templates' extensionless
// mapping (routing already maps those URLs), classic-mode-only and v2.0-runtime entries are left to the host, as are types that
// do not load (reported once on the console).
#nullable disable
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Hosting;
using System.Xml.Linq;

namespace System.Web.Net10 {
  public sealed class HandlerMappingModule : IHttpModule {
    sealed class Mapping {
      internal string Name;
      internal string Path;
      internal string[] Verbs;
      internal string TypeName;
      internal Type Type;
      internal bool FileOnly;
      internal Regex Pattern;
      internal bool MatchesFullPath;
      internal bool Failed;
      internal string Location;
    }

    static List<Mapping> s_mappings;
    static readonly object s_lock = new();
    const string FactoryKey = "__Net10HandlerFactory";

    static List<Mapping> Mappings {
      get {
        if (s_mappings != null) return s_mappings;
        lock (s_lock) {
          return s_mappings ??= Load();
        }
      }
    }

    static Mapping Make(string name, string path, string verbs, string typeName, Type type = null, bool fileOnly = false) {
      path = path.Trim();
      var full = path.Contains('/');
      var pattern = "^" + Regex.Escape(path.TrimStart('/', '~')).Replace(@"\*", ".*").Replace(@"\?", ".") + "$";
      return new Mapping {
        Name = name, Path = path, TypeName = typeName, Type = type, FileOnly = fileOnly, MatchesFullPath = full,
        Verbs = (verbs ?? "*").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
        Pattern = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
      };
    }

    static List<Mapping> Load() {
      var defaults = new List<Mapping> {
        Make("AssemblyResourceLoader-Integrated", "WebResource.axd", "GET,DEBUG", null, typeof(System.Web.Handlers.AssemblyResourceLoader)),
        Make("TraceHandler-Integrated", "trace.axd", "GET,HEAD,POST,DEBUG", null, typeof(System.Web.Handlers.TraceHandler)),
      };
      var root = HostingEnvironment.ApplicationPhysicalPath;
      if (root == null) return defaults;
      var file = Path.Combine(root, "Web.config");
      if (!File.Exists(file)) file = Path.Combine(root, "web.config");
      if (!File.Exists(file)) return defaults;
      XElement config;
      try { config = XDocument.Load(file).Root; }
      catch (System.Xml.XmlException) { return defaults; }

      // <location path="elmah.axd"><system.webServer><handlers>: entries that apply only at and below that path, ahead of the
      // application's own (IIS treats a location as a child configuration level).
      var located = new List<Mapping>();
      foreach (var location in config.Elements("location")) {
        var where = ((string)location.Attribute("path") ?? string.Empty).Trim().Trim('/', '~');
        var list = new List<Mapping>();
        var none = new List<Mapping>();
        ReadSections(location, list, none);
        foreach (var m in list) m.Location = where.Length == 0 ? null : where;
        located.AddRange(list);
      }
      var own = new List<Mapping>();
      ReadSections(config, own, defaults);
      located.AddRange(own);
      own = located;
      own.AddRange(defaults);
      return own;
    }

    static void ReadSections(XElement parent, List<Mapping> own, List<Mapping> defaults) {
      foreach (var section in new[] { parent.Element("system.webServer")?.Element("handlers"), parent.Element("system.web")?.Element("httpHandlers") }) {
        if (section == null) continue;
        foreach (var e in section.Elements()) {
          var name = (string)e.Attribute("name");
          var path = (string)e.Attribute("path");
          var verb = (string)e.Attribute("verb");
          switch (e.Name.LocalName) {
            case "clear":
              own.Clear();
              defaults.Clear();
              break;
            case "remove":
              bool Hit(Mapping m) => (name != null && string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase))
                || (name == null && path != null && string.Equals(m.Path, path, StringComparison.OrdinalIgnoreCase)
                    && (verb == null || verb == "*" || string.Equals(string.Join(",", m.Verbs), verb, StringComparison.OrdinalIgnoreCase)));
              own.RemoveAll(Hit);
              defaults.RemoveAll(Hit);
              break;
            case "add":
              var typeName = (string)e.Attribute("type");
              var pre = ((string)e.Attribute("preCondition") ?? string.Empty).ToLowerInvariant();
              if (string.IsNullOrWhiteSpace(typeName) || path == null) break;
              if (pre.Contains("classicmode") || pre.Contains("runtimeversionv2.0")) break;
              if (typeName.StartsWith("System.Web.Handlers.TransferRequestHandler", StringComparison.Ordinal)) break;
              if (own.Any(m => name != null && string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase))) break;
              var resourceType = (string)e.Attribute("resourceType");
              own.Add(Make(name, path, verb, typeName, fileOnly: string.Equals(resourceType, "File", StringComparison.OrdinalIgnoreCase)));
              break;
          }
        }
      }
    }

    // Whether a handler type is still mapped (4.8's AssemblyResourceLoader checked its own registration before making URLs).
    // As IIS: the first folder segment (never the last segment) whose name a handler with an extension in its path maps,
    // like "/errors.axd/download", ends the file path; the rest is PathInfo.
    internal static int FindPathInfo(string path) {
      if (string.IsNullOrEmpty(path)) return -1;
      int start = path[0] == '/' ? 1 : 0;
      while (true) {
        int slash = path.IndexOf('/', start);
        if (slash < 0) return -1;
        string segment = path.Substring(start, slash - start);
        if (segment.IndexOf('.') > 0) {
          string prefix = path.Substring(0, slash);
          string appRelative = null;
          foreach (var m in Mappings) {
            if (m.Path.IndexOf('.') < 0) continue;
            appRelative ??= VirtualPathUtility.ToAppRelative(prefix).TrimStart('~', '/');
            if (m.Location != null && !appRelative.Equals(m.Location, StringComparison.OrdinalIgnoreCase)
                && !appRelative.StartsWith(m.Location + "/", StringComparison.OrdinalIgnoreCase)) continue;
            if (!m.Pattern.IsMatch(m.MatchesFullPath ? appRelative : segment)) continue;
            if (m.FileOnly && !File.Exists(HostingEnvironment.MapPath(prefix) ?? string.Empty)) continue;
            return slash;
          }
        }
        start = slash + 1;
      }
    }

    internal static bool IsMapped(Type handlerType) => Mappings.Any(m => m.Type == handlerType);

    public void Init(HttpApplication app) {
      Microsoft.AspNetCore.SystemWebAdapters.PathInfoSplitter.Find ??= FindPathInfo;
      app.MapRequestHandler += OnMapRequestHandler;
      app.EndRequest += OnEndRequest;
    }

    public void Dispose() { }

    static Type Resolve(Mapping m) {
      if (m.Type != null || m.Failed) return m.Type;
      try {
        m.Type = System.Web.Compilation.BuildManager.GetType(m.TypeName, throwOnError: true);
      }
      catch (Exception e) {
        m.Failed = true;
        Console.Error.WriteLine($"mvc6host: handler '{m.Name ?? m.Path}' ({m.TypeName}) is not mapped: {e.Message}");
      }
      return m.Type;
    }

    static void OnMapRequestHandler(object sender, EventArgs e) {
      HttpContext context = ((HttpApplication)sender).Context;
      if (context.Handler != null) return;

      string filePath = context.Request.FilePath ?? string.Empty;
      string fileName = filePath.Substring(filePath.LastIndexOf('/') + 1);
      string appRelative = VirtualPathUtility.ToAppRelative(filePath).TrimStart('~', '/');
      string verb = context.Request.HttpMethod;

      foreach (var m in Mappings) {
        if (m.Location != null && !appRelative.Equals(m.Location, StringComparison.OrdinalIgnoreCase)
            && !appRelative.StartsWith(m.Location + "/", StringComparison.OrdinalIgnoreCase)) continue;
        if (!m.Pattern.IsMatch(m.MatchesFullPath ? appRelative : fileName)) continue;
        if (!m.Verbs.Contains("*") && !m.Verbs.Contains(verb, StringComparer.OrdinalIgnoreCase)) continue;
        if (m.FileOnly && !File.Exists(context.Request.PhysicalPath)) continue;
        var type = Resolve(m);
        if (type == null) continue;
        var instance = HttpRuntime.WebObjectActivator?.GetService(type) ?? Activator.CreateInstance(type);
        if (instance is IHttpHandlerFactory factory) {
          var handler = factory.GetHandler(context, verb, context.Request.RawUrl, context.Request.PhysicalPath);
          if (handler == null) continue;
          RejectWebFormsPage(handler);
          context.Items[FactoryKey] = (factory, handler);
          context.RemapHandler(handler);
        }
        else {
          RejectWebFormsPage(instance);
          context.RemapHandler((IHttpHandler)instance);
        }
        return;
      }
    }

    // Web Forms is not part of MVC 6: a handler that is a Web Forms page would otherwise answer an empty 200.
    static void RejectWebFormsPage(object handler) {
      if (handler is System.Web.UI.Page)
        throw new PlatformNotSupportedException(
          $"The handler '{handler.GetType().FullName}' is a Web Forms page. Web Forms pages are not supported on .NET 10.");
    }

    static void OnEndRequest(object sender, EventArgs e) {
      var context = ((HttpApplication)sender).Context;
      if (context.Items[FactoryKey] is ValueTuple<IHttpHandlerFactory, IHttpHandler> pair) {
        context.Items.Remove(FactoryKey);
        pair.Item1.ReleaseHandler(pair.Item2);
      }
    }
  }
}
