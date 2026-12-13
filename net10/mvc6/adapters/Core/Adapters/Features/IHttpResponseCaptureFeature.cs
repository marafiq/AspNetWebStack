// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

#if NETCOREAPP

namespace Microsoft.AspNetCore.SystemWebAdapters.Features;

/// <summary>
/// Reads what a buffered response holds so far without sending or losing it; the output cache uses it the way 4.8's
/// OutputCacheModule read HttpWriter's buffers.
/// </summary>
public interface IHttpResponseCaptureFeature
{
    byte[]? GetBufferedContent();
}

#endif
