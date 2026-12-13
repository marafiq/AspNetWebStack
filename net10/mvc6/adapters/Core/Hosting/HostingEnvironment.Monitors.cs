// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Web.Hosting;

// 4.8 HostingEnvironment members for application monitors, the application host and shutdown hooks.
public sealed partial class HostingEnvironment
{
    private static ApplicationMonitors? _applicationMonitors;
    private static readonly object _monitorsLock = new();
    private static readonly IApplicationHost _applicationHost = new AspNetCoreApplicationHost();

    // 4.8 created the monitors when the application domain started; here on first use, or when System.Web starts the application.
    public static ApplicationMonitors ApplicationMonitors
    {
        get
        {
            if (_applicationMonitors == null)
            {
                lock (_monitorsLock)
                {
                    _applicationMonitors ??= new ApplicationMonitors();
                }
            }
            return _applicationMonitors;
        }
    }

    // Describes the ASP.NET Core host (4.8: the IIS or ISAPI application host, or the host passed to ApplicationHost.CreateApplicationHost).
    public static IApplicationHost ApplicationHost => _applicationHost;

    [Obsolete("This Remoting API is not supported and throws PlatformNotSupportedException.", DiagnosticId = "SYSLIB0010")]
    public override object InitializeLifetimeService() => null!; // never expire lease

    // Called first when the application shuts down (System.Web raises the application shutdown web event).
    internal static Action? ShutdownStartingHook;

    // Called after Application_End (System.Web shuts health monitoring down).
    internal static Action? ShutdownCompletedHook;

    internal static void ShutdownCompleted()
    {
        try { ShutdownCompletedHook?.Invoke(); } catch (Exception) { }
    }

    internal static bool ShutdownInProgress => _stopping.IsCancellationRequested;

    // 4.8: trims the application's caches by the given percentage and returns the number of entries removed.
    internal static long TrimCache(int percent) => HttpRuntime.Cache.Trim(percent);

    // ApplicationManager.GetObject: the registered object of exactly this type (4.8 kept one per type), or null.
    internal static IRegisteredObject? GetRegisteredObject(Type type)
    {
        lock (_registered)
        {
            foreach (var obj in _registered)
            {
                if (obj.GetType() == type) return obj;
            }
        }
        return null;
    }
}
