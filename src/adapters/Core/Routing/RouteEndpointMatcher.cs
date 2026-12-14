namespace System.Web.Routing {
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.AspNetCore.Builder;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Http.Features;
    using Microsoft.AspNetCore.Routing;
    using Microsoft.AspNetCore.Routing.Matching;
    using Microsoft.AspNetCore.Routing.Patterns;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.DependencyInjection.Extensions;
    using Microsoft.Extensions.Primitives;
    using CoreContext = Microsoft.AspNetCore.Http.HttpContext;

    // Incoming requests matched by .NET 10 endpoint routing. Every route in the collection is a .NET 10 endpoint; the endpoint
    // matcher (UseRouting) picks the routes whose template can match the path, and System.Web.Routing's rule decides among them:
    // the first route in collection order whose GetRouteData matches (its defaults, constraints and any override) wins.
    internal sealed class RouteEndpointMatcher {
        private static readonly object s_stateKey = new();
        private static readonly RoutePattern s_anyPath = RoutePatternFactory.Parse("{**__systemWebPath}");
        private static int s_routeUrlVersion;

        private readonly RouteCollection _routes;
        private readonly RouteCollectionDataSource _dataSource;
        private readonly RequestDelegate _pipeline;

        public RouteEndpointMatcher(IServiceProvider services, RouteCollection routes) {
            _routes = routes;
            _dataSource = new RouteCollectionDataSource(this);
            var builder = new ApplicationBuilder(services);
            builder.UseRouting();
            // Only the match is wanted: the pipeline ends after UseRouting, so the endpoints never run.
            builder.Use(_ => _ => Task.CompletedTask);
            builder.UseEndpoints(endpoints => endpoints.DataSources.Add(_dataSource));
            _pipeline = builder.Build();
        }

        // The services endpoint routing needs, plus the policy that applies System.Web.Routing's rule.
        public static void AddServices(IServiceCollection services) {
            services.AddRouting();
            services.TryAddEnumerable(ServiceDescriptor.Singleton<MatcherPolicy, SystemWebRoutePolicy>());
        }

        // Route.Url changed somewhere: rebuild the endpoints before the next match.
        internal static void OnRouteUrlChanged() => Interlocked.Increment(ref s_routeUrlVersion);

        // The core request behind a System.Web context, when there is one to route (unit tests use other HttpContextBase classes).
        internal static CoreContext? CoreContextOf(HttpContextBase httpContext) =>
            httpContext.GetType() == typeof(HttpContextWrapper) ? ((HttpContextWrapper)httpContext).InnerContext.Context : null;

        // Brings the endpoints up to date with the collection. Called before the caller takes the collection's read lock.
        public void Refresh() => _dataSource.Refresh();

        // The first route in collection order that matches, with its RouteData. The caller holds the collection's read lock.
        public (RouteBase Route, RouteData Data)? Match(CoreContext core, HttpContextBase httpContext) {
            var request = core.Request;
            PathString path = request.Path, pathBase = request.PathBase;
            var endpointFeature = core.Features.Get<IEndpointFeature>();
            var routeValuesFeature = core.Features.Get<IRouteValuesFeature>();
            var state = new MatchState(httpContext);
            try {
                // Match on the same path Route.GetRouteData reads, which Application_BeginRequest may have rewritten.
                request.PathBase = PathString.Empty;
                request.Path = new PathString("/" + httpContext.Request.AppRelativeCurrentExecutionFilePath.Substring(2) + httpContext.Request.PathInfo);
                core.Features.Set<IEndpointFeature>(null);
                core.Features.Set<IRouteValuesFeature>(null);
                core.Items[s_stateKey] = state;
                // Endpoint routing completes synchronously: its matcher and this policy do no I/O.
                _pipeline(core).GetAwaiter().GetResult();
            }
            finally {
                core.Items.Remove(s_stateKey);
                request.Path = path;
                request.PathBase = pathBase;
                core.Features.Set(endpointFeature);
                core.Features.Set(routeValuesFeature);
            }
            return state.Route == null ? null : (state.Route, state.Data!);
        }

        private sealed class MatchState {
            public MatchState(HttpContextBase httpContext) => HttpContext = httpContext;
            public HttpContextBase HttpContext { get; }
            public RouteBase? Route { get; set; }
            public RouteData? Data { get; set; }
        }

        private sealed class RouteMetadata {
            public RouteMetadata(RouteBase route, int index) { Route = route; Index = index; }
            public RouteBase Route { get; }
            public int Index { get; }
        }

        // Among the routes the endpoint matcher found for the path, the first in collection order whose GetRouteData matches.
        private sealed class SystemWebRoutePolicy : MatcherPolicy, IEndpointSelectorPolicy {
            public override int Order => int.MaxValue;

            public bool AppliesToEndpoints(IReadOnlyList<Endpoint> endpoints) =>
                endpoints.Any(e => e.Metadata.GetMetadata<RouteMetadata>() != null);

            public Task ApplyAsync(CoreContext httpContext, CandidateSet candidates) {
                var state = httpContext.Items.TryGetValue(s_stateKey, out var s) ? s as MatchState : null;
                var ours = new List<(int Candidate, RouteMetadata Route)>();
                for (int i = 0; i < candidates.Count; i++) {
                    var metadata = candidates[i].Endpoint.Metadata.GetMetadata<RouteMetadata>();
                    if (metadata != null && candidates.IsValidCandidate(i)) {
                        ours.Add((i, metadata));
                    }
                }
                int winner = -1;
                if (state != null) {
                    foreach (var (candidate, metadata) in ours.OrderBy(o => o.Route.Index)) {
                        var data = metadata.Route.GetRouteData(state.HttpContext);
                        if (data != null) {
                            winner = candidate;
                            state.Route = metadata.Route;
                            state.Data = data;
                            break;
                        }
                    }
                }
                foreach (var (candidate, _) in ours) {
                    if (candidate != winner) {
                        candidates.SetValidity(candidate, false);
                    }
                }
                return Task.CompletedTask;
            }
        }

        private sealed class RouteCollectionDataSource : EndpointDataSource {
            private readonly RouteEndpointMatcher _owner;
            private readonly object _lock = new();
            private IReadOnlyList<Endpoint> _endpoints = Array.Empty<Endpoint>();
            private CancellationTokenSource _changed = new();
            private (int Collection, int Url) _builtFor = (-1, -1);

            public RouteCollectionDataSource(RouteEndpointMatcher owner) => _owner = owner;

            public override IReadOnlyList<Endpoint> Endpoints {
                get { Refresh(); return _endpoints; }
            }

            public override IChangeToken GetChangeToken() {
                Refresh();
                return new CancellationChangeToken(_changed.Token);
            }

            public void Refresh() {
                var version = (_owner._routes.Version, Volatile.Read(ref s_routeUrlVersion));
                if (version == _builtFor) {
                    return;
                }
                CancellationTokenSource previous;
                lock (_lock) {
                    if (version == _builtFor) {
                        return;
                    }
                    RouteBase[] routes;
                    using (_owner._routes.GetReadLock()) {
                        routes = _owner._routes.ToArray();
                    }
                    var endpoints = new List<Endpoint>(routes.Length);
                    for (int i = 0; i < routes.Length; i++) {
                        endpoints.Add(new RouteEndpoint(_ => Task.CompletedTask, PatternFor(routes[i]), i,
                            new EndpointMetadataCollection(new RouteMetadata(routes[i], i)), "System.Web.Routing route " + i));
                    }
                    _endpoints = endpoints;
                    _builtFor = version;
                    previous = _changed;
                    _changed = new CancellationTokenSource();
                }
                // The endpoint matcher rebuilds when the old token fires.
                previous.Cancel();
            }

            // The template the endpoint matcher filters on: the route's own, with every parameter optional, since defaults are
            // public and can change. Routes whose matching .NET 10 can't see (a RouteBase of the app's own, an overridden
            // GetRouteData, complex segments such as {a}-{b}) are offered for every path; their GetRouteData decides.
            private static RoutePattern PatternFor(RouteBase route) {
                if (route is Route r && !OverridesGetRouteData(r.GetType()) && r.Pattern.PathSegments.All(s => s.Parts.Count == 1)) {
                    var pattern = r.Pattern;
                    var defaults = pattern.Parameters.ToDictionary(p => p.Name, p => (object?)String.Empty, StringComparer.OrdinalIgnoreCase);
                    return RoutePatternFactory.Pattern(pattern.RawText, defaults, null, pattern.PathSegments);
                }
                return s_anyPath;
            }

            private static bool OverridesGetRouteData(Type type) =>
                type != typeof(Route) && type.GetMethod(nameof(Route.GetRouteData), new[] { typeof(HttpContextBase) })!.DeclaringType != typeof(Route);
        }
    }
}
