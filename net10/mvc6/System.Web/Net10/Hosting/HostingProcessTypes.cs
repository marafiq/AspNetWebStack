// Ported from the .NET Framework 4.8 reference source (System.Web/Hosting: ApplicationHost.cs, ApplicationManager.cs,
// ApplicationInfo.cs, AppDomainFactory.cs, ProcessHost.cs, ProcessHostFactoryHelper.cs, ISAPIRuntime.cs,
// AppDomainProtocolHandler.cs, ProcessProtocolHandler.cs).
// These types hosted ASP.NET applications in their own AppDomains under IIS, WAS or a custom host. .NET 10 has one AppDomain
// and the application runs inside ASP.NET Core, so:
//  - ApplicationHost.CreateApplicationHost, ISAPIRuntime.ProcessRequest, ProcessHost, ProcessHostFactoryHelper.GetProcessHost,
//    AppDomainFactory.Create and AppManagerAppDomainFactory.Create throw PlatformNotSupportedException.
//  - ApplicationManager answers for the one running application: GetRunningApplications lists it, GetAppDomain returns the
//    current AppDomain for its id, ShutdownApplication/ShutdownAll start its shutdown (HostingEnvironment.InitiateShutdown),
//    GetObject finds a registered object of the type; creating objects in other application domains throws
//    PlatformNotSupportedException.
//  - AppDomainProtocolHandler and ProcessProtocolHandler stay base classes (WAS non-HTTP activation does not call them).
// Dropped: the code access security attributes and the remoting lease (InitializeLifetimeService returns null, as in 4.8).
#nullable disable

namespace System.Web.Hosting {
    using System;
    using System.Collections.Generic;
    using System.Security.Policy;

    public sealed class ApplicationHost {
        private ApplicationHost() {
        }

        // 4.8 created a new AppDomain for the application and an instance of hostType in it.
        public static Object CreateApplicationHost(Type hostType, String virtualDir, String physicalDir) {
            throw new PlatformNotSupportedException("ApplicationHost.CreateApplicationHost needs application domains, which .NET 10 does not support.");
        }
    }

    public enum HostSecurityPolicyResults {
        DefaultPolicy = 0,
        FullTrust = 1,
        AppDomainTrust = 2,
        Nothing = 3
    };

    public class HostSecurityPolicyResolver {
        public HostSecurityPolicyResolver() {
        }

        public virtual HostSecurityPolicyResults ResolvePolicy(Evidence evidence) {
            return HostSecurityPolicyResults.DefaultPolicy;
        }
    }

    [Serializable]
    public sealed class ApplicationInfo {
        private string _id;
        private string _virtualPath;
        private string _physicalPath;

        internal ApplicationInfo(string id, string virtualPath, string physicalPath) {
            _id = id;
            _virtualPath = virtualPath;
            _physicalPath = physicalPath;
        }

        public String ID {
            get { return _id; }
        }

        public String VirtualPath {
            get { return _virtualPath; }
        }

        public String PhysicalPath {
            get { return _physicalPath; }
        }
    }

    public sealed class ApplicationManager : MarshalByRefObject {
        private static readonly ApplicationManager s_theAppManager = new ApplicationManager();
        private int _openCount;

        private ApplicationManager() {
        }

        public static ApplicationManager GetApplicationManager() {
            return s_theAppManager;
        }

        [Obsolete("This Remoting API is not supported and throws PlatformNotSupportedException.", DiagnosticId = "SYSLIB0010")]
        public override Object InitializeLifetimeService() {
            return null; // never expire lease
        }

        public void Open() {
            System.Threading.Interlocked.Increment(ref _openCount);
        }

        // 4.8 shut down every application when the last Open was closed; here the one application is ASP.NET Core's to stop.
        public void Close() {
            System.Threading.Interlocked.Decrement(ref _openCount);
        }

        private static bool IsCurrentApplication(string appId) {
            string current = HostingEnvironment.ApplicationID;
            return current != null && string.Equals(appId, current, StringComparison.OrdinalIgnoreCase);
        }

        public void ShutdownApplication(String appId) {
            if (appId == null) {
                throw new ArgumentNullException("appId");
            }
            if (IsCurrentApplication(appId)) {
                HostingEnvironment.InitiateShutdown();
            }
        }

        public void ShutdownAll() {
            if (HostingEnvironment.ApplicationID != null) {
                HostingEnvironment.InitiateShutdown();
            }
        }

        public bool IsIdle() {
            // 4.8 asked each application's HostingEnvironment whether it had requests in flight; not tracked here.
            return false;
        }

        public IRegisteredObject CreateObject(IApplicationHost appHost, Type type) {
            if (appHost == null) {
                throw new ArgumentNullException("appHost");
            }
            if (type == null) {
                throw new ArgumentNullException("type");
            }
            throw new PlatformNotSupportedException("ApplicationManager.CreateObject needs application domains, which .NET 10 does not support.");
        }

