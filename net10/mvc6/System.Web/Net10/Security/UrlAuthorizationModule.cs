// 4.8's UrlAuthorizationModule: <authorization> rules from web.config (<system.web> and <location path="...">), checked on
// AuthorizeRequest. The nearest location's rules come first, then each parent's, then the implicit <allow users="*"/>.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Principal;
using System.Web.Hosting;
using System.Xml.Linq;

namespace System.Web.Security {
  public sealed class UrlAuthorizationModule : IHttpModule {
    public UrlAuthorizationModule() { }
    public void Init(HttpApplication app) => app.AuthorizeRequest += OnEnter;
    public void Dispose() { }

    sealed record Rule(bool Allow, string[] Users, string[] Roles, string[] Verbs);

    static readonly Lazy<List<(string Path, List<Rule> Rules)>> _rules = new(Load);

    static List<Rule> Parse(XElement authorization) => authorization == null ? new() : authorization.Elements()
      .Where(e => e.Name.LocalName is "allow" or "deny")
      .Select(e => new Rule(e.Name.LocalName == "allow", Split((string)e.Attribute("users")), Split((string)e.Attribute("roles")), Split((string)e.Attribute("verbs"))))
      .ToList();

    static string[] Split(string s) => string.IsNullOrWhiteSpace(s) ? Array.Empty<string>() : s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    static List<(string, List<Rule>)> Load() {
      var list = new List<(string, List<Rule>)>();
      var root = HostingEnvironment.ApplicationPhysicalPath;
      if (root == null) return list;
      // web.config files in sub-folders apply to their folder; <location> elements apply to their path.
      foreach (var file in Directory.EnumerateFiles(root, "web.config", new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive, RecurseSubdirectories = true })) {
        XDocument doc;
        try { doc = XDocument.Load(file); } catch { continue; }
        var dir = Path.GetRelativePath(root, Path.GetDirectoryName(file)).Replace('\\', '/');
        var basePath = dir == "." ? "" : dir;
        if (basePath.StartsWith("bin", StringComparison.OrdinalIgnoreCase) || basePath.StartsWith("obj", StringComparison.OrdinalIgnoreCase)) continue;
        var top = Parse(doc.Root?.Element("system.web")?.Element("authorization"));
        if (top.Count > 0) list.Add((basePath, top));
        foreach (var loc in doc.Root?.Elements("location") ?? Enumerable.Empty<XElement>()) {
          var rules = Parse(loc.Element("system.web")?.Element("authorization"));
          if (rules.Count == 0) continue;
          var p = ((string)loc.Attribute("path") ?? "").Trim('/');
          list.Add((string.IsNullOrEmpty(basePath) ? p : (p.Length == 0 ? basePath : basePath + "/" + p), rules));
        }
      }
      return list;
    }

    static bool Applies(string scope, string appRelative) =>
      scope.Length == 0 || appRelative.Equals(scope, StringComparison.OrdinalIgnoreCase) || appRelative.StartsWith(scope + "/", StringComparison.OrdinalIgnoreCase);

    public static bool CheckUrlAccessForPrincipal(string virtualPath, IPrincipal user, string verb) {
      ArgumentNullException.ThrowIfNull(virtualPath); ArgumentNullException.ThrowIfNull(user); ArgumentNullException.ThrowIfNull(verb);
      var appPath = HttpRuntime.AppDomainAppVirtualPath ?? "/";
      var path = virtualPath.StartsWith("~/", StringComparison.Ordinal) ? virtualPath.Substring(2)
               : virtualPath.StartsWith(appPath, StringComparison.OrdinalIgnoreCase) ? virtualPath.Substring(appPath.Length) : virtualPath;
      path = path.Trim('/');
      foreach (var (_, rules) in _rules.Value.Where(r => Applies(r.Path, path)).OrderByDescending(r => r.Path.Length)) {
        foreach (var rule in rules) {
          if (rule.Verbs.Length > 0 && !rule.Verbs.Contains(verb, StringComparer.OrdinalIgnoreCase)) continue;
          if (Matches(rule, user)) return rule.Allow;
        }
      }
      return true;
    }

    static bool Matches(Rule rule, IPrincipal user) {
      var name = user.Identity?.Name ?? "";
      var authenticated = user.Identity?.IsAuthenticated == true;
      foreach (var u in rule.Users) {
        if (u == "*") return true;
        if (u == "?" && !authenticated) return true;
        if (authenticated && string.Equals(u, name, StringComparison.OrdinalIgnoreCase)) return true;
      }
      foreach (var r in rule.Roles) if (user.IsInRole(r)) return true;
      return false;
    }

    void OnEnter(object source, EventArgs e) {
      var app = (HttpApplication)source;
      var context = app.Context;
      if (context.SkipAuthorization) return;
      if (_rules.Value.Count == 0) return;
      var user = context.User ?? new GenericPrincipal(new GenericIdentity(""), Array.Empty<string>());
      if (CheckUrlAccessForPrincipal(context.Request.Path, user, context.Request.HttpMethod)) return;
      ReportUrlAuthorizationFailure(context, this);
    }

    internal static void ReportUrlAuthorizationFailure(HttpContext context, object webEventSource) {
      context.Response.StatusCode = 401;
      if (context.User != null && context.User.Identity.IsAuthenticated) {
        // As 4.8: a failure audit for <healthMonitoring> (none for anonymous users).
        System.Web.Management.WebBaseEvent.RaiseSystemEvent(webEventSource, System.Web.Management.WebEventCodes.AuditUrlAuthorizationFailure);
      }
      context.ApplicationInstance?.CompleteRequest();
    }
  }
}
