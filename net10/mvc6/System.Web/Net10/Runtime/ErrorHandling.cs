// 4.8's handling of an exception thrown by a handler: Context.AddError, Application_Error, then the status code from the
// exception and either the custom error page or the "Server Error in '/' Application" page, per <customErrors>.
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;
using System.Web.Hosting;
using System.Web.SessionState;
using System.Xml.Linq;

namespace System.Web.Net10 {
  public static class CustomErrors {
    static readonly Lazy<(string Mode, string DefaultRedirect)> _config = new(() => {
      try {
        var file = Path.Combine(HostingEnvironment.ApplicationPhysicalPath, "Web.config");
        if (!File.Exists(file)) file = Path.Combine(HostingEnvironment.ApplicationPhysicalPath, "web.config");
        var ce = XDocument.Load(file).Root?.Element("system.web")?.Element("customErrors");
        return ((string)ce?.Attribute("mode") ?? "RemoteOnly", (string)ce?.Attribute("defaultRedirect"));
      } catch { return ("RemoteOnly", null); }
    });
    public static bool IsEnabled(bool isLocal) => _config.Value.Mode switch {
      var m when m.Equals("On", StringComparison.OrdinalIgnoreCase) => true,
      var m when m.Equals("Off", StringComparison.OrdinalIgnoreCase) => false,
      _ => !isLocal,
    };
    public static string DefaultRedirect => _config.Value.DefaultRedirect;
  }

  // Wraps the handler the routing module chose, keeping its session markers.
  public class ErrorHandlingHandler : HttpTaskAsyncHandler {
    static readonly MethodInfo _invokeEvent = typeof(HttpApplication).GetMethod("InvokeEvent", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly Type _appEvent = typeof(HttpApplication).Assembly.GetType("Microsoft.AspNetCore.SystemWebAdapters.ApplicationEvent")
                                     ?? typeof(HttpApplication).Assembly.GetTypes().First(t => t.Name == "ApplicationEvent");
    public IHttpHandler Inner { get; }
    protected ErrorHandlingHandler(IHttpHandler inner) => Inner = inner;
    public static IHttpHandler Wrap(IHttpHandler inner) => inner switch {
      null => null,
      ErrorHandlingHandler => inner,
      IReadOnlySessionState => new WithReadOnlySession(inner),
      IRequiresSessionState => new WithSession(inner),
      _ => new ErrorHandlingHandler(inner),
    };
    sealed class WithSession(IHttpHandler i) : ErrorHandlingHandler(i), IRequiresSessionState { }
    sealed class WithReadOnlySession(IHttpHandler i) : ErrorHandlingHandler(i), IReadOnlySessionState { }

    public override bool IsReusable => false;

    public override async Task ProcessRequestAsync(HttpContext context) {
      try {
        switch (Inner) {
          case HttpTaskAsyncHandler t: await t.ProcessRequestAsync(context); break;
          case IHttpAsyncHandler a: await Task.Factory.FromAsync((cb, s) => a.BeginProcessRequest(context, cb, s), a.EndProcessRequest, null); break;
          default: Inner.ProcessRequest(context); break;
        }
      } catch (Exception ex) when (ex.GetType().Name != "RequestEndException") {
        context.AddError(ex);
        try { if (context.ApplicationInstance is { } app) _invokeEvent?.Invoke(app, new[] { Enum.Parse(_appEvent, "Error") }); }
        catch (TargetInvocationException tie) when (tie.InnerException != null && tie.InnerException.GetType().Name == "RequestEndException") { throw tie.InnerException; }
        var error = context.Error;
        if (error == null) return; // Application_Error called Server.ClearError()
        // 4.8 still had the error set when the session state module released the session at EndRequest, so it did not save it.
        context.Items[SessionStateModule.HandlerErrorKey] = error;
        context.ClearError();
        WriteError(context, error);
      }
    }

    // An error thrown by a module or global.asax request event, after Application_Error (HttpApplication.ReportRuntimeErrorHook).
    internal static void ReportEventError(HttpContext context) {
      var error = context.Error;
      if (error == null) return; // Application_Error called Server.ClearError()
      context.Items[SessionStateModule.HandlerErrorKey] = error;
      context.ClearError();
      WriteError(context, error);
    }

    static void WriteError(HttpContext context, Exception error) {
      var status = error is HttpException h ? h.GetHttpCode() : 500;
      var response = context.Response;
      // As 4.8's HttpResponse.ReportRuntimeError: a WebRequestErrorEvent/WebErrorEvent for <healthMonitoring>, except for 404.
      if (HttpException.GetHttpCodeForException(error) != 404) System.Web.Management.WebBaseEvent.RaiseRuntimeError(error, response);
      try { response.Clear(); } catch { }
      response.StatusCode = status;
      response.TrySkipIisCustomErrors = true;
      if (CustomErrors.IsEnabled(context.Request.IsLocal) && !string.IsNullOrEmpty(CustomErrors.DefaultRedirect)) {
        response.Redirect(CustomErrors.DefaultRedirect + "?aspxerrorpath=" + Uri.EscapeDataString(context.Request.Path), false);
        return;
      }
      var root = error is HttpException && error.InnerException != null ? error.InnerException : error;
      var detail = CustomErrors.IsEnabled(context.Request.IsLocal) ? "" :
        $"<p><b>Exception Details:</b> {WebUtility.HtmlEncode(root.GetType().FullName)}: {WebUtility.HtmlEncode(root.Message)}</p><pre>{WebUtility.HtmlEncode(error.ToString())}</pre>";
      var title = CustomErrors.IsEnabled(context.Request.IsLocal) ? "Runtime Error" : WebUtility.HtmlEncode(error.Message);
      response.ContentType = "text/html";
      response.Write($"<!DOCTYPE html><html><head><title>{title}</title></head><body><h1>Server Error in '{HttpRuntime.AppDomainAppVirtualPath}' Application.</h1><h2><i>{title}</i></h2>{detail}</body></html>");
    }
  }

  // Wraps whatever handler routing mapped, right after mapping, as 4.8's HttpRuntime caught handler exceptions.
  public sealed class ErrorHandlingModule : IHttpModule {
    public void Init(HttpApplication application) => application.PostMapRequestHandler += (s, e) => {
      var ctx = ((HttpApplication)s).Context;
      if (ctx.Handler != null && ctx.Handler is not ErrorHandlingHandler) ctx.RemapHandler(ErrorHandlingHandler.Wrap(ctx.Handler));
    };
    public void Dispose() { }
  }
}
