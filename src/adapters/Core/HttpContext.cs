// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Security.Principal;
using System.Web.Caching;
using System.Web.Hosting;
using System.Web.SessionState;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Features.Authentication;
using Microsoft.AspNetCore.SystemWebAdapters;
using Microsoft.AspNetCore.SystemWebAdapters.Features;
using Microsoft.AspNetCore.SystemWebAdapters.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace System.Web;

public partial class HttpContext : IServiceProvider
{
    private HttpRequest? _request;
    private HttpResponse? _response;
    private HttpServerUtility? _server;
    private IDictionary? _items;
    private TraceContext? _trace;

    public static HttpContext? Current
    {
        get => HostingEnvironmentAccessor.HttpContextAccessor.HttpContext?.AsSystemWeb();
        set => HostingEnvironmentAccessor.HttpContextAccessor.HttpContext = value?.AsAspNetCore();
    }

    internal HttpContext(HttpContextCore context)
    {
        Context = context ?? throw new ArgumentNullException(nameof(context));
    }

    internal HttpContextCore Context { get; }

    // System.Web 4.8 public constructor: builds a standalone context (used by app and unit-test code).
    public HttpContext(HttpRequest request, HttpResponse response)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(response);
        Context = request.Request.HttpContext;
        _request = request;
        _response = response.WriterOverride is { } w ? new HttpResponse(Context.Response) { Output = w } : new HttpResponse(Context.Response);
        Context.Features.Set(this);
    }

    // 4.8 hides the request and response while integrated-mode Application_Start and HttpApplication.Init run
    // (HttpApplication sets this field); reading them then throws, as there.
    internal bool HideRequestResponse;

    public HttpRequest Request => HideRequestResponse
        ? throw new HttpException("Request is not available in this context.")
        : _request ??= new(Context.Request);

    public HttpResponse Response => HideRequestResponse
        ? throw new HttpException("Response is not available in this context.")
        : _response ??= new(Context.Response);

    public IDictionary Items
    {
        get
        {
            if (_items is null)
            {
                var items = Context.Items;
                _items = items is IDictionary d ? d : new NonGenericDictionaryWrapper(items);
            }

            return _items;
        }
    }

    // 4.8: ProfileModule either sets the profile (its Personalize event) or marks it for creation on first use, from the
    // authenticated user's name or the anonymous ID. Null when profiles are off or ProfileModule is not running.
    internal System.Web.Profile.ProfileBase? _Profile;
    internal bool _ProfileDelayLoad;

    public System.Web.Profile.ProfileBase? Profile
    {
        get
        {
            if (_Profile == null && _ProfileDelayLoad)
            {
                _Profile = System.Web.Profile.ProfileBase.Create(Request.IsAuthenticated ? User.Identity!.Name! : Request.AnonymousID, Request.IsAuthenticated);
            }

            return _Profile;
        }
    }

    // Set by System.Web from <customErrors>; until then the 4.8 default, RemoteOnly.
    internal static Func<HttpContext, bool>? CustomErrorsResolver;

    public bool IsCustomErrorEnabled => CustomErrorsResolver?.Invoke(this) ?? !Request.IsLocal;

    public HttpServerUtility Server => _server ??= new(Context);

    public TraceContext Trace => _trace ??= new(this);

    private bool _traceEnded;

    // End of request (after EndRequest): raises TraceFinished and counts the request against <trace requestLimit> once, as
    // 4.8's HttpApplication.ReleaseAppInstance did through Profiler.EndRequest.
    internal void EndTrace()
    {
        if (_traceEnded)
        {
            return;
        }

        _traceEnded = true;
        TraceProfile.EndRequest(_trace, this);
    }

    public Exception? Error => Context.Features.Get<IRequestExceptionFeature>()?.Exceptions is [{ } error, ..] ? error : null;

    [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = Constants.ApiFromAspNet)]
    public Exception[] AllErrors => Context.Features.Get<IRequestExceptionFeature>()?.Exceptions.ToArray() ?? Array.Empty<Exception>();

    public void ClearError() => Context.Features.Get<IRequestExceptionFeature>()?.Clear();

    public void AddError(Exception ex) => Context.Features.Get<IRequestExceptionFeature>()?.Add(ex);

    public RequestNotification CurrentNotification => Context.Features.GetRequiredFeature<IHttpApplicationFeature>().CurrentNotification;

    public bool IsPostNotification => Context.Features.GetRequiredFeature<IHttpApplicationFeature>().IsPostNotification;

    public HttpApplication ApplicationInstance
    {
        get => _applicationInstance ?? Context.Features.GetRequiredFeature<IHttpApplicationFeature>().Application;
        // 4.8 lets the application instance be set once (hosts and tests do); here it overrides the pooled instance for this request.
        set => _applicationInstance = value;
    }

    private HttpApplication? _applicationInstance;

    public HttpApplicationState Application => HttpApplicationState.Shared ?? ApplicationInstance.Application;

    public Cache Cache => Context.RequestServices.GetRequiredService<Cache>();

    public IHttpHandler? Handler
    {
        get => Context.Features.Get<IHttpHandlerFeature>()?.Current!;
        set => Context.Features.GetRequiredFeature<IHttpHandlerFeature>().Current = value;
    }

    public IHttpHandler? CurrentHandler => Handler;

    public IHttpHandler? PreviousHandler => Context.Features.Get<IHttpHandlerFeature>()?.Previous;

    public void RemapHandler(IHttpHandler handler) => Handler = handler;

    // 4.8 (CompilationUtil.IsDebuggingEnabled): <compilation debug> in the web.config that applies to the request, false when it
    // can't be read. web.config lives in System.Web, which hands the lookup over when it loads (System.Web.Net10.RuntimeHooks).
    internal static Func<HttpContext, bool>? DebuggingEnabledResolver;

    public bool IsDebuggingEnabled
    {
        get
        {
            try
            {
                return DebuggingEnabledResolver?.Invoke(this) ?? false;
            }
            catch
            {
                return false;
            }
        }
    }

    public IPrincipal User
    {
        get => Context.Features.Get<IRequestUserFeature>()?.User ?? Context.User;
        set => Context.Features.GetRequiredFeature<IRequestUserFeature>().User = value;
    }

    // 4.8 reads the session a module attached (SessionStateUtility.AddHttpSessionStateToContext) from Items; otherwise the adapters' session.
    public HttpSessionState? Session => Context.Items.TryGetValue(SessionStateHooks.SessionKey, out var attached) && attached is HttpSessionState session
        ? session
        : SessionBehavior == SessionStateBehavior.Default && !RequiresSessionState
            // 4.8: with no explicit behavior, only a handler marked IRequiresSessionState (MvcHandler, WebPages) gets a session.
            ? null
            : Context.Features.Get<ISessionStateFeature>()?.Session;

    public void SetSessionStateBehavior(SessionStateBehavior sessionStateBehavior)
        => Context.Features.GetRequiredFeature<ISessionStateFeature>().Behavior = sessionStateBehavior;

    public DateTime Timestamp => Context.Features.GetRequiredFeature<ITimestampFeature>().Timestamp.DateTime;

    public void RewritePath(string path) => RewritePath(path, true);

    public void RewritePath(string path, bool rebaseClientPath)
    {
        ArgumentNullException.ThrowIfNull(path);

        // Extract query string
        string? qs = null;
        var iqs = path.IndexOf('?', StringComparison.Ordinal);

        if (iqs >= 0)
        {
            qs = (iqs < path.Length - 1) ? path[iqs..] : string.Empty;
            path = path[..iqs];
        }

        if (!path.StartsWith('/'))
        {
            path = "/" + path;
        }

        RewritePath(path.Trim(), string.Empty, qs, rebaseClientPath);
    }

    public void RewritePath(string filePath, string pathInfo, string? queryString)
        => RewritePath(filePath, pathInfo, queryString, false);

    public void RewritePath(string filePath, string pathInfo, string? queryString, bool setClientFilePath)
        => Context.Features.GetRequiredFeature<IHttpRequestPathFeature>().Rewrite(filePath, pathInfo, queryString, setClientFilePath);

    [SuppressMessage("Design", "CA1033:Interface methods should be callable by child types", Justification = Constants.ApiFromAspNet)]
    object? IServiceProvider.GetService(Type service)
    {
        if (service == typeof(HttpRequest))
        {
            return Request;
        }
        else if (service == typeof(HttpResponse))
        {
            return Response;
        }
        else if (service == typeof(HttpSessionState))
        {
            return Session;
        }
        else if (service == typeof(HttpServerUtility))
        {
            return Server;
        }

        return Context.RequestServices?.GetService(service);
    }

    public ISubscriptionToken DisposeOnPipelineCompleted(IDisposable target)
    {
        var token = new DisposeOnPipelineSubscriptionToken(target);
        Context.Response.RegisterForDispose(token);
        return token;
    }

    [return: NotNullIfNotNull(nameof(context))]
    public static implicit operator HttpContext?(HttpContextCore? context) => context?.AsSystemWeb();

    [return: NotNullIfNotNull(nameof(context))]
    public static implicit operator HttpContextCore?(HttpContext? context) => context?.AsAspNetCore();

    private sealed class DisposeOnPipelineSubscriptionToken : ISubscriptionToken, IDisposable
    {
        private IDisposable? _other;

        public DisposeOnPipelineSubscriptionToken(IDisposable other) => _other = other;

        bool ISubscriptionToken.IsActive => _other is not null;

        void ISubscriptionToken.Unsubscribe() => _other = null;

        void IDisposable.Dispose()
        {
            _other?.Dispose();
            _other = null;
        }
    }
}