        public IRegisteredObject CreateObject(String appId, Type type, String virtualPath, String physicalPath, bool failIfExists) {
            return CreateObject(appId, type, virtualPath, physicalPath, failIfExists, throwOnError: false);
        }

        public IRegisteredObject CreateObject(String appId, Type type, String virtualPath, String physicalPath,
                                              bool failIfExists, bool throwOnError) {
            if (appId == null) {
                throw new ArgumentNullException("appId");
            }
            if (type == null) {
                throw new ArgumentNullException("type");
            }
            throw new PlatformNotSupportedException("ApplicationManager.CreateObject needs application domains, which .NET 10 does not support.");
        }

        public void StopObject(String appId, Type type) {
            if (appId == null) {
                throw new ArgumentNullException("appId");
            }
            if (type == null) {
                throw new ArgumentNullException("type");
            }
            IRegisteredObject obj = GetObject(appId, type);
            if (obj != null) {
                obj.Stop(false);
            }
        }

        public IRegisteredObject GetObject(String appId, Type type) {
            if (appId == null) {
                throw new ArgumentNullException("appId");
            }
            if (type == null) {
                throw new ArgumentNullException("type");
            }
            if (!IsCurrentApplication(appId)) {
                return null;
            }
            return HostingEnvironment.GetRegisteredObject(type);
        }

        public AppDomain GetAppDomain(string appId) {
            if (appId == null) {
                throw new ArgumentNullException("appId");
            }
            return IsCurrentApplication(appId) ? AppDomain.CurrentDomain : null;
        }

        public AppDomain GetAppDomain(IApplicationHost appHost) {
            if (appHost == null) {
                throw new ArgumentNullException("appHost");
            }
            return HostingEnvironment.ApplicationID != null ? AppDomain.CurrentDomain : null;
        }

        public ApplicationInfo[] GetRunningApplications() {
            string id = HostingEnvironment.ApplicationID;
            if (id == null) {
                return new ApplicationInfo[0];
            }
            return new[] { new ApplicationInfo(id, HostingEnvironment.ApplicationVirtualPath, HostingEnvironment.ApplicationPhysicalPath) };
        }
    }

    public sealed class AppDomainFactory : IAppDomainFactory {
        public AppDomainFactory() {
        }

        public Object Create(String module, String typeName, String appId, String appPath,
                             String strUrlOfAppOrigin, int iZone) {
            throw new PlatformNotSupportedException("AppDomainFactory.Create needs application domains, which .NET 10 does not support.");
        }
    }

    public sealed class AppManagerAppDomainFactory : IAppManagerAppDomainFactory {
        public AppManagerAppDomainFactory() {
        }

        public Object Create(String appId, String appPath) {
            throw new PlatformNotSupportedException("AppManagerAppDomainFactory.Create needs application domains, which .NET 10 does not support.");
        }

        public void Stop() {
            ApplicationManager.GetApplicationManager().ShutdownAll();
        }
    }

    public class AppDomainInfoEnum : IAppDomainInfoEnum {
        private AppDomainInfo[] _appDomainInfos;
        private int _curPos;

        internal AppDomainInfoEnum(AppDomainInfo[] appDomainInfos) {
            _appDomainInfos = appDomainInfos;
            _curPos = -1;
        }

        public int Count() {
            return _appDomainInfos.Length;
        }

        public IAppDomainInfo GetData() {
            return _appDomainInfos[_curPos];
        }

        public bool MoveNext() {
            _curPos++;

            if (_curPos >= _appDomainInfos.Length) {
                return false;
            }

            return true;
        }

        public void Reset() {
            _curPos = -1;
        }
    }

    public class AppDomainInfo : IAppDomainInfo {
        private string _id;
        private string _virtualPath;
        private string _physicalPath;
        private int _siteId;
        private bool _isIdle;

        internal AppDomainInfo(string id, string vpath, string physPath, int siteId, bool isIdle) {
            _id = id;
            _virtualPath = vpath;
            _physicalPath = physPath;
            _siteId = siteId;
            _isIdle = isIdle;
        }

        public string GetId() {
            return _id;
        }

        public string GetVirtualPath() {
            return _virtualPath;
        }

        public string GetPhysicalPath() {
            return _physicalPath;
        }

        public int GetSiteId() {
            return _siteId;
        }

        public bool IsIdle() {
            return _isIdle;
        }
    }

    public abstract class AppDomainProtocolHandler : MarshalByRefObject, IRegisteredObject {
        protected AppDomainProtocolHandler() {
            HostingEnvironment.RegisterObject(this);
        }

        [Obsolete("This Remoting API is not supported and throws PlatformNotSupportedException.", DiagnosticId = "SYSLIB0010")]
        public override Object InitializeLifetimeService() {
            return null; // never expire lease
        }

        public abstract void StartListenerChannel(IListenerChannelCallback listenerChannelCallback);

