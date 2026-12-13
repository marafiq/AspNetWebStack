// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Web.Hosting;

public abstract class VirtualFileBase : MarshalByRefObject
{
    // 4.8's implicit constructor; VirtualPath is null for objects created this way, as in 4.8.
    protected VirtualFileBase()
    {
        VirtualPath = null!;
    }

    private protected VirtualFileBase(string virtualPath)
    {
        VirtualPath = virtualPath;
    }

    public virtual string Name => VirtualPathUtility.GetFileName(VirtualPath);

    public string VirtualPath { get; }

    public abstract bool IsDirectory { get; }

    [Obsolete("This Remoting API is not supported and throws PlatformNotSupportedException.", DiagnosticId = "SYSLIB0010")]
    public override object InitializeLifetimeService() => null!; // never expire lease
}
