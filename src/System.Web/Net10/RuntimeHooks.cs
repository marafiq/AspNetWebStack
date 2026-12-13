// Routing lives in the adapters assembly next to HttpContextBase (so HttpRequestBase.RequestContext can be a real member, as in 4.8).
// The pieces the adapters assembly needs from System.Web (routing, web.config, resources) are handed over here when System.Web loads.
using System.Runtime.CompilerServices;

namespace System.Web.Net10 {
  internal static class RuntimeHooks {
    [ModuleInitializer]
    internal static void Init() {
      // web.config sections, and the resource providers (<globalization resourceProviderFactoryType> or App_GlobalResources /
      // App_LocalResources) for HttpContext.GetSection and Get*ResourceObject.
      HttpContext.SectionResolver = name => System.Web.Configuration.WebConfigurationManager.GetSection(name);
      HttpContext.AppSectionResolver = name => System.Web.Configuration.WebConfigurationManager.GetWebApplicationSection(name);
      HttpContext.GlobalResourceResolver = (classKey, resourceKey, culture) => System.Web.Compilation.ResourceExpressionBuilder.GetGlobalResourceObject(classKey, resourceKey, null, null, culture);
      HttpContext.LocalResourceResolver = System.Web.Compilation.ResourceExpressionBuilder.GetLocalResourceObject;
      // HttpContext.IsDebuggingEnabled: <compilation debug> for the request's path, as 4.8's CompilationUtil.IsDebuggingEnabled.
      HttpContext.DebuggingEnabledResolver = context =>
        System.Web.Configuration.WebConfigurationManager.GetSection("system.web/compilation", context.Request.Path) is System.Web.Configuration.CompilationSection c && c.Debug;
      System.Web.Routing.RouteCollection.PageRouteHandlerFactory = (file, check) => new System.Web.Routing.PageRouteHandler(file, check);
      System.Web.Routing.UrlRoutingModule.FormsAuthRequired = () => System.Web.Security.FormsAuthenticationModule.s_FormsAuthActive;
      System.Web.SessionState.SessionStateHooks.InProcSettings = () => {
        try {
          if (System.Web.Configuration.WebConfigurationManager.GetWebApplicationSection("system.web/sessionState") is System.Web.Configuration.SessionStateSection s)
            return (string.IsNullOrEmpty(s.CookieName) ? "ASP.NET_SessionId" : s.CookieName, (int)Math.Max(1, s.Timeout.TotalMinutes));
        }
        catch { }
        return ("ASP.NET_SessionId", 20);
      };
      System.Web.Routing.UrlRoutingModule.ReportUrlAuthorizationFailure = (ctx, source) => System.Web.Security.UrlAuthorizationModule.ReportUrlAuthorizationFailure(ctx, source);
      // As 4.8: HostingEnvironment.ApplicationMonitors starts with the application, and the memory monitors read <cache>.
      HttpApplication.ApplicationStartingHook = application => {
        try { _ = System.Web.Hosting.HostingEnvironment.ApplicationMonitors; }
        catch (Exception e) { System.Diagnostics.Trace.TraceError("The application monitors could not be started: " + e); }
      };
      System.Web.Hosting.LowPhysicalMemoryMonitor.CacheSettingsResolver = () => {
        var cache = (System.Web.Configuration.CacheSection)System.Web.Configuration.WebConfigurationManager.GetWebApplicationSection("system.web/caching/cache");
        return cache == null ? (System.Web.Configuration.CacheSection.DefaultPrivateBytesPollTime, 0) : (cache.PrivateBytesPollTime, cache.PercentagePhysicalMemoryUsedLimit);
      };
      // Errors thrown by module and global.asax request events: Application_Error, then the error page (4.8's ReportRuntimeError).
      HttpApplication.ReportRuntimeErrorHook = ErrorHandlingHandler.ReportEventError;
      // Request.Browser from HttpCapabilitiesBase.BrowserCapabilitiesProvider or <browserCaps provider="...">.
      System.Web.Configuration.HttpCapabilitiesBase.ConfiguredProviderResolver = System.Web.Configuration.BrowserCapsProviderConfig.GetConfiguredProvider;
      System.Web.Configuration.HttpCapabilitiesDefaultProvider.AppConfigResolver = System.Web.Configuration.BrowserCapsProviderConfig.GetAppConfig;
    }
  }
}
