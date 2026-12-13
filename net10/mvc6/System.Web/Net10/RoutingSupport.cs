// Internal helpers MVC 5's routing code calls, copied from the .NET Framework reference source (UI/Util.cs).
namespace System.Web.UI {
  internal static class Util {
    internal static string GetUrlWithApplicationPath(HttpContextBase context, string url) {
      string appPath = context.Request.ApplicationPath ?? String.Empty;
      if (!appPath.EndsWith("/", StringComparison.OrdinalIgnoreCase)) appPath += "/";
      return context.Response.ApplyAppPathModifier(appPath + url);
    }
  }
}
namespace System.Web {
  // .NET Framework telemetry hook; nothing to report on .NET 10.
  internal static class TelemetryLogger { internal static void LogHttpHandler(Type t) { } }
}
