// 4.8's process model information. In 4.8 it came from the out-of-process ISAPI worker (aspnet_wp.exe) and threw HttpException
// under IIS; here GetCurrentProcessInfo describes the current process (start time, age, id, peak working set in KB; the request
// count, kept by the ISAPI process model in 4.8, is 0) and GetHistory returns no records, since there is no process model keeping one.
#nullable disable
using System.Diagnostics;

namespace System.Web {
  public enum ProcessStatus {
    Alive = 1,
    ShuttingDown = 2,
    ShutDown = 3,
    Terminated = 4,
  }

  public enum ProcessShutdownReason {
    None = 0,
    Unexpected = 1,
    RequestsLimit = 2,
    RequestQueueLimit = 3,
    Timeout = 4,
    IdleTimeout = 5,
    MemoryLimitExceeded = 6,
    PingFailed = 7,
    DeadlockSuspected = 8,
  }

  public enum RequestNotificationStatus {
    Continue = 0,
    Pending,
    FinishRequest,
  }

  public class ProcessInfo {
    DateTime _startTime;
    TimeSpan _age;
    int _processID;
    int _requestCount;
    ProcessStatus _status;
    ProcessShutdownReason _shutdownReason;
    int _peakMemoryUsed;

    public DateTime StartTime => _startTime;
    public TimeSpan Age => _age;
    public int ProcessID => _processID;
    public int RequestCount => _requestCount;
    public ProcessStatus Status => _status;
    public ProcessShutdownReason ShutdownReason => _shutdownReason;
    public int PeakMemoryUsed => _peakMemoryUsed;

    public ProcessInfo() { }

    public ProcessInfo(DateTime startTime, TimeSpan age, int processID, int requestCount, ProcessStatus status,
                       ProcessShutdownReason shutdownReason, int peakMemoryUsed) =>
      SetAll(startTime, age, processID, requestCount, status, shutdownReason, peakMemoryUsed);

    public void SetAll(DateTime startTime, TimeSpan age, int processID, int requestCount, ProcessStatus status,
                       ProcessShutdownReason shutdownReason, int peakMemoryUsed) {
      _startTime = startTime;
      _age = age;
      _processID = processID;
      _requestCount = requestCount;
      _status = status;
      _shutdownReason = shutdownReason;
      _peakMemoryUsed = peakMemoryUsed;
    }
  }

  public class ProcessModelInfo {
    public static ProcessInfo GetCurrentProcessInfo() {
      using var process = Process.GetCurrentProcess();
      var startTime = process.StartTime;
      var peakKb = (int)Math.Min(int.MaxValue, process.PeakWorkingSet64 / 1024);
      return new ProcessInfo(startTime, DateTime.Now - startTime, process.Id, 0,
                             ProcessStatus.Alive, ProcessShutdownReason.None, peakKb);
    }

    public static ProcessInfo[] GetHistory(int numRecords) => Array.Empty<ProcessInfo>();
  }
}
