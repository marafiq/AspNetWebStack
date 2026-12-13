// 4.8's System.Diagnostics listeners for ASP.NET tracing. WebPageTraceListener forwards System.Diagnostics.Trace output into the
// current request's TraceContext (so it shows in TraceFinished's records). IisTraceListener wrote to IIS's failed-request
// tracing through the IIS7 worker request; there is no IIS here, so it accepts and drops everything.
#nullable disable
using System.Diagnostics;
using System.Globalization;

namespace System.Web {
  public class WebPageTraceListener : TraceListener {
    public WebPageTraceListener() { }

    bool Skip(string message) => Filter != null && !Filter.ShouldTrace(null, string.Empty, TraceEventType.Verbose, 0, message, null, null, null);

    public override void Write(string message) {
      if (Skip(message)) return;
      HttpContext.Current?.Trace.WriteInternal(message, false);
    }

    public override void Write(string message, string category) {
      if (Skip(message)) return;
      HttpContext.Current?.Trace.WriteInternal(category, message, false);
    }

    public override void WriteLine(string message) {
      if (Skip(message)) return;
      HttpContext.Current?.Trace.WriteInternal(message, false);
    }

    public override void WriteLine(string message, string category) {
      if (Skip(message)) return;
      HttpContext.Current?.Trace.WriteInternal(category, message, false);
    }

    public override void TraceEvent(TraceEventCache eventCache, string source, TraceEventType severity, int id, string message) {
      if (Filter != null && !Filter.ShouldTrace(eventCache, source, severity, id, message, null, null, null)) return;
      var context = HttpContext.Current;
      if (context == null) return;
      string text = "Event " + id + ": " + message;
      if (severity <= TraceEventType.Warning) context.Trace.WarnInternal(source, text, false);
      else context.Trace.WriteInternal(source, text, false);
    }

    public override void TraceEvent(TraceEventCache eventCache, string source, TraceEventType severity, int id, string format, params object[] args) =>
      TraceEvent(eventCache, source, severity, id, string.Format(CultureInfo.InvariantCulture, format, args));
  }

  public sealed class IisTraceListener : TraceListener {
    public IisTraceListener() { }

    public override void Write(string message) { }
    public override void Write(string message, string category) { }
    public override void WriteLine(string message) { }
    public override void WriteLine(string message, string category) { }
    public override void TraceData(TraceEventCache eventCache, string source, TraceEventType eventType, int id, object data) { }
    public override void TraceData(TraceEventCache eventCache, string source, TraceEventType eventType, int id, params object[] data) { }
    public override void TraceEvent(TraceEventCache eventCache, string source, TraceEventType severity, int id, string message) { }
    public override void TraceEvent(TraceEventCache eventCache, string source, TraceEventType severity, int id, string format, params object[] args) { }
  }
}
