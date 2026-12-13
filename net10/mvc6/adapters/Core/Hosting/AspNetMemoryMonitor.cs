// Ported from the 4.8 reference source (Hosting/MemoryMonitor.cs): the default memory monitor of
// HostingEnvironment.ApplicationMonitors, with its recycle-limit (private bytes) and low-physical-memory notifications. Total
// physical memory comes from GC.GetGCMemoryInfo (which honours container limits) instead of GlobalMemoryStatusEx; there is no
// IIS/process-model memory limit (ConfiguredProcessMemoryLimit is 0), so the private bytes limit is always the automatic one.
#nullable disable

namespace System.Web.Hosting {
    using System;
    using System.Threading;

    public enum RecycleLimitNotificationFrequency {
        High,
        Medium,
        Low
    };

    public sealed class RecycleLimitInfo {
        private long _currentPB;
        private long _recycleLimit;
        private RecycleLimitNotificationFrequency _recycleLimitNearFrequency;
        private bool _requestGC;

        public RecycleLimitInfo(long currentPrivateBytes, long recycleLimit, RecycleLimitNotificationFrequency recycleLimitNearFrequency) {
            _currentPB = currentPrivateBytes;
            _recycleLimit = recycleLimit;
            _recycleLimitNearFrequency = recycleLimitNearFrequency;
            _requestGC = false;
        }

        public long CurrentPrivateBytes { get { return _currentPB; } }

        public long RecycleLimit { get { return _recycleLimit; } }

        public RecycleLimitNotificationFrequency TrimFrequency { get { return _recycleLimitNearFrequency; } }

        public bool RequestGC {
            get { return _requestGC; }
            set { _requestGC |= value; }
        }
    }

    public sealed class LowPhysicalMemoryInfo {
        private int _currentPercent;
        private int _limit;
        private bool _requestGC;

        public LowPhysicalMemoryInfo(int currentPercentUsed, int percentLimit) {
            _currentPercent = currentPercentUsed;
            _limit = percentLimit;
            _requestGC = false;
        }

        public int CurrentPercentUsed { get { return _currentPercent; } }

        public int PercentLimit { get { return _limit; } }

        public bool RequestGC {
            get { return _requestGC; }
            set { _requestGC |= value; }
        }
    }

    public sealed class AspNetMemoryMonitor : IApplicationMonitor, IObservable<RecycleLimitInfo>, IObservable<LowPhysicalMemoryInfo> {
        internal const long TERABYTE = 1L << 40;
        internal const long GIGABYTE = 1L << 30;
        internal const long MEGABYTE = 1L << 20;
        internal const long KILOBYTE = 1L << 10;

        internal const long PRIVATE_BYTES_LIMIT_2GB = 800 * MEGABYTE;
        internal const long PRIVATE_BYTES_LIMIT_3GB = 1800 * MEGABYTE;
        internal const long PRIVATE_BYTES_LIMIT_64BIT = 1L * TERABYTE;

        internal static long s_totalPhysical;
        internal static long s_totalVirtual;
        internal static long s_processPrivateBytesLimit = -1;

        private static AspNetMemoryMonitor _firstMemoryMonitor = null;

        private RecycleLimitMonitor _recycleMonitor = null;
        private IObserver<RecycleLimitInfo> _defaultRecycleObserver = null;
        private IDisposable _defaultRecycleSubscription = null;

        private LowPhysicalMemoryMonitor _lowMemoryMonitor = null;
        private IObserver<LowPhysicalMemoryInfo> _defaultLowMemObserver = null;
        private IDisposable _defaultLowMemSubscription = null;

        // 4.8 read the IIS application pool / processModel memory limit here; no host on .NET 10 sets one.
        internal static long ConfiguredProcessMemoryLimit {
            get { return 0; }
        }

        internal static long ProcessPrivateBytesLimit {
            get {
                long memoryLimit = s_processPrivateBytesLimit;
                if (memoryLimit == -1) {
                    memoryLimit = ConfiguredProcessMemoryLimit;

                    // AutoPrivateBytesLimit
                    if (memoryLimit == 0) {
                        bool is64bit = (IntPtr.Size == 8);
                        if (s_totalPhysical != 0) {
                            long recommendedPrivateByteLimit;
                            if (is64bit) {
                                recommendedPrivateByteLimit = PRIVATE_BYTES_LIMIT_64BIT;
                            }
                            else {
                                // Figure out if it's 2GB or 3GB

                                if (s_totalVirtual > 2 * GIGABYTE) {
                                    recommendedPrivateByteLimit = PRIVATE_BYTES_LIMIT_3GB;
                                }
                                else {
                                    recommendedPrivateByteLimit = PRIVATE_BYTES_LIMIT_2GB;
                                }
                            }

                            // if we're hosted, use 60% of physical RAM; otherwise 100%
                            long usableMemory = HostingEnvironment.IsHosted ? s_totalPhysical * 3 / 5 : s_totalPhysical;
                            memoryLimit = Math.Min(usableMemory, recommendedPrivateByteLimit);
                        }
                        else {
                            // If GlobalMemoryStatusEx fails, we'll use these as our auto-gen private bytes limit
                            memoryLimit = is64bit ? PRIVATE_BYTES_LIMIT_64BIT : PRIVATE_BYTES_LIMIT_2GB;
                        }
                    }

                    Interlocked.Exchange(ref s_processPrivateBytesLimit, memoryLimit);
                }

                return memoryLimit;
            }
        }

