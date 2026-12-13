// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Web.Caching;
using System.Web.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace System.Web;

public sealed partial class HttpRuntime
{
    public HttpRuntime()
    {
    }

    // Outside a running host this returns null, as System.Web 4.8 does outside ASP.NET.
    public static string AppDomainAppVirtualPath => HostingEnvironmentAccessor.TryGet(out var c) ? c.Options.AppDomainAppVirtualPath : null!;

    public static string AppDomainAppPath => HostingEnvironmentAccessor.TryGet(out var c) ? c.Options.AppDomainAppPath : null!;

    // 4.8: the application's bin folder, with a trailing separator.
    // An app built for net10.0 has its assemblies next to the program, not in <app>\bin; the host says where they are.
    public static string BinDirectory => AppContext.GetData("MVC6_BIN_DIR") is string bin && bin.Length > 0
        ? bin
        : HostingEnvironmentAccessor.TryGet(out var c)
            ? System.IO.Path.Combine(c.Options.AppDomainAppPath, "bin") + System.IO.Path.DirectorySeparatorChar
            : AppContext.BaseDirectory;

    // 4.7.2+: apps may set their own activator (a DI container); otherwise the host's services answer.
    private static IServiceProvider? _webObjectActivator;

    public static IServiceProvider WebObjectActivator
    {
        get => _webObjectActivator ?? (HostingEnvironmentAccessor.TryGet(out var c) ? c.Services : null!);
        set => _webObjectActivator = value;
    }

    private static Cache? _unhostedCache;

    // Outside a running host 4.8 still gives a working cache.
    public static Cache Cache => HostingEnvironmentAccessor.TryGet(out var c) ? c.Services.GetService<Cache>() ?? (_unhostedCache ??= new Cache()) : _unhostedCache ??= new Cache();
}
