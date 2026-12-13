// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Microsoft.AspNetCore.SystemWebAdapters;

// IIS split a request path into the handler's file path and PathInfo ("/elmah.axd/download" is FilePath "/elmah.axd",
// PathInfo "/download"). The handler mapping knows which paths are handlers, so it sets this; it returns where PathInfo starts, or -1.
internal static class PathInfoSplitter
{
    internal static System.Func<string, int>? Find;
}
