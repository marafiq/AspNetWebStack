// Ported from the .NET Framework 4.8 reference source (System.Web/Hosting: ProcessHost.cs, IQueueHost.cs, IProcessPingCallback.cs,
// AppDomainFactory.cs, ProcessHostFactoryHelper.cs, ISAPIRuntime.cs, IProcessHostSupportFunctions.cs, IProcessHostPreloadClient.cs).
// The COM interfaces through which IIS (webengine4.dll, w3wp) and WAS drove ASP.NET. Declared for API compatibility: nothing
// in .NET 10 calls them (the application runs on ASP.NET Core), and the COM attributes only matter to Windows COM interop.
// IProcessHostPreloadClient is still meaningful to code that implements it; IIS application preload does not call it here.
// Dropped: the code access security attributes.
#nullable disable

namespace System.Web.Hosting {
    using System;
    using System.Runtime.InteropServices;

    [ComImport, Guid("0ccd465e-3114-4ca3-ad50-cea561307e93"), InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IProcessHost {

        void StartApplication(
                [In, MarshalAs(UnmanagedType.LPWStr)]
                String appId,
                [In, MarshalAs(UnmanagedType.LPWStr)]
                String appPath,
                [MarshalAs(UnmanagedType.Interface)] out Object runtimeInterface);

        void ShutdownApplication([In, MarshalAs(UnmanagedType.LPWStr)] String appId);

        void Shutdown();

        void EnumerateAppDomains( [MarshalAs(UnmanagedType.Interface)] out IAppDomainInfoEnum appDomainInfoEnum);

    }

    public interface IAdphManager {

        void StartAppDomainProtocolListenerChannel(
            [In, MarshalAs(UnmanagedType.LPWStr)] String appId,
            [In, MarshalAs(UnmanagedType.LPWStr)] String protocolId,
            IListenerChannelCallback listenerChannelCallback);

        void StopAppDomainProtocolListenerChannel(
            [In, MarshalAs(UnmanagedType.LPWStr)] String appId,
            [In, MarshalAs(UnmanagedType.LPWStr)] String protocolId,
            int listenerChannelId,
            bool immediate);

        void StopAppDomainProtocol(
            [In, MarshalAs(UnmanagedType.LPWStr)] String appId,
            [In, MarshalAs(UnmanagedType.LPWStr)] String protocolId,
            bool immediate);
    }

    [ComImport, Guid("1cc9099d-0a8d-41cb-87d6-845e4f8c4e91"), InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPphManager {

        void StartProcessProtocolListenerChannel(
            [In, MarshalAs(UnmanagedType.LPWStr)] String protocolId,
            IListenerChannelCallback listenerChannelCallback);

        void StopProcessProtocolListenerChannel(
            [In, MarshalAs(UnmanagedType.LPWStr)] String protocolId,
            int listenerChannelId,
            bool immediate);

        void StopProcessProtocol(
            [In, MarshalAs(UnmanagedType.LPWStr)] String protocolId,
            bool immediate);
    }

    [ComImport, Guid("9d98b251-453e-44f6-9cec-8b5aed970129"), InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IProcessHostIdleAndHealthCheck {

        [return: MarshalAs(UnmanagedType.Bool)]
        bool IsIdle();

        void Ping(IProcessPingCallback callback);
    }

    [ComImport, Guid("5BC9C234-6CD7-49bf-A07A-6FDB7F22DFFF"), InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAppDomainInfo {
        [return: MarshalAs(UnmanagedType.BStr)]
        string GetId();

        [return: MarshalAs(UnmanagedType.BStr)]
        string GetVirtualPath();

        [return: MarshalAs(UnmanagedType.BStr)]
        string GetPhysicalPath();

        [return: MarshalAs(UnmanagedType.I4)]
        int GetSiteId();

        [return: MarshalAs(UnmanagedType.Bool)]
        bool IsIdle();
    }

    [ComImport, Guid("F79648FB-558B-4a09-88F1-1E3BCB30E34F"), InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAppDomainInfoEnum {
        [return: MarshalAs(UnmanagedType.Interface)]
        IAppDomainInfo GetData();

        [return: MarshalAs(UnmanagedType.I4)]
        int Count();

        [return: MarshalAs(UnmanagedType.Bool)]
        bool MoveNext();

        void Reset();
    }

    [ComImport, Guid("AE54F424-71BC-4da5-AA2F-8C0CD53496FC"), InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IApplicationPreloadManager {
        void SetApplicationPreloadUtil(
            [In, MarshalAs(UnmanagedType.Interface)] IApplicationPreloadUtil preloadUtil);

        void SetApplicationPreloadState(
            [In, MarshalAs(UnmanagedType.LPWStr)] string context,
            [In, MarshalAs(UnmanagedType.LPWStr)] string appId,
            [In, MarshalAs(UnmanagedType.Bool)]  bool enabled);
    }

    [ComImport, Guid("940D8ADD-9E40-4475-9A67-2CDCDF57995C"), InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IApplicationPreloadUtil {

        void GetApplicationPreloadInfo(
            [In, MarshalAs(UnmanagedType.LPWStr)] string context,
            [Out, MarshalAs(UnmanagedType.Bool)] out bool enabled,
            [Out, MarshalAs(UnmanagedType.BStr)] out string startupObjType,
            [Out, MarshalAs(UnmanagedType.SafeArray, SafeArraySubType = VarEnum.VT_BSTR)] out string[] parametersForStartupObj);

        void ReportApplicationPreloadFailure(
            [In, MarshalAs(UnmanagedType.LPWStr)] string context,
            [In, MarshalAs(UnmanagedType.U4)] int errorCode,
            [In, MarshalAs(UnmanagedType.LPWStr)] string errorMessage);
    }

    [ComImport, Guid("dc3b0a85-9da7-47e4-ba1b-e27da9db8a1e"), InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IListenerChannelCallback {

        void ReportStarted();

        void ReportStopped(int hr);

        void ReportMessageReceived();

        int  GetId();
		
        int  GetBlobLength();

        void GetBlob([In, Out, MarshalAs(UnmanagedType.LPArray)] byte[] buffer, ref int bufferSize);
    }

    [ComImport, Guid("f11dc4c9-ddd1-4566-ad53-cf6f3a28fefe"), InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IProcessPingCallback {

        void Respond();
    }

    [ComImport, Guid("e6e21054-a7dc-4378-877d-b7f4a2d7e8ba"), System.Runtime.InteropServices.InterfaceTypeAttribute(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAppDomainFactory {

        [return: MarshalAs(UnmanagedType.Interface)]
        Object Create(
                     [In, MarshalAs(UnmanagedType.BStr)]
                     String module, 
                     [In, MarshalAs(UnmanagedType.BStr)]
                     String typeName, 
                     [In, MarshalAs(UnmanagedType.BStr)]
                     String appId, 
                     [In, MarshalAs(UnmanagedType.BStr)]
                     String appPath,
                     [In, MarshalAs(UnmanagedType.BStr)]
                     String strUrlOfAppOrigin,
                     [In, MarshalAs(UnmanagedType.I4)]
                     int iZone);
    }

    [ComImport, Guid("02998279-7175-4d59-aa5a-fb8e44d4ca9d"), System.Runtime.InteropServices.InterfaceTypeAttribute(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAppManagerAppDomainFactory {
        [return: MarshalAs(UnmanagedType.Interface)]
        Object Create([In, MarshalAs(UnmanagedType.BStr)] String appId, 
                      [In, MarshalAs(UnmanagedType.BStr)] String appPath);

        void Stop();
    }

    [ComImport, Guid("02fd465d-5c5d-4b7e-95b6-82faa031b74a"), InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IProcessHostFactoryHelper {

        [return: MarshalAs(UnmanagedType.Interface)]

        Object GetProcessHost(IProcessHostSupportFunctions functions);
    }

    [ComImport, Guid("08a2c56f-7c16-41c1-a8be-432917a1a2d1"), InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IISAPIRuntime {

        void StartProcessing();

        void StopProcessing();

        [return: MarshalAs(UnmanagedType.I4)]
        int ProcessRequest(
                          [In]
                          IntPtr ecb, 
                          [In, MarshalAs(UnmanagedType.I4)]
                          int useProcessModel);

        void DoGCCollect();
    }

    [ComImport, Guid("35f9c4c1-3800-4d17-99bc-018a62243687"), InterfaceTypeAttribute(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IProcessHostSupportFunctions {

        void GetApplicationProperties(
            [In, MarshalAs(UnmanagedType.LPWStr)] String appId,
            out String virtualPath,
            out String physicalPath,
            out String siteName,
            out String siteId);

        void MapPath(
            [In, MarshalAs(UnmanagedType.LPWStr)] String appId,
            [In, MarshalAs(UnmanagedType.LPWStr)] String virtualPath,
            out String physicalPath);

        [return: MarshalAs(UnmanagedType.SysInt)]
        IntPtr GetConfigToken(
            [In, MarshalAs(UnmanagedType.LPWStr)] String appId);

        [return: MarshalAs(UnmanagedType.BStr)]
        String GetAppHostConfigFilename();

        [return: MarshalAs(UnmanagedType.BStr)]
        String GetRootWebConfigFilename();

        [return: MarshalAs(UnmanagedType.SysInt)]
        IntPtr GetNativeConfigurationSystem();
    }

    public interface IProcessHostPreloadClient {
        void Preload(string[] parameters);
    }
}
