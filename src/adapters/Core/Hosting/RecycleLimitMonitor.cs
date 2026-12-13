// Ported from the 4.8 reference source (Hosting/RecycleLimitMonitor.cs). 4.8 kept one RecycleLimitMonitorSingleton in the
// default AppDomain, shared by the applications of the worker process; .NET 10 has one application per process, so the
// singleton lives in this process (EnsureCreated creates it with AspNetMemoryMonitor.ProcessPrivateBytesLimit). Private bytes
// come from Process.PrivateMemorySize64 (the working set where the OS does not report it) instead of
// NtQuerySystemInformation/GetProcessMemoryInfo, and observer exceptions go to System.Diagnostics.Trace.
#nullable disable

namespace System.Web.Hosting {
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using Stopwatch = System.Diagnostics.Stopwatch;

    public class RecycleLimitObserver : IObserver<RecycleLimitInfo> {
        private int _lastTrimPercent = 10;

        public void OnCompleted() { }

        public void OnError(Exception error) { }

        public void OnNext(RecycleLimitInfo recycleLimitInfo) {
            // Pretty much copied from the old CacheManager.CollectInfrequently implementation
            // to keep things working exactly as before... though 'level' conveys the info we
            // need surrounding GC frequency
            if (recycleLimitInfo.TrimFrequency == RecycleLimitNotificationFrequency.High) {
                _lastTrimPercent = Math.Min(50, _lastTrimPercent + 10);
            }
            // if we're running into pressure infrequently, we may want to decrease the trim percentage
            else if (_lastTrimPercent > 10 && recycleLimitInfo.TrimFrequency == RecycleLimitNotificationFrequency.Low) {
                _lastTrimPercent = Math.Max(10, _lastTrimPercent - 10);
            }

            long trimmedOrExpired = HostingEnvironment.TrimCache(_lastTrimPercent);
            recycleLimitInfo.RequestGC = (trimmedOrExpired > 0);
            return;
        }
    }

    public class RecycleLimitMonitor : MarshalByRefObject {
        private static object _singletonLock = new object();
        private static RecycleLimitMonitorSingleton _defaultDomainSingleton = null;

        private List<IObserver<RecycleLimitInfo>> _observers;
        private bool _isStarted = false;

        internal RecycleLimitMonitor() {
            _observers = new List<IObserver<RecycleLimitInfo>>();
            GetSingleton();
        }

        internal void Start() {
            if (_defaultDomainSingleton != null) {
                if (!_isStarted) {
                    lock (this) {
                        if (!_isStarted) {
                            _defaultDomainSingleton.RegisterProxyAndStart(this, HostingEnvironment.ApplicationID ?? "/");
                            _isStarted = true;
                        }
                    }
                }
            }
        }

        internal void Stop() {
            if (_defaultDomainSingleton != null) {
                if (_isStarted) {
                    lock (this) {
                        if (_isStarted) {
                            _isStarted = false;
                            _defaultDomainSingleton.UnregisterProxyAndStop(this);
                        }
                    }
                }
            }
        }

        public void Dispose() {
            Stop();
        }

        internal void Subscribe(IObserver<RecycleLimitInfo> observer) {
            if (_observers != null && observer != null) {
                lock (_observers) {
                    if (_observers != null && observer != null) {
                        _observers.Add(observer);
                    }
                }
            }
        }

        internal void Unsubscribe(IObserver<RecycleLimitInfo> observer) {
            if (_observers != null && observer != null) {
                lock (_observers) {
                    if (_observers != null && observer != null) {
                        _observers.Remove(observer);
                    }
                }
            }
        }

        internal bool RaiseRecycleLimitEvent(long current, long limit, RecycleLimitNotificationFrequency frequency) {
            RecycleLimitInfo info = new RecycleLimitInfo(current, limit, frequency);
            IObserver<RecycleLimitInfo>[] observers;

            if (_isStarted) {
                lock (_observers) {
                    observers = _observers.ToArray();
                }

                foreach (IObserver<RecycleLimitInfo> obs in observers) {
                    try {
                        obs.OnNext(info);
                    }
                    catch (Exception e) {
                        // Unhandled Exceptions here will crash the process
                        System.Diagnostics.Trace.TraceError("An unhandled exception occurred in RaiseRecycleLimitEvent of RecycleLimitMonitor: " + e);
                    }
                }

                return info.RequestGC;
            }

            return false;
        }

        void GetSingleton() {
            if (_defaultDomainSingleton == null) {
                lock (_singletonLock) {
                    if (_defaultDomainSingleton == null) {
                        RecycleLimitMonitorSingleton.EnsureCreated();
                        _defaultDomainSingleton = RecycleLimitMonitorSingleton.Instance;
                    }
                }
            }
        }

