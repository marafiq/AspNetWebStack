// 4.8's DefaultAuthenticationModule (System.Web/Security/BackStopAuthenticationModule.cs), DefaultAuthenticationEventArgs and
// DefaultAuthenticationEventHandler. It runs after the authentication modules (PostAuthenticateRequest, as in IIS integrated
// mode): a request that an earlier module ended with a status above 200 is completed (401 writes 4.8's "Access is denied."
// page), and a request with no user gets an empty GenericPrincipal, which is also put on Thread.CurrentPrincipal.
// As in 4.8's integrated pipeline, the Authenticate event (global.asax DefaultAuthentication_OnAuthenticate) is not supported.
// This runtime starts every request with ASP.NET Core's anonymous ClaimsPrincipal (no claims, no authenticated identity);
// that principal counts as "no user" here, as 4.8 saw no user until an authentication module set one.
#nullable disable
using System.Linq;
using System.Security.Claims;
using System.Security.Principal;
using System.Threading;

namespace System.Web.Security {
  public sealed class DefaultAuthenticationEventArgs : EventArgs {
    readonly HttpContext _Context;
    public HttpContext Context => _Context;
    public DefaultAuthenticationEventArgs(HttpContext context) { _Context = context; }
  }

  public delegate void DefaultAuthenticationEventHandler(object sender, DefaultAuthenticationEventArgs e);

  public sealed class DefaultAuthenticationModule : IHttpModule {
    DefaultAuthenticationEventHandler _eventHandler;

    public DefaultAuthenticationModule() { }

    // 4.8 throws here whenever the integrated pipeline is used, which is always the case on this runtime.
    public event DefaultAuthenticationEventHandler Authenticate {
      add {
        if (HttpRuntime.UsingIntegratedPipeline)
          throw new PlatformNotSupportedException(string.Format(System.Globalization.CultureInfo.CurrentCulture,
            "The {0} method is not supported by IIS integrated pipeline mode.", "DefaultAuthentication.Authenticate"));
        _eventHandler += value;
      }
      remove { _eventHandler -= value; }
    }

    public void Dispose() { }

    public void Init(HttpApplication app) => app.PostAuthenticateRequest += OnEnter;

    void OnAuthenticate(DefaultAuthenticationEventArgs e) => _eventHandler?.Invoke(this, e);

    // ASP.NET Core's default HttpContext.User: a plain ClaimsPrincipal whose identities are unauthenticated and carry no claims.
    internal static bool HasNoUser(HttpContext context) {
      IPrincipal user = context.User;
      if (user == null) return true;
      return user.GetType() == typeof(ClaimsPrincipal) && ((ClaimsPrincipal)user).Identities.All(i => !i.IsAuthenticated && !i.Claims.Any());
    }

    void OnEnter(object source, EventArgs eventArgs) {
      var app = (HttpApplication)source;
      HttpContext context = app.Context;

      if (context.Response.StatusCode > 200) { // Invalid credentials
        if (context.Response.StatusCode == 401) WriteErrorMessage(context);
        app.CompleteRequest();
        return;
      }

      if (HasNoUser(context)) {
        OnAuthenticate(new DefaultAuthenticationEventArgs(context));
        if (context.Response.StatusCode > 200) { // Invalid credentials
          if (context.Response.StatusCode == 401) WriteErrorMessage(context);
          app.CompleteRequest();
          return;
        }
      }

      if (HasNoUser(context)) context.User = new GenericPrincipal(new GenericIdentity(string.Empty, string.Empty), new string[0]);

      Thread.CurrentPrincipal = context.User;
    }

    // 4.8's AuthFailedErrorFormatter.
    static void WriteErrorMessage(HttpContext context) {
      string app = HttpRuntime.AppDomainAppVirtualPath ?? "/";
      context.Response.Write(
        "<html>\r\n    <head>\r\n        <title>Access is denied.</title>\r\n    </head>\r\n    <body bgcolor=\"white\">\r\n" +
        "            <span><H1>Server Error in '" + HttpUtility.HtmlEncode(app) + "' Application.<hr width=100% size=1 color=silver></H1>\r\n" +
        "            <h2> <i>Access is denied.</i> </h2></span>\r\n" +
        "            <b> Description: </b>An error occurred while accessing the resources required to serve this request. This may have been caused by an incorrect user name and/or password.\r\n" +
        "            <br><br>\r\n            <b> Error message 401.1: </b>Logon credentials were not recognized. Make sure you are providing the correct user name and password. Otherwise, contact the Web server's administrator for help.<br><br>\r\n" +
        "    </body>\r\n</html>\r\n");
    }
  }
}
