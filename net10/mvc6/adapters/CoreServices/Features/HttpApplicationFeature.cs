// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.ObjectPool;

namespace Microsoft.AspNetCore.SystemWebAdapters.Features;

internal sealed class HttpApplicationFeature : IHttpApplicationFeature, IHttpResponseEndFeature, IRequestExceptionFeature, IDisposable
{
    private static readonly HashSet<ApplicationEvent> _suppressThrow =
    [
        ApplicationEvent.LogRequest,
        ApplicationEvent.PostLogRequest,
        ApplicationEvent.EndRequest,
    ];

    private readonly IHttpResponseEndFeature _previous;
    private readonly ObjectPool<HttpApplication> _pool;

    private object? _contextOrApplication;
    private List<Exception>? _exceptions;

    public HttpApplicationFeature(HttpContextCore context, IHttpResponseEndFeature previousEnd, ObjectPool<HttpApplication> pool)
    {
        _contextOrApplication = context;
        _pool = pool;
        _previous = previousEnd;
    }

    public RequestNotification CurrentNotification { get; set; }

    public bool IsPostNotification { get; set; }

    // True once EndAsync ran, or once a request event failed: then, as on 4.8, the remaining request events and the handler
    // are skipped and the request goes straight to LogRequest/EndRequest.
    public bool IsEnded => _ended || _failed;

    private bool _ended;
    private bool _failed;

    public HttpApplication Application => _contextOrApplication switch
    {
        HttpContextCore context => InitializeApplication(context),
        HttpApplication app => app,
        null => throw new InvalidOperationException("HttpApplication is no longer available in the request"),
        _ => throw new InvalidOperationException("Unknown application instance")
    };

    private HttpApplication InitializeApplication(HttpContextCore context)
    {
        var app = _pool.Get();
        app.Context = context.AsSystemWeb();
        _contextOrApplication = app;
        return app;
    }

    ValueTask IHttpApplicationFeature.RaiseEventAsync(ApplicationEvent @event)
    {
        // Events with Begin/End (AddOn*Async) handlers are awaited so a request waiting on I/O holds no thread, as on 4.8.
        if (Application.HasAsyncSteps(@event))
        {
            return RaiseEventWithAsyncStepsAsync(@event);
        }

        RaiseEvent(@event);
        return ValueTask.CompletedTask;
    }