        // Must override this, or our proxy between AppDomains will magically disappear after some time
        [Obsolete("This Remoting API is not supported and throws PlatformNotSupportedException.", DiagnosticId = "SYSLIB0010")]
        public override object InitializeLifetimeService() {
            return null;
        }

        public class RecycleLimitMonitorSingleton : MarshalByRefObject {
            const int SAMPLE_COUNT = 2;
            const int DELTA_SAMPLE_COUNT = 10;

            const int HIGH_FREQ_INTERVAL_S = 5;
            const int HIGH_FREQ_INTERVAL_MS = 5 * 1000;
            const int MEDIUM_FREQ_INTERVAL_S = 30;
            const int MEDIUM_FREQ_INTERVAL_MS = 30 * 1000;
            const int LOW_FREQ_INTERVAL_S = 120;
            const int LOW_FREQ_INTERVAL_MS = 120 * 1000;

            private static RecycleLimitMonitorSingleton _singleton;
            private static object _singletonLock = new object();

            private int _currentPollInterval = MEDIUM_FREQ_INTERVAL_MS;
            private int _inPBytesMonitorThread;
            private bool _disposed;
            private Timer _timer;
            private Object _timerLock = new object();
            private Dictionary<RecycleLimitMonitor, string> _proxyMonitors;

            private long _limit; // the "effective" worker process Private Bytes limit
            private long _highPressureMark;
            private long _mediumPressureMark;
            private long _lowPressureMark;
            private long[] _deltaSamples; // a history of the increase in private bytes per second
            private int _idxDeltaSamples;
            private long _maxDelta; // the maximum expected increase in private bytes per second
            private long _minMaxDelta;  // _maxDelta must always be at least this large
            private long[] _samples; // a history of the sample values (private bytes for the process)
            private DateTime[] _sampleTimes; // time at which samples were taken
            private int _idx;
            private int _howFrequent = 1; // starts at 1, varys between 1 and 5. Changes based on frequency of trims
            private long _inducedGCMinInterval = TimeSpan.TicksPerSecond * 5; // starts at 5 seconds, but changes to fit workload
            private DateTime _inducedGCFinishTime = DateTime.MinValue;
            private long _inducedGCDurationTicks;
            private int _inducedGCCount;
            private long _inducedGCPostPrivateBytes;
            private long _inducedGCPrivateBytesChange;

            internal static RecycleLimitMonitorSingleton Instance {
                get { return _singleton; }
            }

            // 4.8 created the singleton only in the default AppDomain; here there is only one.
            public static void EnsureCreated() {
                if (_singleton == null) {
                    lock (_singletonLock) {
                        if (_singleton == null) {
                            _singleton = new RecycleLimitMonitorSingleton(AspNetMemoryMonitor.ProcessPrivateBytesLimit);
                        }
                    }
                }
            }

            private RecycleLimitMonitorSingleton() { }

            internal RecycleLimitMonitorSingleton(long privateBytesLimit) {
                _proxyMonitors = new Dictionary<RecycleLimitMonitor, string>();

                // don't create timer if there's no memory limit
                if (privateBytesLimit <= 0) {
                    return;
                }

                _limit = privateBytesLimit;

                // the initial expected maximum increase in private bytes is 2MB per second per CPU
                _minMaxDelta = 2 * AspNetMemoryMonitor.MEGABYTE * Environment.ProcessorCount;
                AdjustMaxDeltaAndPressureMarks(_minMaxDelta);

                _samples = new long[SAMPLE_COUNT];
                _sampleTimes = new DateTime[SAMPLE_COUNT];
                _deltaSamples = new long[DELTA_SAMPLE_COUNT];

                // start timer with initial poll interval
                _timer = new Timer(new TimerCallback(this.PBytesMonitorThread), null, Timeout.Infinite, _currentPollInterval);
            }

            public void RegisterProxyAndStart(RecycleLimitMonitor proxy, string applicationID) {
                if (proxy != null && !String.IsNullOrWhiteSpace(applicationID)) {
                    lock (this) {
                        _proxyMonitors[proxy] = applicationID;
                        StartTimer();
                    }
                }
            }

            public void UnregisterProxyAndStop(RecycleLimitMonitor proxy) {
                if (proxy != null) {
                    lock (this) {
                        _proxyMonitors.Remove(proxy);
                        if (_proxyMonitors.Count == 0) {
                            StopTimer();
                        }
                    }
                }
            }

            public void Dispose() {
                _disposed = true;
                DisposeTimer();
                GC.SuppressFinalize(this);
            }

