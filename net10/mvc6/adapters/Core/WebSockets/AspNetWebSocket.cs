// System.Web.WebSockets on ASP.NET Core. 4.8 ran WebSockets over IIS's native WebSocket module (WebSocketPipe); here the
// request is upgraded with ASP.NET Core's WebSocket support (app.UseWebSockets()) once the System.Web pipeline has run
// (after EndRequest, as on IIS), and the application's func gets an AspNetWebSocketContext over the accepted socket.
#nullable disable
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Net;
using System.Net.WebSockets;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Caching;
using System.Web.Profile;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace System.Web.WebSockets
{
    public sealed class AspNetWebSocketOptions
    {
        private string _subProtocol;

        public bool RequireSameOrigin { get; set; }

        public string SubProtocol
        {
            get => _subProtocol;
            set
            {
                if (value != null && !SubProtocolUtil.IsValidSubProtocolName(value))
                {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }

                _subProtocol = value;
            }
        }
    }

    // 4.8's AspNetWebSocket wrapped IIS's native pipe; this one wraps the socket ASP.NET Core accepted.
    public sealed class AspNetWebSocket : WebSocket
    {
        private readonly WebSocket _inner;
        private readonly string _subProtocol;
        private int _disposed;

        internal AspNetWebSocket(WebSocket inner, string subProtocol)
        {
            _inner = inner;
            _subProtocol = subProtocol;
        }

        public override WebSocketCloseStatus? CloseStatus
        {
            get
            {
                ThrowIfDisposed();
                return _inner.CloseStatus;
            }
        }

        public override string CloseStatusDescription
        {
            get
            {
                ThrowIfDisposed();
                return _inner.CloseStatusDescription;
            }
        }

        public override WebSocketState State
        {
            get
            {
                ThrowIfDisposed();
                return _inner.State;
            }
        }

        public override string SubProtocol
        {
            get
            {
                ThrowIfDisposed();
                return _subProtocol;
            }
        }

        public override void Abort()
        {
            if (Volatile.Read(ref _disposed) == 0)
            {
                _inner.Abort();
            }
        }

        public override Task CloseAsync(WebSocketCloseStatus closeStatus, string statusDescription, CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            return _inner.CloseAsync(closeStatus, statusDescription, cancellationToken);
        }

        public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string statusDescription, CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            return _inner.CloseOutputAsync(closeStatus, statusDescription, cancellationToken);
        }

        // 4.8: Dispose is a no-op for the application; the runtime disposes the socket when the user's func completes.
        public override void Dispose()
        {
        }

        internal void DisposeInternal()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                _inner.Dispose();
            }
        }

        public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            return _inner.ReceiveAsync(buffer, cancellationToken);
        }

        public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
        {
            ThrowIfDisposed();
            return _inner.SendAsync(buffer, messageType, endOfMessage, cancellationToken);
        }

        private void ThrowIfDisposed()
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                throw new ObjectDisposedException(GetType().FullName);
            }
        }
    }

    public abstract class AspNetWebSocketContext : System.Net.WebSockets.WebSocketContext
    {
        internal static int _connectionCount;

        public virtual string AnonymousID => throw new NotImplementedException();

        public virtual HttpApplicationStateBase Application => throw new NotImplementedException();

        public virtual string ApplicationPath => throw new NotImplementedException();

        public virtual Cache Cache => throw new NotImplementedException();

        public virtual HttpClientCertificate ClientCertificate => throw new NotImplementedException();

        public static int ConnectionCount => Volatile.Read(ref _connectionCount);

        public override CookieCollection CookieCollection => throw new NotImplementedException();

        public virtual HttpCookieCollection Cookies => throw new NotImplementedException();

        public virtual string FilePath => throw new NotImplementedException();

        public override NameValueCollection Headers => throw new NotImplementedException();

        public override bool IsAuthenticated => throw new NotImplementedException();

        public virtual bool IsClientConnected => throw new NotImplementedException();

        public virtual bool IsDebuggingEnabled => throw new NotImplementedException();

        public override bool IsLocal => throw new NotImplementedException();

        public override bool IsSecureConnection => throw new NotImplementedException();

        public virtual IDictionary Items => throw new NotImplementedException();

        public virtual WindowsIdentity LogonUserIdentity => throw new NotImplementedException();

        public override string Origin => throw new NotImplementedException();

        public virtual string Path => throw new NotImplementedException();

        public virtual string PathInfo => throw new NotImplementedException();

        public virtual ProfileBase Profile => throw new NotImplementedException();

        public virtual NameValueCollection QueryString => throw new NotImplementedException();

        public virtual string RawUrl => throw new NotImplementedException();

        public override Uri RequestUri => throw new NotImplementedException();

        public override string SecWebSocketKey => throw new NotImplementedException();

        public override IEnumerable<string> SecWebSocketProtocols => throw new NotImplementedException();

        public override string SecWebSocketVersion => throw new NotImplementedException();

        public virtual HttpServerUtilityBase Server => throw new NotImplementedException();

        public virtual NameValueCollection ServerVariables => throw new NotImplementedException();

        public virtual DateTime Timestamp => throw new NotImplementedException();

        public virtual UnvalidatedRequestValuesBase Unvalidated => throw new NotImplementedException();

        public virtual Uri UrlReferrer => throw new NotImplementedException();

        public override IPrincipal User => throw new NotImplementedException();

        public virtual string UserAgent => throw new NotImplementedException();

        public virtual string UserHostAddress => throw new NotImplementedException();

        public virtual string UserHostName => throw new NotImplementedException();

        public virtual string[] UserLanguages => throw new NotImplementedException();

        public override WebSocket WebSocket => throw new NotImplementedException();
    }

    internal sealed class AspNetWebSocketContextImpl : AspNetWebSocketContext
    {
        private readonly HttpContextBase _httpContext;
        private readonly HttpContextCore _core;
        private readonly AspNetWebSocket _webSocket;
        private CookieCollection _cookieCollection;

        public AspNetWebSocketContextImpl(HttpContextBase httpContext, HttpContextCore core, AspNetWebSocket webSocket)
        {
            _httpContext = httpContext;
            _core = core;
            _webSocket = webSocket;
        }

        public override string AnonymousID => _httpContext.Request.AnonymousID;

        public override HttpApplicationStateBase Application => _httpContext.Application;

        public override string ApplicationPath => _httpContext.Request.ApplicationPath;

        public override Cache Cache => _httpContext.Cache;

        public override HttpClientCertificate ClientCertificate => _httpContext.Request.ClientCertificate;

        public override CookieCollection CookieCollection
        {
            get
            {
                if (_cookieCollection == null)
                {
                    // converts a System.Web.HttpCookieCollection to a System.Net.CookieCollection
                    var cc = new CookieCollection();
                    var hcc = Cookies;
                    for (var i = 0; i < hcc.Count; i++)
                    {
                        var cookie = hcc.Get(i);
                        cc.Add(new Cookie
                        {
                            Name = cookie.Name,
                            Value = cookie.Value,
                            HttpOnly = cookie.HttpOnly,
                            Path = cookie.Path,
                            Secure = cookie.Secure,
                            Domain = cookie.Domain,
                            Expires = cookie.Expires,
                        });
                    }

                    _cookieCollection = cc;
                }

                return _cookieCollection;
            }
        }

        public override HttpCookieCollection Cookies => _httpContext.Request.Cookies;

        public override string FilePath => _httpContext.Request.FilePath;

        public override NameValueCollection Headers => _httpContext.Request.Headers;

        public override bool IsAuthenticated => _httpContext.Request.IsAuthenticated;

        public override bool IsClientConnected => !_core.RequestAborted.IsCancellationRequested;

        public override bool IsDebuggingEnabled => _httpContext.IsDebuggingEnabled;

        public override bool IsLocal => _httpContext.Request.IsLocal;

        public override bool IsSecureConnection => _httpContext.Request.IsSecureConnection;

        public override IDictionary Items => _httpContext.Items;

        public override WindowsIdentity LogonUserIdentity => _httpContext.Request.LogonUserIdentity;

        public override string Origin => Headers["Origin"];

        public override string Path => _httpContext.Request.Path;

        public override string PathInfo => _httpContext.Request.PathInfo;

        public override ProfileBase Profile => _httpContext.Profile;

        public override NameValueCollection QueryString => _httpContext.Request.QueryString;

        public override string RawUrl => _httpContext.Request.RawUrl;

        public override Uri RequestUri => _httpContext.Request.Url;

        public override string SecWebSocketKey => Headers["Sec-WebSocket-Key"];

        public override IEnumerable<string> SecWebSocketProtocols => _httpContext.WebSocketRequestedProtocols;

        public override string SecWebSocketVersion => Headers["Sec-WebSocket-Version"];

        public override HttpServerUtilityBase Server => _httpContext.Server;

        public override NameValueCollection ServerVariables => _httpContext.Request.ServerVariables;

        public override DateTime Timestamp => _httpContext.Timestamp;

        public override UnvalidatedRequestValuesBase Unvalidated => _httpContext.Request.Unvalidated;

        public override Uri UrlReferrer => _httpContext.Request.UrlReferrer;

        public override IPrincipal User => _httpContext.User;

        public override string UserAgent => _httpContext.Request.UserAgent;

        public override string UserHostAddress => _httpContext.Request.UserHostAddress;

        public override string UserHostName => _httpContext.Request.UserHostName;

        public override string[] UserLanguages => _httpContext.Request.UserLanguages;

        public override WebSocket WebSocket => _webSocket;
    }

    // RFC 6455 / RFC 2616 sub-protocol token rules, from 4.8's SubProtocolUtil.
    internal static class SubProtocolUtil
    {
        private static readonly char[] _lwsTrimChars = { ' ', '\t' };
        private static readonly char[] _splitChars = { ',' };

        public static bool IsValidSubProtocolName(string subprotocol) => !string.IsNullOrEmpty(subprotocol) && subprotocol.All(IsValidSubProtocolChar);

        private static bool IsValidSubProtocolChar(char c) => '!' <= c && c <= '~' && !IsSeparatorChar(c);

        private static bool IsSeparatorChar(char c) => c is '(' or ')' or '<' or '>' or '@' or ',' or ';' or ':' or '\\' or '"' or '/' or '[' or ']' or '?' or '=' or '{' or '}' or ' ' or '\t';

        // Returns the sub-protocols of a Sec-WebSocket-Protocol header, or null if it is improperly formatted.
        public static List<string> ParseHeader(string headerValue)
        {
            if (headerValue == null)
            {
                return null;
            }

            var subprotocols = new List<string>();
            foreach (var candidate in headerValue.Split(_splitChars))
            {
                var trimmed = candidate.Trim(_lwsTrimChars);
                if (trimmed.Length == 0)
                {
                    continue;
                }

                if (!IsValidSubProtocolName(trimmed))
                {
                    return null;
                }

                subprotocols.Add(trimmed);
            }

            return subprotocols.Count == 0 ? null : subprotocols;
        }
    }

    // The pending upgrade AcceptWebSocketRequest recorded. The adapters' response feature runs it in place of completing the
    // response once the System.Web pipeline is done (after EndRequest), which is when IIS switched the request to WebSockets.
    internal sealed class WebSocketTransition
    {
        private readonly HttpContext _context;
        private readonly Func<AspNetWebSocketContext, Task> _userFunc;
        private readonly string _subProtocol;
        private int _started;

        public WebSocketTransition(HttpContext context, Func<AspNetWebSocketContext, Task> userFunc, string subProtocol)
        {
            _context = context;
            _userFunc = userFunc;
            _subProtocol = subProtocol;
        }

        public bool TryStart() => Interlocked.Exchange(ref _started, 1) == 0;

        public async Task RunAsync()
        {
            var core = _context.Context;
            AspNetWebSocket webSocket = null;
            try
            {
                var accepted = await core.WebSockets.AcceptWebSocketAsync(_subProtocol).ConfigureAwait(false);
                webSocket = new AspNetWebSocket(accepted, _subProtocol);
                Interlocked.Increment(ref AspNetWebSocketContext._connectionCount);
                try
                {
                    HttpContext.Current = _context;
                    await _userFunc(new AspNetWebSocketContextImpl(new HttpContextWrapper(_context), core, webSocket)).ConfigureAwait(false);
                }
                finally
                {
                    Interlocked.Decrement(ref AspNetWebSocketContext._connectionCount);
                }
            }
            catch (Exception ex)
            {
                // 4.8 raised a runtime error web event (event log); the connection is aborted below.
                core.RequestServices?.GetService<ILoggerFactory>()?.CreateLogger("System.Web.WebSockets").LogError(ex, "Unhandled exception in the WebSocket handler for {Path}.", core.Request.Path);
            }
            finally
            {
                if (webSocket != null)
                {
                    if (webSocket.State is not (WebSocketState.Closed or WebSocketState.Aborted))
                    {
                        webSocket.Abort();
                    }

                    webSocket.DisposeInternal();
                }
            }
        }
    }
}