    private async ValueTask RaiseEventWithAsyncStepsAsync(ApplicationEvent appEvent)
    {
        SetNotification(appEvent);

        try
        {
            await Application.InvokeEventAsync(appEvent);
        }
        catch (Exception ex) when (!IsReentrant(ex))
        {
            OnEventError(appEvent, ex);
        }
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1031:Do not catch general exception types", Justification = "Must handle all exceptions here")]
    private void RaiseEvent(ApplicationEvent appEvent)
    {
        SetNotification(appEvent);

        try
        {
            Application.InvokeEvent(appEvent);
        }
        catch (Exception ex) when (!IsReentrant(ex))
        {
            OnEventError(appEvent, ex);
        }
    }

    private void SetNotification(ApplicationEvent appEvent)
    {
        (CurrentNotification, IsPostNotification) = appEvent switch
        {
            ApplicationEvent.BeginRequest => (RequestNotification.BeginRequest, false),
            ApplicationEvent.AuthenticateRequest => (RequestNotification.AuthenticateRequest, false),
            ApplicationEvent.PostAuthenticateRequest => (RequestNotification.AuthenticateRequest, true),
            ApplicationEvent.AuthorizeRequest => (RequestNotification.AuthorizeRequest, false),
            ApplicationEvent.PostAuthorizeRequest => (RequestNotification.AuthorizeRequest, true),
            ApplicationEvent.ResolveRequestCache => (RequestNotification.ResolveRequestCache, false),
            ApplicationEvent.PostResolveRequestCache => (RequestNotification.ResolveRequestCache, true),
            ApplicationEvent.MapRequestHandler => (RequestNotification.MapRequestHandler, false),
            ApplicationEvent.PostMapRequestHandler => (RequestNotification.MapRequestHandler, true),
            ApplicationEvent.AcquireRequestState => (RequestNotification.AcquireRequestState, false),
            ApplicationEvent.PostAcquireRequestState => (RequestNotification.AcquireRequestState, true),
            ApplicationEvent.PreRequestHandlerExecute => (RequestNotification.PreExecuteRequestHandler, false),
            ApplicationEvent.PostRequestHandlerExecute => (RequestNotification.ExecuteRequestHandler, true),
            ApplicationEvent.ReleaseRequestState => (RequestNotification.ReleaseRequestState, false),
            ApplicationEvent.PostReleaseRequestState => (RequestNotification.ReleaseRequestState, true),
            ApplicationEvent.UpdateRequestCache => (RequestNotification.UpdateRequestCache, false),
            ApplicationEvent.PostUpdateRequestCache => (RequestNotification.UpdateRequestCache, true),
            ApplicationEvent.LogRequest => (RequestNotification.LogRequest, false),
            ApplicationEvent.PostLogRequest => (RequestNotification.LogRequest, true),
            ApplicationEvent.EndRequest => (RequestNotification.EndRequest, false),
            ApplicationEvent.ExecuteRequestHandler => (RequestNotification.ExecuteRequestHandler, false),

            // Remaining events just continue using the existing notifications
            _ => (CurrentNotification, IsPostNotification),
        };
    }

    private void OnEventError(ApplicationEvent appEvent, Exception ex)
    {
        {
            AddError(ex);
            Application.InvokeEvent(ApplicationEvent.Error);

            if (!_suppressThrow.Contains(appEvent))
            {
                if (HttpApplication.ReportRuntimeErrorHook is { } report && Application.Context is { } context)
                {
                    // 4.8: an error in a request event skips the rest of the pipeline and reports the error, unless
                    // Application_Error called Server.ClearError().
                    report(context);
                    _failed = true;
                }
                else
                {
                    ThrowIfErrors();
                }
            }
        }
    }

    /// <summary>
    /// Checks to see if we're attempting to invoke the Error event when we're currently throwing the existing errors.
    /// This would imply a nested event invocation and we don't need to rethrow in that case.
    /// </summary>
    private bool IsReentrant(Exception e)
    {
        if (_exceptions is [{ } exception])
        {
            return ReferenceEquals(e, exception);
        }
        else if (e is AggregateException a && _exceptions is { } exceptions)
        {
            return a.InnerExceptions.SequenceEqual(exceptions);
        }

        return false;
    }

    private void ThrowIfErrors()
    {
        if (_exceptions is [{ } exception])
        {
            throw exception;
        }
        else if (_exceptions is { } exceptions)
        {
            throw new AggregateException(exceptions);
        }
    }

    async Task IHttpResponseEndFeature.EndAsync()
    {
        if (_ended)
        {
            return;
        }

        _ended = true;

        RaiseEvent(ApplicationEvent.LogRequest);
        RaiseEvent(ApplicationEvent.PostLogRequest);
        RaiseEvent(ApplicationEvent.EndRequest);

        // 4.8 finished the request's trace (TraceFinished, <trace requestLimit>) once every EndRequest handler had run.
        try
        {
            Application.Context?.EndTrace();
        }
        catch (Exception ex)
        {
            AddError(ex);
        }

        await _previous.EndAsync();

        // A request that called Application.Lock() without UnLock() must not block every later request (4.8: EnsureUnLock).
        try { Application.Application.EnsureUnLock(); } catch (InvalidOperationException) { }

        ThrowIfErrors();
    }

    private void AddError(Exception ex) => (_exceptions ??= new()).Add(ex);

    void IRequestExceptionFeature.Add(Exception exception) => AddError(exception);

    IReadOnlyList<Exception> IRequestExceptionFeature.Exceptions
        => ((IReadOnlyList<Exception>?)_exceptions) ?? Array.Empty<Exception>();

    void IRequestExceptionFeature.Clear() => _exceptions = null;

    public void Dispose()
    {
        if (_contextOrApplication is HttpApplication app)
        {
            _pool.Return(app);
            _contextOrApplication = null;
        }
    }
}