            private void StartTimer() {
                lock (_timerLock) {
                    if (_timer != null) {
                        _timer.Change(_currentPollInterval, _currentPollInterval);
                    }
                }
            }

            private void StopTimer() {
                lock (_timerLock) {
                    if (_timer != null) {
                        _timer.Change(Timeout.Infinite, Timeout.Infinite);
                    }
                }
            }

            private void DisposeTimer() {
                lock (_timerLock) {
                    if (_timer != null) {
                        _timer.Dispose();
                        _timer = null;
                    }
                }
            }

            private void PBytesMonitorThread(object state) {
                // callbacks are queued and can unleash all at once, so concurrent invocations must be prevented
                if (Interlocked.Exchange(ref _inPBytesMonitorThread, 1) != 0)
                    return;

                try {
                    if (_disposed) {
                        return;
                    }

                    // get another sample
                    long privateBytes = NextSample();

                    // adjust frequency of timer and pressure marks after the sample is captured
                    Adjust();

                    if (privateBytes > _highPressureMark) {
                        // induce a GC if necessary
                        CollectInfrequently(privateBytes);
                    }
                }
                finally {
                    Interlocked.Exchange(ref _inPBytesMonitorThread, 0);
                }
            }

            private long NextSample() {
                long privateBytes = AspNetMemoryMonitor.GetPrivateBytes();

                // increment the index (it's either 1 or 0)
                _idx = _idx ^ 1;
                // remember the sample time
                _sampleTimes[_idx] = DateTime.UtcNow;
                // remember the sample value
                _samples[_idx] = privateBytes;

                return privateBytes;
            }

            private void CollectInfrequently(long privateBytes) {
                long timeSinceInducedGC = DateTime.UtcNow.Subtract(_inducedGCFinishTime).Ticks;
                bool infrequent = (timeSinceInducedGC > _inducedGCMinInterval);
                RecycleLimitNotificationFrequency frequency = RecycleLimitNotificationFrequency.Medium;

                // if we haven't collected recently, or if the trim percent is low (less than 50%),
                // we need to collect again
                if (infrequent || _howFrequent < 5) {
                    // if we're inducing GC too frequently, increase the trim percentage, but don't go above 50%
                    if (!infrequent) {
                        _howFrequent = Math.Min(5, _howFrequent + 1);
                        frequency = RecycleLimitNotificationFrequency.High;
                    }
                    // if we're inducing GC infrequently, we may want to decrease the trim percentage
                    else if (_howFrequent > 1 && timeSinceInducedGC > 2 * _inducedGCMinInterval) {
                        _howFrequent = Math.Max(1, _howFrequent - 1);
                        frequency = RecycleLimitNotificationFrequency.Low;
                    }

                    bool requestGC = AlertProxyMonitors(privateBytes, _limit, frequency);

                    // REVIEW: it should be okay to collect without trimming, since GC does not know about
                    // the process memory limit; however, we decided to only collect after a successful trim.
                    if (!requestGC || HostingEnvironment.ShutdownInProgress) {
                        return;
                    }

                    // collect and record statistics
                    Stopwatch sw2 = Stopwatch.StartNew();
                    GC.Collect();
                    sw2.Stop();

                    _inducedGCCount++; // only used for debugging
                    _inducedGCFinishTime = DateTime.UtcNow;
                    _inducedGCDurationTicks = sw2.Elapsed.Ticks;
                    _inducedGCPostPrivateBytes = NextSample();
                    _inducedGCPrivateBytesChange = privateBytes - _inducedGCPostPrivateBytes;

                    // target 3.3% Time in GC, but don't induce a GC more than once every 5 seconds
                    _inducedGCMinInterval = Math.Max(_inducedGCDurationTicks * 1000 / 33, 5 * TimeSpan.TicksPerSecond);

                    // no more frequently than every 60 seconds if change is less than 1%
                    if (_inducedGCPrivateBytesChange * 100 <= privateBytes) {
                        _inducedGCMinInterval = Math.Max(_inducedGCMinInterval, 60 * TimeSpan.TicksPerSecond);
                    }
                }
            }

            private bool AlertProxyMonitors(long current, long limit, RecycleLimitNotificationFrequency frequency) {
                bool requestGC = false;
                KeyValuePair<RecycleLimitMonitor, string>[] proxies = null;

                lock (this) {
                    if (_proxyMonitors.Count == 0) {
                        StopTimer();
                        return requestGC;
                    }

                    proxies = _proxyMonitors.ToArray<KeyValuePair<RecycleLimitMonitor, string>>();
                }

                foreach (KeyValuePair<RecycleLimitMonitor, string> pair in proxies) {
                    try {
                        // 4.8 locked the application's AppDomain context here; there is one application.
                        requestGC |= pair.Key.RaiseRecycleLimitEvent(current, limit, frequency);
                    }
                    catch (Exception e) {
                        // Unhandled Exceptions here will crash the process
                        System.Diagnostics.Trace.TraceError("An unhandled exception occurred in RaiseRecycleLimitEvent of RecycleLimitMonitor: " + e);
                    }
                }

                return requestGC;
            }

