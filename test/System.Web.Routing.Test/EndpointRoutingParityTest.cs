// Incoming requests matched by .NET 10 endpoint routing (RouteEndpointMatcher) checked against System.Web.Routing's own rule:
// the first route in the collection, in order, whose GetRouteData matches. Route tables and paths come from fixed seeds.
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace System.Web.Routing.Test;

public class EndpointRoutingParityTest
{
    sealed class FakeRequest : HttpRequestBase
    {
        readonly string _path;
        public FakeRequest(string path) => _path = path;
        public override string AppRelativeCurrentExecutionFilePath => "~/" + _path;
        public override string PathInfo => "";
        public override string HttpMethod => "GET";
    }

    sealed class FakeContext : HttpContextBase
    {
        readonly FakeRequest _request;
        public FakeContext(string path) => _request = new FakeRequest(path);
        public override HttpRequestBase Request => _request;
    }

    // A route of the app's own, as some apps write (a RouteBase, not a Route).
    sealed class PrefixRoute : RouteBase
    {
        readonly string _prefix;
        public PrefixRoute(string prefix) => _prefix = prefix;
        public override RouteData GetRouteData(HttpContextBase httpContext)
        {
            var path = httpContext.Request.AppRelativeCurrentExecutionFilePath.Substring(2);
            if (!path.StartsWith(_prefix, StringComparison.OrdinalIgnoreCase)) return null;
            var data = new RouteData(this, new StopRoutingHandler());
            data.Values["rest"] = path.Substring(_prefix.Length);
            return data;
        }
        public override VirtualPathData GetVirtualPath(RequestContext requestContext, RouteValueDictionary values) => null;
    }

    // A Route subclass that overrides matching (lowercase-only URLs, for example).
    sealed class LowercaseRoute : Route
    {
        public LowercaseRoute(string url) : base(url, new StopRoutingHandler()) { }
        public override RouteData GetRouteData(HttpContextBase httpContext)
        {
            var path = httpContext.Request.AppRelativeCurrentExecutionFilePath;
            return path == path.ToLowerInvariant() ? base.GetRouteData(httpContext) : null;
        }
    }

    static readonly string[] Templates =
    {
        "{controller}/{action}/{id}", "{resource}.axd/{*pathInfo}", "{*catchall}", "", "Home", "{controller}", "{controller}/{action}",
        "api/{controller}/{id}", "{lang}/{controller}/{action}/{id}", "Products/{category}/{page}", "Page{page}", "{controller}/Page{page}",
        "{culture}-{region}/{controller}/{action}", "{year}/{month}/{day}", "Archive/{year}-{month}-{day}", "{filename}.{ext}",
        "files/{*path}", "{controller}/{action}.{format}", "blog/{slug}/comments/{commentId}", "a/{b}/c/{d}", "Admin/{controller}/{action}/{id}",
        "{area}/{controller}/{action}/{id}", "robots.txt", "api/v1/{controller}", "Account/LogOn", "{controller}/{action}/{id}/{*rest}",
    };

    static readonly string[] Paths =
    {
        "", "Home", "home", "Home/Index", "Home/Index/5", "Home/Index/5/", "Home/Index/5/x", "api", "api/Values", "api/Values/3", "api/v1/x",
        "Products", "Products/Books", "Products/Books/2", "Page", "Page7", "Home/Page2", "en-US/Home/Index", "2024/01/02", "Archive/2024-01-02",
        "file.txt", "robots.txt", "files", "files/a/b/c", "x.axd", "WebResource.axd/x/y", "blog/post/comments/9", "a/1/c/2", "a/1/C/2",
        "Admin/Users/Edit/3", "Admin", "Account/LogOn", "account/logon", "Home/Index.json", "a/b/c/d/e/f", "Ü/ü", "a b/c d", "x/y",
    };