        public abstract void StopListenerChannel(int listenerChannelId, bool immediate);

        public abstract void StopProtocol(bool immediate);

        public virtual void Stop(bool immediate) {
            StopProtocol(true);
            HostingEnvironment.UnregisterObject(this);
        }
    }

    public abstract class ProcessProtocolHandler : MarshalByRefObject {
        protected ProcessProtocolHandler() {
        }

        [Obsolete("This Remoting API is not supported and throws PlatformNotSupportedException.", DiagnosticId = "SYSLIB0010")]
        public override Object InitializeLifetimeService() {
            return null; // never expire lease
        }

        public abstract void StartListenerChannel(IListenerChannelCallback listenerChannelCallback, IAdphManager AdphManager);

        public abstract void StopListenerChannel(int listenerChannelId, bool immediate);

        public abstract void StopProtocol(bool immediate);
    }

    public sealed class ProcessHostFactoryHelper : MarshalByRefObject, IProcessHostFactoryHelper {
        public ProcessHostFactoryHelper() {
        }

        [Obsolete("This Remoting API is not supported and throws PlatformNotSupportedException.", DiagnosticId = "SYSLIB0010")]
        public override Object InitializeLifetimeService() {
            return null; // never expire lease
        }

        public Object GetProcessHost(IProcessHostSupportFunctions functions) {
            throw new PlatformNotSupportedException("ProcessHost is the IIS integrated pipeline host, which .NET 10 does not have.");
        }
    }

    // The process-wide host IIS created through ProcessHostFactoryHelper. It cannot be obtained here (no public constructor,
    // and GetProcessHost throws), so its members are reachable only by reflection; they throw PlatformNotSupportedException.
    public sealed class ProcessHost : MarshalByRefObject, IProcessHost, IAdphManager, IPphManager,
                                      IProcessHostIdleAndHealthCheck, IApplicationPreloadManager {
        private ProcessHost() {
        }

        private static Exception NotSupported() {
            return new PlatformNotSupportedException("ProcessHost is the IIS integrated pipeline host, which .NET 10 does not have.");
        }

        [Obsolete("This Remoting API is not supported and throws PlatformNotSupportedException.", DiagnosticId = "SYSLIB0010")]
        public override Object InitializeLifetimeService() {
            return null; // never expire lease
        }

        public void StartApplication(String appId, String appPath, out Object runtimeInterface) {
            throw NotSupported();
        }

        public void ShutdownApplication(String appId) {
            throw NotSupported();
        }

        public void Shutdown() {
            throw NotSupported();
        }

        public void EnumerateAppDomains(out IAppDomainInfoEnum appDomainInfoEnum) {
            throw NotSupported();
        }

        public bool IsIdle() {
            throw NotSupported();
        }

        public void Ping(IProcessPingCallback callback) {
            throw NotSupported();
        }

        public void StartAppDomainProtocolListenerChannel(String appId, String protocolId, IListenerChannelCallback listenerChannelCallback) {
            throw NotSupported();
        }

        public void StopAppDomainProtocolListenerChannel(String appId, String protocolId, int listenerChannelId, bool immediate) {
            throw NotSupported();
        }

        public void StopAppDomainProtocol(String appId, String protocolId, bool immediate) {
            throw NotSupported();
        }

        public void StartProcessProtocolListenerChannel(String protocolId, IListenerChannelCallback listenerChannelCallback) {
            throw NotSupported();
        }

        public void StopProcessProtocolListenerChannel(String protocolId, int listenerChannelId, bool immediate) {
            throw NotSupported();
        }

        public void StopProcessProtocol(String protocolId, bool immediate) {
            throw NotSupported();
        }

        public void SetApplicationPreloadUtil(IApplicationPreloadUtil applicationPreloadUtil) {
            throw NotSupported();
        }

        public void SetApplicationPreloadState(string context, string appId, bool enabled) {
            throw NotSupported();
        }
    }

    // The ISAPI (classic pipeline) entry point. Requests come from ASP.NET Core, so ProcessRequest throws; Start/StopProcessing
    // have nothing to start or stop.
    public sealed class ISAPIRuntime : MarshalByRefObject, IISAPIRuntime, IRegisteredObject {
        public ISAPIRuntime() {
        }

        [Obsolete("This Remoting API is not supported and throws PlatformNotSupportedException.", DiagnosticId = "SYSLIB0010")]
        public override Object InitializeLifetimeService() {
            return null; // never expire lease
        }

        public void StartProcessing() {
        }

        public void StopProcessing() {
        }

        public int ProcessRequest(IntPtr ecb, int iWRType) {
            throw new PlatformNotSupportedException("ISAPIRuntime.ProcessRequest is the IIS ISAPI entry point, which .NET 10 does not have.");
        }

        public void DoGCCollect() {
            for (int c = 10; c > 0; c--) {
                GC.Collect();
            }
        }

        void IRegisteredObject.Stop(bool immediate) {
        }
    }
}
