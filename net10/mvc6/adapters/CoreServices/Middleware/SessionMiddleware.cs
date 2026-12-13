// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Threading;
using System.Threading.Tasks;
using System.Web.SessionState;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SystemWebAdapters.Features;
using Microsoft.AspNetCore.SystemWebAdapters.SessionState;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Microsoft.AspNetCore.SystemWebAdapters;
internal partial class SessionLoadMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<SessionLoadMiddleware> _logger;

    [LoggerMessage(EventId = 0, Level = LogLevel.Trace, Message = "Initializing session state: {Behavior}")]
    private partial void LogMessage(SessionStateBehavior behavior);

    [LoggerMessage(EventId = 1, Level = LogLevel.Warning, Message = "Creating session on demand by synchronously waiting on a potential asynchronous connection")]
    private partial void LogOnDemand();

    private readonly TimeSpan CommitTimeout = TimeSpan.FromMinutes(1);

    public SessionLoadMiddleware(RequestDelegate next, ILogger<SessionLoadMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    // When System.Web's SessionStateModule runs in mode="Custom" it loads and saves the session itself, as 4.8 does.
    public Task InvokeAsync(HttpContextCore context)
    {
        if (SessionStateHooks.ModuleOwnsSession || context.Features.GetRequiredFeature<ISessionStateFeature>() is not { } feature || feature.Behavior is SessionStateBehavior.Disabled)
        {
            return _next(context);
        }

        return feature.Behavior is SessionStateBehavior.Default ? ManageDefaultStateAsync(context, feature) : ManageStateAsync(context, feature);
    }

    // 4.8 decides a Default request's session from its handler (IRequiresSessionState / IReadOnlySessionState), which is only
    // known once the System.Web pipeline has mapped it. Load lazily, on first use, with the handler's read-only choice.
    private async Task ManageDefaultStateAsync(HttpContextCore context, ISessionStateFeature feature)
    {
        var manager = context.RequestServices.GetRequiredService<ISessionManager>();
        var details = new SessionAttribute { SessionBehavior = SessionStateBehavior.Required };

        using var state = new LazySessionState(context, () =>
        {
            if (context.AsSystemWeb().ReadOnlySessionState)
            {
                details.SessionBehavior = SessionStateBehavior.ReadOnly;
            }

            LogMessage(details.SessionBehavior);
        }, details, manager);

        feature.State = state;

        try
        {
            // 4.8's SessionStateModule acquires the session at AcquireRequestState, asynchronously, once the handler is mapped.
            // Do the same here so a request that waits on another request's session lock never blocks a thread.
            if (context.AsSystemWeb().RequiresSessionState)
            {
                await state.LoadAsync();
            }

            await _next(context);

            if (state.IsCreated && !details.IsReadOnly)
            {
                using var cts = new CancellationTokenSource(CommitTimeout);
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, context.RequestAborted);

                await state.CommitAsync(linked.Token);
            }
        }
        finally
        {
            feature.State = null;
        }
    }

    private async Task ManageStateAsync(HttpContextCore context, ISessionStateFeature feature)
    {
        LogMessage(feature.Behavior);

        var manager = context.RequestServices.GetRequiredService<ISessionManager>();
        var details = new SessionAttribute { SessionBehavior = feature.Behavior, IsPreLoad = feature.IsPreLoad };

        using var state = !feature.IsPreLoad
#pragma warning disable CA2000 // False positive for CA2000 here
            ? new LazySessionState(context, LogOnDemand, details, manager)
#pragma warning restore CA2000 // Dispose objects before losing scope
            : await manager.CreateAsync(context, details);

        feature.State = state;

        try
        {
            await _next(context);

            if (!details.IsReadOnly)
            {
                using var cts = new CancellationTokenSource(CommitTimeout);
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(cts.Token, context.RequestAborted);

                await state.CommitAsync(linked.Token);
            }
        }
        finally
        {
            feature.State = null;
        }
    }

    private class LazySessionState : DelegatingSessionState
    {
        private readonly HttpContextCore _context;
        private readonly Action _log;
        private readonly SessionAttribute _metadata;
        private readonly ISessionManager _manager;
        private readonly object _gate = new();
        private ISessionState? _state;

        public LazySessionState(HttpContextCore context, Action log, SessionAttribute metadata, ISessionManager manager)
        {
            _context = context;
            _log = log;
            _metadata = metadata;
            _manager = manager;
        }

        public async ValueTask LoadAsync()
        {
            if (_state is not null)
            {
                return;
            }

            _log();
            var state = await _manager.CreateAsync(_context, _metadata);

            lock (_gate)
            {
                if (_state is null)
                {
                    _state = state;
                    return;
                }
            }

            state.Dispose();
        }

        protected override ISessionState State
        {
            get
            {
                if (_state is { } existing)
                {
                    return existing;
                }

                lock (_gate)
                {
                    if (_state is null)
                    {
                        _log();
                        _state = _manager.CreateAsync(_context, _metadata).GetAwaiter().GetResult();
                    }

                    return _state;
                }
            }
        }

        public bool IsCreated => _state is not null;

        // The base class disposes State, which would create a session that the request never used.
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _state?.Dispose();
            }
        }
    }
}