        internal static long PhysicalMemoryPercentageLimit {
            get {
                if (_firstMemoryMonitor != null && _firstMemoryMonitor._lowMemoryMonitor != null) {
                    return _firstMemoryMonitor._lowMemoryMonitor.PressureHigh;
                }

                return 0;
            }
        }

        // The process's private bytes: Process.PrivateMemorySize64 where the OS reports it, else the working set.
        internal static long GetPrivateBytes() {
            try {
                using (var process = System.Diagnostics.Process.GetCurrentProcess()) {
                    long privateBytes = process.PrivateMemorySize64;
                    return privateBytes > 0 ? privateBytes : Environment.WorkingSet;
                }
            }
            catch (Exception) {
                return Environment.WorkingSet;
            }
        }

        public IObserver<LowPhysicalMemoryInfo> DefaultLowPhysicalMemoryObserver {
            get {
                return _defaultLowMemObserver;
            }
            set {
                if (_defaultLowMemSubscription != null) {
                    _defaultLowMemSubscription.Dispose();
                    _defaultLowMemSubscription = null;
                }

                _defaultLowMemObserver = null;

                if (value != null) {
                    _defaultLowMemObserver = value;
                    _defaultLowMemSubscription = Subscribe(value);
                }
            }
        }

        public IObserver<RecycleLimitInfo> DefaultRecycleLimitObserver {
            get {
                return _defaultRecycleObserver;
            }
            set {
                if (_defaultRecycleSubscription != null) {
                    _defaultRecycleSubscription.Dispose();
                    _defaultRecycleSubscription = null;
                }

                _defaultRecycleObserver = null;

                if (value != null) {
                    _defaultRecycleObserver = value;
                    _defaultRecycleSubscription = Subscribe(value);
                }
            }
        }

        static AspNetMemoryMonitor() {
            // 4.8: GlobalMemoryStatusEx ullTotalPhys / ullTotalVirtual.
            GCMemoryInfo info = GC.GetGCMemoryInfo();
            s_totalPhysical = info.TotalAvailableMemoryBytes;
            s_totalVirtual = IntPtr.Size == 8 ? 128 * TERABYTE : 2 * GIGABYTE;
        }

        internal AspNetMemoryMonitor() {
            _recycleMonitor = new RecycleLimitMonitor();
            DefaultRecycleLimitObserver = new RecycleLimitObserver();

            _lowMemoryMonitor = new LowPhysicalMemoryMonitor();
            DefaultLowPhysicalMemoryObserver = new LowPhysicalMemoryObserver();

            if (_firstMemoryMonitor == null) {
                _firstMemoryMonitor = this;
            }
        }

        public IDisposable Subscribe(IObserver<LowPhysicalMemoryInfo> observer) {
            if (_lowMemoryMonitor != null) {
                _lowMemoryMonitor.Subscribe(observer);
            }
            return new Unsubscriber(() => { _lowMemoryMonitor.Unsubscribe(observer); });
        }

        public IDisposable Subscribe(IObserver<RecycleLimitInfo> observer) {
            if (_recycleMonitor != null) {
                _recycleMonitor.Subscribe(observer);
            }
            return new Unsubscriber(() => { _recycleMonitor.Unsubscribe(observer); });
        }

        public void Start() {
            _recycleMonitor.Start();
            _lowMemoryMonitor.Start();
        }

        public void Stop() {
            _recycleMonitor.Stop();
            _lowMemoryMonitor.Stop();
        }

        public void Dispose() {
            DefaultLowPhysicalMemoryObserver = null;
            DefaultRecycleLimitObserver = null;
            _recycleMonitor.Dispose();
        }

        class Unsubscriber : IDisposable {
            Action _unsub;

            public Unsubscriber(Action unsubscribeAction) {
                _unsub = unsubscribeAction;
            }

            public void Dispose() {
                if (_unsub != null) {
                    _unsub.Invoke();
                }
            }
        }
    }
}