    [Fact]
    public void FirstMatchingRouteWins()
    {
        var services = new ServiceCollection().AddLogging().AddSingleton(new DiagnosticListener("test"));
        RouteEndpointMatcher.AddServices(services);
        var provider = services.BuildServiceProvider();

        var rng = new Random(5);
        var failures = new List<string>();
        int compared = 0;
        for (int table = 0; table < 1500; table++)
        {
            var routes = new RouteCollection();
            int count = rng.Next(1, 9);
            for (int i = 0; i < count; i++)
            {
                RouteBase route;
                int kind = rng.Next(12);
                if (kind == 0) route = new PrefixRoute(Paths[rng.Next(Paths.Length)].Split('/')[0]);
                else if (kind == 1) route = new LowercaseRoute(Templates[rng.Next(Templates.Length)]);
                else
                {
                    var template = Templates[rng.Next(Templates.Length)];
                    var r = new Route(template, new StopRoutingHandler()) { Defaults = new RouteValueDictionary(), Constraints = new RouteValueDictionary() };
                    foreach (var p in System.Text.RegularExpressions.Regex.Matches(template, "\\{\\*?([^}]+)\\}").Select(m => m.Groups[1].Value))
                    {
                        if (rng.Next(3) == 0) r.Defaults[p] = rng.Next(2) == 0 ? "" : "Index";
                        if (rng.Next(6) == 0) r.Constraints[p] = rng.Next(2) == 0 ? "\\d+" : "[a-z]+";
                    }
                    route = r;
                }
                if (!routes.Contains(route)) routes.Add(route);
            }
            routes.RouteExistingFiles = true;
            var matcher = new RouteEndpointMatcher(provider, routes);

            // Change the table after the endpoints were first built, as apps that add routes late do.
            for (int round = 0; round < 2; round++)
            {
                if (round == 1)
                {
                    if (routes.Count > 1 && rng.Next(2) == 0) routes.RemoveAt(rng.Next(routes.Count));
                    else routes.Insert(0, new Route(Templates[rng.Next(Templates.Length)], new StopRoutingHandler()));
                    if (routes[^1] is Route last && rng.Next(2) == 0) last.Url = Templates[rng.Next(Templates.Length)];
                }
                foreach (var path in Paths)
                {
                    var context = new FakeContext(path);
                    RouteBase expectedRoute = null;
                    RouteData expected = null;
                    foreach (var route in routes)
                    {
                        expected = route.GetRouteData(context);
                        if (expected != null) { expectedRoute = route; break; }
                    }
                    matcher.Refresh();
                    var actual = matcher.Match(new DefaultHttpContext(), context);
                    compared++;
                    string diff = null;
                    if ((expected == null) != (actual == null)) diff = $"4.8 rule {(expected == null ? "no match" : "route " + routes.IndexOf(expectedRoute))}, endpoint routing {(actual == null ? "no match" : "route " + routes.IndexOf(actual.Value.Route))}";
                    else if (expected != null && !ReferenceEquals(expectedRoute, actual.Value.Route)) diff = $"4.8 rule route {routes.IndexOf(expectedRoute)}, endpoint routing route {routes.IndexOf(actual.Value.Route)}";
                    else if (expected != null && !SameValues(expected.Values, actual.Value.Data.Values)) diff = "different values";
                    if (diff != null)
                        failures.Add($"routes [{string.Join(", ", routes.Select(Describe))}] path '{path}': {diff}");
                }
            }
        }
        Assert.True(compared > 50000, $"only {compared} cases");
        if (failures.Count > 0) Assert.Fail($"{failures.Count} of {compared} differ, first ones:\n" + string.Join("\n", failures.Take(20)));
    }

    static bool SameValues(RouteValueDictionary a, RouteValueDictionary b) =>
        a.Count == b.Count && a.All(kv => b.TryGetValue(kv.Key, out var v) && Equals(kv.Value, v));

    static string Describe(RouteBase r) => r switch
    {
        LowercaseRoute l => "lower:'" + l.Url + "'",
        Route x => "'" + x.Url + "'" + (x.Defaults.Count > 0 ? " d{" + string.Join(",", x.Defaults.Keys) + "}" : "") + (x.Constraints.Count > 0 ? " c{" + string.Join(",", x.Constraints.Keys) + "}" : ""),
        _ => r.GetType().Name,
    };
}
