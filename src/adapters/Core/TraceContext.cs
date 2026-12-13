// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

// 4.8's TraceContext (System.Web/UI/TraceContext.cs). The per-request DataSet 4.8 kept for trace.axd is built at the end of the
// request by System.Web (TraceProfile.RequestDataFactory) from the records and the time each was written; TraceProfile keeps the
// last requests for System.Web.Handlers.TraceHandler as 4.8's Profiler did.
// Write/Warn collect TraceContextRecords while tracing is enabled (<system.web><trace enabled> or IsEnabled = true), copy
// them to System.Diagnostics.Trace when <trace writeToDiagnosticsTrace="true">, and TraceFinished is raised with the records
// at the end of the request (after EndRequest, where 4.8's HttpApplication.ReleaseAppInstance ran Profiler.EndRequest).
// Records are also passed to the adapters' ITraceContext (AddLoggingTraceContext) when one is registered.
#nullable disable
using System.Collections;
using System.ComponentModel;
using System.Text;
using System.Threading;
using Microsoft.AspNetCore.SystemWebAdapters;
using Microsoft.Extensions.DependencyInjection;

namespace System.Web;

public sealed partial class TraceContext
{
    private enum TraceEnable
    {
        Default,
        Enable,
        Disable,
    }

    private static readonly object EventTraceFinished = new();

    private readonly HttpContext _context;
    private readonly ITraceContext _sink;
    private readonly EventHandlerList _events = new();
    private readonly ArrayList _traceRecords = new();
    private readonly System.Collections.Generic.List<long> _recordTimestamps = new();
    private TraceMode _traceMode;
    private TraceEnable _isEnabled;
    private bool _writing;
    private bool _ended;

    public TraceContext(HttpContext context)
    {
        _traceMode = TraceMode.Default;
        _isEnabled = TraceEnable.Default;
        _context = context;
        try
        {
            _sink = context?.Context?.RequestServices?.GetService<ITraceContext>();
        }
        catch (ObjectDisposedException)
        {
        }
    }

    public TraceMode TraceMode
    {
        get => _traceMode == TraceMode.Default ? TraceProfile.OutputMode : _traceMode;
        set
        {
            if (value < TraceMode.SortByTime || value > TraceMode.Default)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            _traceMode = value;
        }
    }

    public bool IsEnabled
    {
        get => _isEnabled == TraceEnable.Default ? TraceProfile.IsEnabled : _isEnabled == TraceEnable.Enable;
        set => _isEnabled = value ? TraceEnable.Enable : TraceEnable.Disable;
    }

    // <trace pageOutput>: 4.8 rendered the trace only at the end of a Web Forms Page.
    internal bool PageOutput => _isEnabled == TraceEnable.Default ? TraceProfile.PageOutput(_context) : _isEnabled == TraceEnable.Enable;

    public event TraceContextEventHandler TraceFinished
    {
        add => _events.AddHandler(EventTraceFinished, value);
        remove => _events.RemoveHandler(EventTraceFinished, value);
    }

    internal ICollection TraceRecords => _traceRecords;

    // Stopwatch timestamps of TraceRecords, in the same order (4.8's From First(s) / From Last(s) columns).
    internal System.Collections.Generic.IReadOnlyList<long> RecordTimestamps => _recordTimestamps;

    public void Write(string message) => Write(string.Empty, message, null, false, TraceProfile.WriteToDiagnosticsTrace);

    public void Write(string category, string message) => Write(category, message, null, false, TraceProfile.WriteToDiagnosticsTrace);

    public void Write(string category, string message, Exception errorInfo) => Write(category, message, errorInfo, false, TraceProfile.WriteToDiagnosticsTrace);

    public void Warn(string message) => Write(string.Empty, message, null, true, TraceProfile.WriteToDiagnosticsTrace);

    public void Warn(string category, string message) => Write(category, message, null, true, TraceProfile.WriteToDiagnosticsTrace);

    public void Warn(string category, string message, Exception errorInfo) => Write(category, message, errorInfo, true, TraceProfile.WriteToDiagnosticsTrace);

    // Used by System.Web's WebPageTraceListener, which must not echo back into System.Diagnostics.Trace.
    internal void WriteInternal(string message, bool writeToDiagnostics) => Write(string.Empty, message, null, false, writeToDiagnostics);

    internal void WriteInternal(string category, string message, bool writeToDiagnostics) => Write(category, message, null, false, writeToDiagnostics);

    internal void WarnInternal(string category, string message, bool writeToDiagnostics) => Write(category, message, null, true, writeToDiagnostics);

    private void Write(string category, string message, Exception errorInfo, bool isWarning, bool writeToDiagnostics)
    {
        lock (this)
        {
            // Bail if trace isn't enabled or this is from our call to System.Diagnostics.Trace below.
            if (!IsEnabled || _writing || _ended)
            {
                return;
            }

            category ??= string.Empty;
            message ??= string.Empty;

            var msg = message;
            if (errorInfo != null)
            {
                var eMsg = errorInfo.Message ?? string.Empty;
                var eTrace = errorInfo.StackTrace ?? string.Empty;
                msg = new StringBuilder(message.Length + eMsg.Length + eTrace.Length).Append(message).Append(" -- ").Append(eMsg).Append(": ").Append(eTrace).ToString();
            }

            if (writeToDiagnostics)
            {
                _writing = true;
                try
                {
                    System.Diagnostics.Trace.WriteLine(msg, category);
                }
                finally
                {
                    _writing = false;
                }
            }

            if (_sink is { } sink)
            {
                if (isWarning)
                {
                    sink.Warn(message, category.Length == 0 ? null : category, errorInfo);
                }
                else
                {
                    sink.Write(message, category.Length == 0 ? null : category, errorInfo);
                }
            }

            _traceRecords.Add(new TraceContextRecord(category, message, isWarning, errorInfo));
            _recordTimestamps.Add(System.Diagnostics.Stopwatch.GetTimestamp());
        }
    }

