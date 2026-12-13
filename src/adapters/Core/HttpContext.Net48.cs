// HttpContext members from System.Web 4.8 that the adapters did not have, found by the member-level contract diff.
#nullable disable
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Configuration;
using System.Web.Instrumentation;
using System.Web.WebSockets;
using Microsoft.AspNetCore.SystemWebAdapters.Features;
using Microsoft.AspNetCore.SystemWebAdapters;

namespace System.Web;

public partial class HttpContext
{
    // web.config lives in System.Web; it hands these over when it loads (System.Web.Net10.RuntimeHooks).
    internal static Func<string, object> SectionResolver;
    internal static Func<string, object> AppSectionResolver;
    internal static Func<string, string, CultureInfo, object> GlobalResourceResolver;
    internal static Func<string, string, CultureInfo, object> LocalResourceResolver;

    private bool _threadAbortOnTimeout = true;
    private bool _skipAuthorization;
    private bool _allowAsyncDuringSyncStages;
    private AsyncPreloadModeFlags _asyncPreloadMode;

    // .NET 10 has no Thread.Abort, so a timed-out request is never aborted; the flag is kept for code that sets it.
    public bool ThreadAbortOnTimeout
    {
        get => Volatile.Read(ref _threadAbortOnTimeout);
        set => Volatile.Write(ref _threadAbortOnTimeout, value);
    }

    // Read by UrlAuthorizationModule and FormsAuthenticationModule, as in 4.8.
    public bool SkipAuthorization
    {
        get => _skipAuthorization;
        set => _skipAuthorization = value;
    }

    public bool AllowAsyncDuringSyncStages
    {
        get => _allowAsyncDuringSyncStages;
        set => _allowAsyncDuringSyncStages = value;
    }

    public AsyncPreloadModeFlags AsyncPreloadMode
    {
        get => _asyncPreloadMode;
        set => _asyncPreloadMode = value;
    }

    public ISubscriptionToken AddOnRequestCompleted(Action<HttpContext> callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var token = new RequestCompletedToken();
        Context.Response.OnCompleted(() =>
        {
            if (token.IsActive)
            {
                callback(this);
            }

            return Task.CompletedTask;
        });
        return token;
    }

    private sealed class RequestCompletedToken : ISubscriptionToken
    {
        public bool IsActive { get; private set; } = true;

        public void Unsubscribe() => IsActive = false;
    }

    public object GetSection(string sectionName) => SectionResolver?.Invoke(sectionName);

    [Obsolete("The recommended alternative is System.Web.HttpContext.GetSection in System.Web.dll. http://go.microsoft.com/fwlink/?linkid=14202")]
    public object GetConfig(string name) => GetSection(name);

    [Obsolete("The recommended alternative is System.Web.Configuration.WebConfigurationManager.GetWebApplicationSection in System.Web.dll. http://go.microsoft.com/fwlink/?linkid=14202")]
    public static object GetAppConfig(string name) => AppSectionResolver?.Invoke(name);

    public static object GetGlobalResourceObject(string classKey, string resourceKey)
        => GetGlobalResourceObject(classKey, resourceKey, null);

    public static object GetGlobalResourceObject(string classKey, string resourceKey, CultureInfo culture)
        => GlobalResourceResolver?.Invoke(classKey, resourceKey, culture);

    public static object GetLocalResourceObject(string virtualPath, string resourceKey)
        => GetLocalResourceObject(virtualPath, resourceKey, null);

    public static object GetLocalResourceObject(string virtualPath, string resourceKey, CultureInfo culture)
        => LocalResourceResolver?.Invoke(virtualPath, resourceKey, culture);

    // WebSockets: ASP.NET Core's WebSocket support (the host calls app.UseWebSockets()) in place of IIS's WebSocket module.
    private WebSocketTransition _webSocketTransition;
    private ReadOnlyCollection<string> _webSocketRequestedProtocols;
    private string _webSocketNegotiatedProtocol;

    public bool IsWebSocketRequest => IsWebSocketRequestUpgrading || Context.WebSockets.IsWebSocketRequest;

    public bool IsWebSocketRequestUpgrading => _webSocketTransition != null;

