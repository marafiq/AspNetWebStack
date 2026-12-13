// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.SystemWebAdapters;
using Microsoft.AspNetCore.SystemWebAdapters.SessionState.Serialization;
using Microsoft.AspNetCore.SystemWebAdapters.SessionState.Wrapped;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

public static class WrappedSessionExtensions
{
    public static ISystemWebAdapterBuilder AddWrappedAspNetCoreSession(this ISystemWebAdapterBuilder builder, Action<SessionOptions>? options = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (options is null)
        {
            builder.Services.AddSession();
        }
        else
        {
            builder.Services.AddSession(options);
        }

        builder.Services.TryAddSingleton<ICompositeSessionKeySerializer, CompositeSessionKeySerializer>();
        builder.Services.AddSingleton<ISessionManager, AspNetCoreSessionManager>();

        return builder;
    }

    // 4.8's default InProc session: live objects in memory, no serialization or key registration.
    public static ISystemWebAdapterBuilder AddInProcSession(this ISystemWebAdapterBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.Services.AddMemoryCache();
        builder.Services.AddSingleton<ISessionManager, Microsoft.AspNetCore.SystemWebAdapters.SessionState.InProc.InProcSessionManager>();

        return builder;
    }
}
