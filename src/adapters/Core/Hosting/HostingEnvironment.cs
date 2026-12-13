// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Web.Caching;
using System.Web.Util;
using Microsoft.AspNetCore.SystemWebAdapters;
using Microsoft.Extensions.DependencyInjection;

namespace System.Web.Hosting;

// Outside a running host the members answer as 4.8 does outside ASP.NET (null), instead of throwing.
// 4.8 declares this a sealed class with a public constructor (tests and hosts create one); all members are static.
public sealed partial class HostingEnvironment : MarshalByRefObject
{
    // 4.8: the constructor makes this object the AppDomain's hosting environment (a second one throws), so IsHosted is true and
    // RegisterVirtualPathProvider works from then on. Unit tests of 4.8 apps create one this way. Outside a running host it sets up a
    // hosting environment of its own, with the application paths 4.8's HttpRuntime read from the AppDomain data (.appVPath, .appPath).
    public HostingEnvironment()
    {
        lock (_ctorLock)
        {
            if (HostingEnvironmentAccessor.TryGet(out var current))
            {
                if (current.Options.IsHosted)
                {
                    throw new InvalidOperationException("Only one HostingEnvironment is allowed in an AppDomain.");
                }

                current.Options.IsHosted = true;
                return;
            }

            var options = new SystemWebAdaptersOptions { IsHosted = true };
            if (AppDomain.CurrentDomain.GetData(".appVPath") is string appVPath && appVPath.Length > 0)
            {
                options.AppDomainAppVirtualPath = options.ApplicationVirtualPath = appVPath.EndsWith('/') ? appVPath : appVPath + "/";
            }

            if (AppDomain.CurrentDomain.GetData(".appPath") is string appPath && appPath.Length > 0)
            {
                options.AppDomainAppPath = options.ApplicationPhysicalPath = appPath;
            }

            if (AppDomain.CurrentDomain.GetData(".appId") is string appId)
            {
                options.ApplicationID = appId;
            }

            _ = new HostingEnvironmentAccessor(new ServiceCollection().BuildServiceProvider(), Microsoft.Extensions.Options.Options.Create(options));
        }
    }

    private static readonly object _ctorLock = new();

    public static string ApplicationID => HostingEnvironmentAccessor.TryGet(out var c) ? c.Options.ApplicationID : null!;

    public static bool IsHosted => HostingEnvironmentAccessor.TryGet(out var current) && current.Options.IsHosted;

    public static string ApplicationPhysicalPath => HostingEnvironmentAccessor.TryGet(out var c) ? c.Options.ApplicationPhysicalPath : null!;

    public static string ApplicationVirtualPath => HostingEnvironmentAccessor.TryGet(out var c) ? c.Options.ApplicationVirtualPath : null!;

    public static string SiteName => HostingEnvironmentAccessor.TryGet(out var c) ? c.Options.SiteName : null!;

    public static VirtualPathProvider? VirtualPathProvider => HostingEnvironmentAccessor.TryGet(out var c) ? c.Options.VirtualPathProvider : null;

    public static void RegisterVirtualPathProvider(VirtualPathProvider virtualPathProvider)
    {
        ArgumentNullException.ThrowIfNull(virtualPathProvider);

        RegisterVirtualPathProviderInternal(virtualPathProvider);
    }

    // 4.8's internal entry point (also used by code that registers a provider on a precompiled site); the options setter hands the
    // new provider the previous one (VirtualPathProvider.Initialize), as 4.8 did.
    internal static void RegisterVirtualPathProviderInternal(VirtualPathProvider virtualPathProvider)
    {
        HostingEnvironmentAccessor.Current.Options.VirtualPathProvider = virtualPathProvider;
    }

    public static string MapPath(string? virtualPath)
    {
        if (string.IsNullOrEmpty(virtualPath))
        {
            throw new ArgumentNullException(nameof(virtualPath));
        }

        // original implementation disallows paths that are not virtual or do not begin with a forward slash, e.g. file.txt.
        if (!VirtualPathUtilityImpl.IsAppRelative(virtualPath) && UrlPath.FixVirtualPathSlashes(virtualPath)[0] != '/')
        {
            throw new ArgumentException($"The relative virtual path '{virtualPath}' is not allowed here.");
        }

        // original implementation allows paths starting with // and \\ but MapPathUtility.MapPath() throws
        // an error that the path is a physical path.  to avoid the error, collapsing multiple leading slash characters
        // to a single slash.
        if (UrlPath.IsUncSharePath(virtualPath))
        {
            virtualPath = $"/{virtualPath.TrimStart('/', '\\')}";
        }

        // Outside a running host this returns null, as System.Web 4.8 does outside ASP.NET.
        if (!HostingEnvironmentAccessor.TryGet(out var current))
        {
            return null!;
        }

        // A hosting environment created by the public constructor has no request services; 4.8 mapped nothing there either.
        return current.Services.GetService<IMapPathUtility>()?.MapPath("/", virtualPath) ?? null!;
    }

