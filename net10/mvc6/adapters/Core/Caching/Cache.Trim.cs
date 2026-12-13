// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Runtime.Caching;

namespace System.Web.Caching;

public sealed partial class Cache
{
    // Used by the memory monitors (HostingEnvironment.TrimCache), as 4.8 trimmed its cache under memory pressure.
    internal long Trim(int percent) => _cache is MemoryCache memoryCache ? memoryCache.Trim(percent) : 0;
}
