// Where the runtime raises 4.8's system web events and drives health monitoring's lifetime, hooked into the adapters when
// System.Web loads (RuntimeHooks):
//   - application start: the health monitoring heartbeat starts (4.8: HttpRuntime.FirstRequestInit), then
//     WebApplicationLifetimeEvent ApplicationStart is raised before Application_Start (4.8: HttpApplicationFactory), and
//     HostingEnvironment.ApplicationMonitors is created (4.8 created it with the application domain);
//   - shutdown: WebApplicationLifetimeEvent ApplicationShutdown with the shutdown reason as detail code when shutdown starts,
//     and the providers are flushed and shut down after Application_End (4.8: HttpRuntime.Dispose).
// Unhandled request errors (ErrorHandling.cs) and the forms authentication / URL authorization audits raise their events where
// they happen. 4.8 surfaced a broken <healthMonitoring> section as the application's initialization error; here the error
// is written to System.Diagnostics.Trace and health monitoring stays off.
#nullable disable

namespace System.Web.Management {
    using System.Web.Configuration;
    using System.Web.Hosting;

    internal static class HealthMonitoringRuntime {
        internal static void Init() {
            HttpApplication.ApplicationStartingHook = OnApplicationStarting;
            HostingEnvironment.ShutdownStartingHook = OnShutdownStarting;
            HostingEnvironment.ShutdownCompletedHook = OnShutdownCompleted;
            LowPhysicalMemoryMonitor.CacheSettingsResolver = () => {
                CacheSection cache = (CacheSection)WebConfigurationManager.GetWebApplicationSection("system.web/caching/cache");
                return cache == null ? (CacheSection.DefaultPrivateBytesPollTime, 0) : (cache.PrivateBytesPollTime, cache.PercentagePhysicalMemoryUsedLimit);
            };
        }

        static void OnApplicationStarting(HttpApplication application) {
            try {
                _ = HostingEnvironment.ApplicationMonitors;
            }
            catch (Exception e) {
                System.Diagnostics.Trace.TraceError("The application monitors could not be started: " + e);
            }

            try {
                HealthMonitoringManager.StartHealthMonitoringHeartbeat();
                WebBaseEvent.RaiseSystemEvent(application, WebEventCodes.ApplicationStart);
            }
            catch (Exception e) {
                System.Diagnostics.Trace.TraceError("Health monitoring could not be started: " + e);
            }
        }

        static void OnShutdownStarting() {
            try {
                WebBaseEvent.RaiseSystemEvent(null, WebEventCodes.ApplicationShutdown,
                        WebApplicationLifetimeEvent.DetailCodeFromShutdownReason(HostingEnvironment.ShutdownReason));
            }
            catch (Exception e) {
                System.Diagnostics.Trace.TraceError("The application shutdown web event could not be raised: " + e);
            }
        }

        static void OnShutdownCompleted() {
            try {
                HealthMonitoringManager.Shutdown();
            }
            catch (Exception e) {
                System.Diagnostics.Trace.TraceError("Health monitoring could not be shut down: " + e);
            }
        }
    }
}
