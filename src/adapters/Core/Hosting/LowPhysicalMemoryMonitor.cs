// Ported from the 4.8 reference source (Hosting/LowMemoryMonitor.cs). The machine's memory load comes from
// GC.GetGCMemoryInfo (memory load and total available memory as of the last garbage collection, honouring container limits)
// instead of GlobalMemoryStatusEx. <cache percentagePhysicalMemoryUsedLimit privateBytesPollTime> is read through
// CacheSettingsResolver, which System.Web sets. Observer exceptions are written to System.Diagnostics.Trace (4.8 reported them
// to the event log), and the cache performance counters are not updated.
#nullable disable

namespace System.Web.Hosting {
    using System;
    using System.Collections.Generic;
    using System.Threading;

    public class LowPhysicalMemoryObserver : IObserver<LowPhysicalMemoryInfo> {
        private const int MIN_TOTAL_MEMORY_TRIM_PERCENT = 10;
        private const long TARGET_TOTAL_MEMORY_TRIM_INTERVAL_TICKS = 5 * TimeSpan.TicksPerMinute;

        private int _lastTrimPercent = 10;
        private int _lastTrimGen2Count = -1;
        private DateTime _lastTrimTime = DateTime.MinValue;

        public void OnCompleted() { }

        public void OnError(Exception error) { }

        public void OnNext(LowPhysicalMemoryInfo lowMemoryInfo) {
            int percent = 0;
            int gen2Count = GC.CollectionCount(2);
            DateTime utcNow = DateTime.UtcNow;

            // has there been a Gen 2 Collection since the last trim?
            if (gen2Count != _lastTrimGen2Count) {
                // choose percent such that we don't repeat this for ~5 (TARGET_TOTAL_MEMORY_TRIM_INTERVAL) minutes,
                // but keep the percentage between 10 and 50.
                long ticksSinceTrim = utcNow.Subtract(_lastTrimTime).Ticks;
                if (ticksSinceTrim > 0) {
                    percent = Math.Min(50, (int)((_lastTrimPercent * TARGET_TOTAL_MEMORY_TRIM_INTERVAL_TICKS) / ticksSinceTrim));
                    percent = Math.Max(MIN_TOTAL_MEMORY_TRIM_PERCENT, percent);
                }

                HostingEnvironment.TrimCache(percent);

                _lastTrimGen2Count = gen2Count;
                _lastTrimTime = utcNow;
                _lastTrimPercent = percent;
            }
        }
    }

    class LowPhysicalMemoryMonitor {
        const int HISTORY_COUNT = 6;
        const int MEMORYSTATUS_INTERVAL_5_SECONDS = 5 * 1000;
        const int MEMORYSTATUS_INTERVAL_30_SECONDS = 30 * 1000;

        // <cache privateBytesPollTime percentagePhysicalMemoryUsedLimit>, from System.Web's CacheSection.
        internal static Func<(TimeSpan PrivateBytesPollTime, int PercentagePhysicalMemoryUsedLimit)> CacheSettingsResolver;

        static int s_configuredPollInterval = Int32.MaxValue;

        int _pressureHigh;      // high pressure level
        int _pressureLow;       // low pressure level - slow growth here

        int[] _pressureHist;
        int _i0;

        private object _timerLock = new object();
        private Timer _timer;
        private int _currentPollInterval = Timeout.Infinite;
        private int _inMonitorThread = 0;

        private List<IObserver<LowPhysicalMemoryInfo>> _observers;

        internal int PressureLast {
            get { return _pressureHist[_i0]; }
        }

        internal int PressureHigh {
            get { return _pressureHigh; }
        }

        internal int PressureLow {
            get { return _pressureLow; }
        }

        internal LowPhysicalMemoryMonitor() {
            // The memory load at which Windows signals low memory, by physical memory (see 4.8's LowMemoryMonitor).
            long memory = AspNetMemoryMonitor.s_totalPhysical;
            if (memory >= 0x100000000) {
                _pressureHigh = 99;
            }
            else if (memory >= 0x80000000) {
                _pressureHigh = 98;
            }
            else if (memory >= 0x40000000) {
                _pressureHigh = 97;
            }
            else if (memory >= 0x30000000) {
                _pressureHigh = 96;
            }
            else {
                _pressureHigh = 95;
            }

            _pressureLow = _pressureHigh - 9;

            InitHistory();

            _observers = new List<IObserver<LowPhysicalMemoryInfo>>();

            ReadConfig();

            // Create timer - poll interval is 'Infinite' until somebody calls Start/AdjustTimer()
            _timer = new Timer(new TimerCallback(this.MonitorThread), null, _currentPollInterval, _currentPollInterval);
        }