    public static Cache Cache => HttpRuntime.Cache;

    // Registered objects and background work, as in 4.8: on shutdown each registered object gets Stop(false), then Stop(true)
    // if it is still registered after 30 seconds; background work sees its token cancelled and gets up to 30 seconds to finish.
    private static readonly System.Collections.Generic.HashSet<IRegisteredObject> _registered = new();
    private static readonly System.Threading.CancellationTokenSource _stopping = new();
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<System.Threading.Tasks.Task, byte> _work = new();
    private static int _busy;

    public static void RegisterObject(IRegisteredObject obj) { ArgumentNullException.ThrowIfNull(obj); lock (_registered) _registered.Add(obj); }

    public static void UnregisterObject(IRegisteredObject obj) { ArgumentNullException.ThrowIfNull(obj); lock (_registered) _registered.Remove(obj); }

    public static void QueueBackgroundWorkItem(Action<System.Threading.CancellationToken> workItem)
    {
        ArgumentNullException.ThrowIfNull(workItem);
        QueueBackgroundWorkItem(ct => { workItem(ct); return System.Threading.Tasks.Task.CompletedTask; });
    }

    public static void QueueBackgroundWorkItem(Func<System.Threading.CancellationToken, System.Threading.Tasks.Task> workItem)
    {
        ArgumentNullException.ThrowIfNull(workItem);
        if (!IsHosted) throw new InvalidOperationException("This operation can only be performed when the application is hosted.");
        if (_stopping.IsCancellationRequested) return;
        var task = System.Threading.Tasks.Task.Run(async () => { try { await workItem(_stopping.Token).ConfigureAwait(false); } catch (Exception) { } });
        _work.TryAdd(task, 0);
        task.ContinueWith(t => _work.TryRemove(t, out _), System.Threading.Tasks.TaskScheduler.Default);
    }

    public static event EventHandler? StopListening;

    public static void IncrementBusyCount() => System.Threading.Interlocked.Increment(ref _busy);

    public static void DecrementBusyCount() => System.Threading.Interlocked.Decrement(ref _busy);

    public static void MessageReceived() { }

    public static bool InClientBuildManager => false;

    public static bool IsDevelopmentEnvironment => false;

    public static ApplicationShutdownReason ShutdownReason { get; private set; } = ApplicationShutdownReason.None;

    public static Exception? InitializationException => null;

    public static int MaxConcurrentRequestsPerCPU { get; set; } = 5000;

    public static int MaxConcurrentThreadsPerCPU { get; set; }

    internal static Action? InitiateShutdownHook;

    public static void InitiateShutdown()
    {
        ShutdownReason = ApplicationShutdownReason.HostingEnvironment;
        InitiateShutdownHook?.Invoke();
    }

    internal static void Shutdown(TimeSpan grace)
    {
        if (ShutdownReason == ApplicationShutdownReason.None) ShutdownReason = ApplicationShutdownReason.HostingEnvironment;
        try { ShutdownStartingHook?.Invoke(); } catch (Exception) { }
        try { StopListening?.Invoke(null, EventArgs.Empty); } catch (Exception) { }
        IRegisteredObject[] objects;
        // As 4.8: objects that implement IStopListeningRegisteredObject get StopListening() before Stop.
        lock (_registered) objects = new System.Collections.Generic.List<IRegisteredObject>(_registered).ToArray();
        foreach (var o in objects) { if (o is IStopListeningRegisteredObject s) { try { s.StopListening(); } catch (Exception) { } } }
        _stopping.Cancel();
        lock (_registered) objects = new System.Collections.Generic.List<IRegisteredObject>(_registered).ToArray();
        foreach (var o in objects) { try { o.Stop(false); } catch (Exception) { } }
        var deadline = DateTime.UtcNow + grace;
        var pending = new System.Collections.Generic.List<System.Threading.Tasks.Task>(_work.Keys);
        if (pending.Count > 0) System.Threading.Tasks.Task.WaitAll(pending.ToArray(), Max(deadline - DateTime.UtcNow));
        while (DateTime.UtcNow < deadline) { lock (_registered) if (_registered.Count == 0) break; System.Threading.Thread.Sleep(50); }
        lock (_registered) objects = new System.Collections.Generic.List<IRegisteredObject>(_registered).ToArray();
        foreach (var o in objects) { try { o.Stop(true); } catch (Exception) { } }
    }

    private static TimeSpan Max(TimeSpan t) => t < TimeSpan.Zero ? TimeSpan.Zero : t;
}