    // The sub-protocols the client asked for, or null if this isn't a WebSocket request.
    public IList<string> WebSocketRequestedProtocols
    {
        get
        {
            if (!IsWebSocketRequest)
            {
                return null;
            }

            return _webSocketRequestedProtocols ??= new ReadOnlyCollection<string>(
                (IList<string>)SubProtocolUtil.ParseHeader(Context.Request.Headers["Sec-WebSocket-Protocol"].ToString() is { Length: > 0 } h ? h : null) ?? Array.Empty<string>());
        }
    }

    public string WebSocketNegotiatedProtocol => _webSocketNegotiatedProtocol;

    public void AcceptWebSocketRequest(Func<AspNetWebSocketContext, Task> userFunc) => AcceptWebSocketRequest(userFunc, null);

    public void AcceptWebSocketRequest(Func<AspNetWebSocketContext, Task> userFunc, AspNetWebSocketOptions options)
    {
        ArgumentNullException.ThrowIfNull(userFunc);

        if (IsWebSocketRequestUpgrading)
        {
            throw new InvalidOperationException("This method can only be called once per request.");
        }

        if (!Context.WebSockets.IsWebSocketRequest)
        {
            if (Context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpWebSocketFeature>() == null && Context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpUpgradeFeature>() is { IsUpgradableRequest: true })
            {
                // The host has no WebSocket middleware: the counterpart of IIS's WebSocket module not being installed.
                throw new PlatformNotSupportedException("WebSockets are not enabled for this application. Call app.UseWebSockets() before app.UseSystemWebAdapters() in the ASP.NET Core host.");
            }

            throw new HttpException(400, "The incoming request is not a WebSocket request.");
        }

        if (Context.Features.Get<IHttpApplicationFeature>() is { } app && app.CurrentNotification > RequestNotification.ExecuteRequestHandler)
        {
            throw new InvalidOperationException("This method cannot be called after HttpContext.CurrentNotification has passed the ExecuteRequestHandler step.");
        }

        if (options != null && options.RequireSameOrigin && !IsSameOriginRequest())
        {
            // use Forbidden (HTTP 403) since it's not an authentication error; it's a usage error
            throw new HttpException(403, "This resource can only be accessed when requested by a page originating from the same authority.");
        }

        string subprotocol = null;
        if (options != null && !string.IsNullOrEmpty(options.SubProtocol))
        {
            subprotocol = options.SubProtocol;
        }

        if (subprotocol != null)
        {
            var incoming = WebSocketRequestedProtocols;
            if (incoming == null || !incoming.Contains(subprotocol, StringComparer.Ordinal))
            {
                throw new ArgumentException($"The sub-protocol '{subprotocol}' cannot be negotiated for this request. See the WebSocketRequestedProtocols property for the list of sub-protocols that the client has indicated it can understand.", nameof(options));
            }
        }

        _webSocketTransition = new WebSocketTransition(this, userFunc, subprotocol);
        Context.Features.Set(_webSocketTransition);
        Response.StatusCode = 101;
        _webSocketNegotiatedProtocol = subprotocol;
    }

    private bool IsSameOriginRequest()
    {
        var host = Context.Request.Headers.Host.ToString();
        var origin = Context.Request.Headers.Origin.ToString();
        if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(origin))
        {
            return false;
        }

        if (!Uri.TryCreate(Context.Request.Scheme + "://" + host.Trim(), UriKind.Absolute, out var hostUri) || !Uri.TryCreate(origin.Trim(), UriKind.Absolute, out var originUri))
        {
            return false;
        }

        if (originUri.Scheme != "http" && originUri.Scheme != "https")
        {
            return false;
        }

        return hostUri.Scheme == originUri.Scheme && hostUri.Host == originUri.Host && hostUri.Port == originUri.Port;
    }

    private PageInstrumentationService _pageInstrumentationService;

    // Guaranteed not to be null, as in 4.8. Used by System.Web.WebPages when PageInstrumentationService.IsEnabled.
    public PageInstrumentationService PageInstrumentation => _pageInstrumentationService ??= new PageInstrumentationService();
}