        void InitHistory() {
            int pressure = GetCurrentPressure();

            _pressureHist = new int[HISTORY_COUNT];
            for (int i = 0; i < HISTORY_COUNT; i++) {
                _pressureHist[i] = pressure;
            }
        }

        void ReadConfig() {
            Func<(TimeSpan, int)> resolver = CacheSettingsResolver;
            if (resolver == null) {
                return;
            }

            (TimeSpan pollTime, int limit) settings;
            try {
                settings = resolver();
            }
            catch (Exception) {
                // 4.8 fell back to the last-known-good configuration; here the defaults stay.
                return;
            }

            // convert <cache privateBytesPollTime/> to milliseconds
            s_configuredPollInterval = (int)Math.Min(settings.pollTime.TotalMilliseconds, (double)Int32.MaxValue);

            // Read the percentagePhysicalMemoryUsedLimit set in config
            int limit = settings.limit;
            if (limit == 0) {
                // use defaults
                return;
            }

            _pressureHigh = Math.Max(3, limit);
            _pressureLow = Math.Max(1, _pressureHigh - 9);
        }

        void Update() {
            int pressure = GetCurrentPressure();

            _i0 = (_i0 + 1) % HISTORY_COUNT;
            _pressureHist[_i0] = pressure;
        }

        // 4.8: MEMORYSTATUSEX.dwMemoryLoad.
        int GetCurrentPressure() {
            GCMemoryInfo info = GC.GetGCMemoryInfo();
            if (info.TotalAvailableMemoryBytes <= 0) {
                return 0;
            }
            return (int)Math.Min(100, info.MemoryLoadBytes * 100 / info.TotalAvailableMemoryBytes);
        }

        internal void AdjustTimer(bool disable = false) {
            lock (_timerLock) {
                if (_timer == null)
                    return;

                if (disable) {
                    _currentPollInterval = Timeout.Infinite;
                    _timer.Change(Timeout.Infinite, Timeout.Infinite);
                    return;
                }

                // If there is no pressure, interval should be the value from config
                int newPollInterval = s_configuredPollInterval;

                // When above the high pressure mark, interval should be 5 seconds or less
                if (PressureLast >= PressureHigh) {
                    newPollInterval = Math.Min(newPollInterval, MEMORYSTATUS_INTERVAL_5_SECONDS);
                }

                // When above half the low pressure mark, interval should be 30 seconds or less
                else if (PressureLast > PressureLow / 2) {
                    newPollInterval = Math.Min(newPollInterval, MEMORYSTATUS_INTERVAL_30_SECONDS);
                }

                if (newPollInterval != _currentPollInterval)
                {
                    _currentPollInterval = newPollInterval;
                    _timer.Change(_currentPollInterval, _currentPollInterval);
                }
            }
        }

        internal void MonitorThread(object state) {
            bool requestGC;

            if (Interlocked.Exchange(ref _inMonitorThread, 1) != 0)
                return;

            try {
                // Dev10 633335: if the timer has been disposed, return without doing anything
                if (_timer == null)
                    return;

                Update();
                AdjustTimer();

                if (PressureLast >= PressureHigh) {
                    requestGC = RaiseLowMemoryEvent(PressureLast, PressureHigh);

                    if (!requestGC || HostingEnvironment.ShutdownInProgress)
                        return;

                    GC.Collect();
                }
            }
            finally {
                Interlocked.Exchange(ref _inMonitorThread, 0);
            }
        }

        bool RaiseLowMemoryEvent(int current, int limit) {
            LowPhysicalMemoryInfo info = new LowPhysicalMemoryInfo(current, limit);
            IObserver<LowPhysicalMemoryInfo>[] observers;

            lock (_observers) {
                observers = _observers.ToArray();
            }

            foreach (IObserver<LowPhysicalMemoryInfo> obs in observers) {
                try {
                    obs.OnNext(info);
                }
                catch (Exception e) {
                    // Unhandled Exceptions here will crash the process
                    System.Diagnostics.Trace.TraceError("An unhandled exception occurred in RaiseLowMemoryEvent of LowMemoryMonitor: " + e);
                }
            }

            return info.RequestGC;
        }

        internal void Subscribe(IObserver<LowPhysicalMemoryInfo> observer) {
            if (_observers != null && observer != null) {
                lock (_observers) {
                    if (_observers != null && observer != null) {
                        _observers.Add(observer);
                    }
                }
            }
        }

        internal void Unsubscribe(IObserver<LowPhysicalMemoryInfo> observer) {
            if (_observers != null && observer != null) {
                lock (_observers) {
                    if (_observers != null && observer != null) {
                        _observers.Remove(observer);
                    }
                }
            }
        }

        public void Start() {
            AdjustTimer();
        }

        public void Stop() {
            AdjustTimer(disable:true);
        }
    }
}