            private void Adjust() {
                // current sample
                long s2 = _samples[_idx];
                // previous sample
                long s1 = _samples[_idx ^ 1];

                // adjust _maxDelta and pressure marks
                if (s2 > s1 && s1 > 0) {
                    // current time
                    DateTime d2 = _sampleTimes[_idx];
                    // previous time
                    DateTime d1 = _sampleTimes[_idx ^ 1];

                    long numBytes = s2 - s1;
                    long numSeconds = (long)Math.Round(d2.Subtract(d1).TotalSeconds);

                    if (numSeconds > 0) {
                        long delta = numBytes / numSeconds;

                        _deltaSamples[_idxDeltaSamples] = delta;
                        _idxDeltaSamples = (_idxDeltaSamples + 1) % DELTA_SAMPLE_COUNT;

                        // update rate of change in private bytes and pressure marks
                        AdjustMaxDeltaAndPressureMarks(delta);
                    }
                }

                lock (_timerLock) {
                    if (_timer == null) {
                        return;
                    }

                    // adjust timer frequency
                    if (s2 > _mediumPressureMark) {
                        if (_currentPollInterval > HIGH_FREQ_INTERVAL_MS) {
                            _currentPollInterval = HIGH_FREQ_INTERVAL_MS;
                            _timer.Change(_currentPollInterval, _currentPollInterval);
                        }
                    }
                    else if (s2 > _lowPressureMark) {
                        if (_currentPollInterval > MEDIUM_FREQ_INTERVAL_MS) {
                            _currentPollInterval = MEDIUM_FREQ_INTERVAL_MS;
                            _timer.Change(_currentPollInterval, _currentPollInterval);
                        }
                    }
                    else {
                        if (_currentPollInterval != LOW_FREQ_INTERVAL_MS) {
                            _currentPollInterval = LOW_FREQ_INTERVAL_MS;
                            _timer.Change(_currentPollInterval, _currentPollInterval);
                        }
                    }
                }
            }

            private void AdjustMaxDeltaAndPressureMarks(long delta) {
                // The value of _maxDelta is the largest rate of change we've seen,
                // but it is reduced if the rate is now consistently less than what
                // it once was.
                long newMaxDelta = _maxDelta;
                if (delta > newMaxDelta) {
                    // set maxDelta to the current rate of change
                    newMaxDelta = delta;
                }
                else {
                    // if _maxDelta is at least four times larger than every sample rate in the history,
                    // then reduce _maxDelta
                    bool reduce = true;
                    long maxDelta = _maxDelta / 4;
                    if (_deltaSamples != null) {
                        foreach (long rate in _deltaSamples) {
                            if (rate > maxDelta) {
                                reduce = false;
                                break;
                            }
                        }
                    }
                    if (reduce) {
                        newMaxDelta = maxDelta * 2;
                    }
                }

                // ensure that maxDelta is sufficiently large so that the _highPressureMark is sufficiently
                // far away from the memory limit
                newMaxDelta = Math.Max(newMaxDelta, _minMaxDelta);

                // Do we have a new maxDelta?  If so, adjust it and pressure marks.
                if (_maxDelta != newMaxDelta) {
                    // adjust _maxDelta
                    _maxDelta = newMaxDelta;

                    // instead of using _maxDelta, use twice _maxDelta since recycling is
                    // expensive and the real delta fluctuates
                    _highPressureMark = Math.Max(_limit * 9 / 10, _limit - (_maxDelta * 2 * HIGH_FREQ_INTERVAL_S));
                    _lowPressureMark = Math.Max(_limit * 6 / 10, _limit - (_maxDelta * 2 * LOW_FREQ_INTERVAL_S));
                    _mediumPressureMark = Math.Max((_highPressureMark + _lowPressureMark) / 2, _limit - (_maxDelta * 2 * MEDIUM_FREQ_INTERVAL_S));
                    _mediumPressureMark = Math.Min(_highPressureMark, _mediumPressureMark);
                }
            }

            // Must override this, or our proxy between AppDomains will magically disappear after some time
            [Obsolete("This Remoting API is not supported and throws PlatformNotSupportedException.", DiagnosticId = "SYSLIB0010")]
            public override object InitializeLifetimeService() {
                return null;
            }
        }
    }
}