    // 4.8: TraceContext.EndRequest, called from Profiler.EndRequest once the request is done.
    internal void EndRequest()
    {
        if (_ended)
        {
            return;
        }

        _ended = true;
        ((TraceContextEventHandler)_events[EventTraceFinished])?.Invoke(this, new TraceContextEventArgs(_traceRecords));
    }
}

public enum TraceMode
{
    SortByTime,
    SortByCategory,
    Default,
}

public delegate void TraceContextEventHandler(object sender, TraceContextEventArgs e);

public sealed class TraceContextEventArgs : EventArgs
{
    private readonly ICollection _records;

    public TraceContextEventArgs(ICollection records) => _records = records;

    public ICollection TraceRecords => _records;
}

public class TraceContextRecord
{
    private readonly string _category;
    private readonly string _message;
    private readonly bool _isWarning;
    private readonly Exception _errorInfo;

    public TraceContextRecord(string category, string msg, bool isWarning, Exception errorInfo)
    {
        _category = category;
        _message = msg;
        _isWarning = isWarning;
        _errorInfo = errorInfo;
    }

    public string Category => _category;

    public Exception ErrorInfo => _errorInfo;

    public string Message => _message;

    public bool IsWarning => _isWarning;
}

// 4.8's System.Web.Util.Profiler: the application-wide <system.web><trace> settings and the request limit.
internal static class TraceProfile
{
    internal sealed class Settings
    {
        public bool Enabled;
        public bool PageOutput;
        public bool LocalOnly = true;
        public bool MostRecent;
        public int RequestLimit = 10;
        public TraceMode OutputMode = TraceMode.SortByTime;
        public bool WriteToDiagnosticsTrace;
    }

    // System.Web reads <system.web><trace> and hands it over here (System.Web.Net10.TraceSupport).
    internal static Func<Settings> Loader;

    // Set by System.Web: builds the data trace.axd shows for a finished request (4.8: TraceContext.GetData's DataSet).
    internal static Func<HttpContext, TraceContext, object> RequestDataFactory;

    // 4.8's Profiler._requests: the data of the traced requests, oldest first.
    private static readonly System.Collections.Generic.Queue<object> _requestData = new();

    private static readonly object _lock = new();
    private static Settings _settings;
    private static bool _isEnabled;
    private static int _requests;

    private static Settings Current
    {
        get
        {
            if (Volatile.Read(ref _settings) is { } s)
            {
                return s;
            }

            lock (_lock)
            {
                if (_settings == null)
                {
                    Settings loaded;
                    try
                    {
                        loaded = Loader?.Invoke() ?? new Settings();
                    }
                    catch
                    {
                        loaded = new Settings();
                    }

                    if (loaded.RequestLimit > 10000)
                    {
                        loaded.RequestLimit = 10000;
                    }

                    _isEnabled = loaded.Enabled && loaded.RequestLimit != 0;
                    _requests = 0;
                    Volatile.Write(ref _settings, loaded);
                }

                return _settings;
            }
        }
    }

    internal static bool IsEnabled
    {
        get
        {
            _ = Current;
            return _isEnabled;
        }
    }

    internal static TraceMode OutputMode => Current.OutputMode;

    internal static bool WriteToDiagnosticsTrace => Current.WriteToDiagnosticsTrace;

    internal static bool PageOutput(HttpContext context) => Current.PageOutput && !(Current.LocalOnly && context?.Request.IsLocal == false);

    internal static bool LocalOnly => Current.LocalOnly;

    // 4.8's Profiler.IsConfigEnabled: <trace enabled>, whether or not requestLimit has been reached.
    internal static bool IsConfigEnabled => Current.Enabled;

    internal static int RequestsRemaining
    {
        get
        {
            lock (_lock)
            {
                return Current.RequestLimit - _requestData.Count;
            }
        }
    }

    internal static IList GetData()
    {
        lock (_lock)
        {
            return _requestData.ToArray();
        }
    }

    // 4.8's Profiler.Reset (trace.axd?clear=1): drops the collected requests and starts tracing again.
    internal static void ClearData()
    {
        lock (_lock)
        {
            _requestData.Clear();
            _requests = 0;
            _isEnabled = Current.Enabled && Current.RequestLimit != 0;
        }
    }

    // Called once per request after EndRequest. 4.8 counted each traced request and, unless mostRecent="true", stopped tracing
    // once requestLimit requests had been traced.
    internal static void EndRequest(TraceContext trace, HttpContext context = null)
    {
        var traced = trace?.IsEnabled ?? IsEnabled;
        if (!traced)
        {
            return;
        }

        trace?.EndRequest();

        if (!IsEnabled)
        {
            return;
        }

        object data = null;
        try
        {
            data = context != null ? RequestDataFactory?.Invoke(context, trace) : null;
        }
        catch
        {
            // Trace data is best effort; a failure here must not fail the request.
        }

        lock (_lock)
        {
            if (data != null)
            {
                _requestData.Enqueue(data);
                if (Current.MostRecent && _requestData.Count > Current.RequestLimit)
                {
                    _requestData.Dequeue();
                }
            }

            if (Current.MostRecent)
            {
                return;
            }

            if (++_requests >= Current.RequestLimit)
            {
                _isEnabled = false;
            }
        }
    }

    // Drops the loaded settings so the next request reads <trace> again (tests).
    internal static void Reset()
    {
        lock (_lock)
        {
            _settings = null;
            _requestData.Clear();
        }
    }
}
