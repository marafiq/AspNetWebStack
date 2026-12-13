// Hooks the adapters' HttpContext/HttpApplication/HttpResponse call into System.Web for tracing and output caching:
// <system.web><trace> for TraceContext (4.8's TraceSection, read by hand because machine.config doesn't know it here),
// HttpApplication.GetOutputCacheProviderName's default (OutputCache.DefaultProviderName) and HttpResponse.RemoveOutputCacheItem.
#nullable disable
using System.IO;
using System.Runtime.CompilerServices;
using System.Web.Caching;
using System.Web.Hosting;
using System.Xml.Linq;

namespace System.Web.Net10 {
  internal static class TraceSupport {
    [ModuleInitializer]
    internal static void Initialize() {
      TraceProfile.Loader = LoadTraceSettings;
      // The data trace.axd shows for each traced request (4.8's TraceContext DataSet).
      TraceProfile.RequestDataFactory = System.Web.Handlers.TraceHandler.CreateRequestData;
      HttpApplication.DefaultOutputCacheProviderName = () => OutputCache.DefaultProviderName;
      HttpResponse.RemoveOutputCacheItemHook = OutputCacheModule.RemoveItem;
    }

    static TraceProfile.Settings LoadTraceSettings() {
      var settings = new TraceProfile.Settings();
      var root = HostingEnvironment.ApplicationPhysicalPath;
      if (root == null) return settings;
      var file = Path.Combine(root, "Web.config");
      if (!File.Exists(file)) file = Path.Combine(root, "web.config");
      if (!File.Exists(file)) return settings;
      var trace = XDocument.Load(file).Root?.Element("system.web")?.Element("trace");
      if (trace == null) return settings;
      string A(string name) => (string)trace.Attribute(name);
      if (A("enabled") is { } enabled) settings.Enabled = bool.Parse(enabled);
      if (A("pageOutput") is { } pageOutput) settings.PageOutput = bool.Parse(pageOutput);
      if (A("localOnly") is { } localOnly) settings.LocalOnly = bool.Parse(localOnly);
      if (A("mostRecent") is { } mostRecent) settings.MostRecent = bool.Parse(mostRecent);
      if (A("writeToDiagnosticsTrace") is { } diag) settings.WriteToDiagnosticsTrace = bool.Parse(diag);
      if (A("requestLimit") is { } limit) settings.RequestLimit = int.Parse(limit, System.Globalization.CultureInfo.InvariantCulture);
      if (A("traceMode") is { } mode) settings.OutputMode = Enum.Parse<TraceMode>(mode, ignoreCase: false);
      return settings;
    }
  }
}
