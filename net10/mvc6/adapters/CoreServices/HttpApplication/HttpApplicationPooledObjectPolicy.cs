// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SystemWebAdapters.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.ObjectPool;
using Microsoft.Extensions.Options;

namespace Microsoft.AspNetCore.SystemWebAdapters;

/// <summary>
/// A policy to create an HttpApplication, associated modules, and add intrinsic events. For details, see the official documentation for
/// how this worked in ASP.NET Framework: https://docs.microsoft.com/en-us/dotnet/api/system.web.httpapplication#remarks
/// </summary>
internal sealed partial class HttpApplicationPooledObjectPolicy : PooledObjectPolicy<HttpApplication>, IDisposable
{
    private static readonly HashSet<string> UnsupportedEvents = new(StringComparer.OrdinalIgnoreCase)
    {
        // Fired before the ASP.NET page framework sends content to a requesting client (browser).
        
    };

    // As in 4.8 (HttpApplication.HookupEventHandlersForApplicationAndModules): every public EventHandler event on HttpApplication
    // is wired from a global.asax method named Application_<Event> or Application_On<Event>, plus Session_Start and Session_End.
    private static readonly Dictionary<string, Action<HttpApplication, EventHandler>> KnownEvents = BuildKnownEvents();

    private static Dictionary<string, Action<HttpApplication, EventHandler>> BuildKnownEvents()
    {
        var events = new Dictionary<string, Action<HttpApplication, EventHandler>>(StringComparer.OrdinalIgnoreCase)
        {
            { "Session_Start", (app, handler) => app.SessionStart += handler },
            { "Session_End", (app, handler) => app.SessionEnd += handler },
            { "Session_OnStart", (app, handler) => app.SessionStart += handler },
            { "Session_OnEnd", (app, handler) => app.SessionEnd += handler },
            { "Application_Start", (app, handler) => app.ApplicationStart += handler },
            { "Application_OnStart", (app, handler) => app.ApplicationStart += handler },
            { "Application_Init", (app, handler) => app.ApplicationInit += handler },
            { "Application_End", (app, handler) => app.ApplicationEnd += handler },
            { "Application_OnEnd", (app, handler) => app.ApplicationEnd += handler },
            { "Application_OnInit", (app, handler) => app.ApplicationInit += handler },
        };

        foreach (var e in typeof(HttpApplication).GetEvents(BindingFlags.Public | BindingFlags.Instance))
        {
            if (e.EventHandlerType != typeof(EventHandler) || e.AddMethod is null)
            {
                continue;
            }

            var add = e.AddMethod;
            Action<HttpApplication, EventHandler> register = (app, handler) => add.Invoke(app, new object[] { handler });
            var name = e.Name switch
            {
                "ApplicationStart" => "Start",
                "ApplicationInit" => "Init",
                "SessionStart" or "SessionEnd" => null,
                _ => e.Name,
            };

            if (name is null)
            {
                continue;
            }

            events.TryAdd("Application_" + name, register);
            events.TryAdd("Application_On" + name, register);
        }

        return events;
    }

    [LoggerMessage(0, LogLevel.Information, "Registered event {ApplicationType}.{EventName}")]
    private partial void LogRegistration(string applicationType, string eventName);

    [LoggerMessage(1, LogLevel.Warning, "HttpApplication event {ApplicationType}.{EventName} is unsupported")]
    private partial void LogUnsupported(string applicationType, string eventName);

    [LoggerMessage(2, LogLevel.Warning, "{ApplicationType}.{EventName} has unsupported signature")]
    private partial void LogInvalid(string applicationType, string eventName);

    private readonly ILogger<HttpApplicationPooledObjectPolicy> _logger;
    private readonly IServiceProvider _services;
    private readonly Lazy<Func<IServiceProvider, HttpApplication>> _factory;
    private readonly HttpApplicationState _state;

    public HttpApplicationPooledObjectPolicy(IServiceProvider services, IOptions<HttpApplicationOptions> options, ILogger<HttpApplicationPooledObjectPolicy> logger)
    {
        _logger = logger;
        _services = services;
        _state = new HttpApplicationState();
        HttpApplicationState.Shared = _state;
        _factory = new Lazy<Func<IServiceProvider, HttpApplication>>(() => CreateFactory(options.Value), isThreadSafe: true);

        // 4.8 shuts the application down in order: HostingEnvironment stops registered objects and background work, then
        // Application_End runs once on its own HttpApplication instance.
        services.GetService<Microsoft.Extensions.Hosting.IHostApplicationLifetime>()?.ApplicationStopping.Register(CallApplicationEnd);
    }

    private bool _ended;
    private Func<IServiceProvider, HttpApplication>? _endFactory;

    private void CallApplicationEnd()
    {
        lock (_factory)
        {
            if (_ended)
            {
                return;
            }

            _ended = true;
        }

        System.Web.Hosting.HostingEnvironment.Shutdown(TimeSpan.FromSeconds(30));

        if (!_started)
        {
            System.Web.Hosting.HostingEnvironment.ShutdownCompleted();
            return;
        }

        try
        {
            using var scope = _services.CreateScope();
            _ = _factory.Value;
            var app = _endFactory!(_services);
            app.Context = new DefaultHttpContext { RequestServices = scope.ServiceProvider }.AsSystemWeb();
            app.InvokeEvent(ApplicationEvent.ApplicationEnd);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Application_End threw.");
        }

        System.Web.Hosting.HostingEnvironment.ShutdownCompleted();
    }

    public override HttpApplication Create()
    {
        EnsureStartHasBeenCalled();

        var app = _factory.Value(_services);

        // This is invoked each time an HttpApplication is constructed
        app.InvokeEvent(ApplicationEvent.ApplicationInit);

        return app;
    }

    public override bool Return(HttpApplication obj)
    {
        obj.Context = null!;
        return true;
    }

    /// <summary>
    /// Creates a callback that will register implicit events on <see cref="HttpApplication"/>.
    /// </summary>
    /// <param name="options">Options for the <see cref="HttpApplication"/>.</param>
    /// <returns>A callback to create a new <see cref="HttpApplication"/> instance.</returns>
    /// <seealso cref="https://referencesource.microsoft.com/#System.Web/HttpApplication.cs,b24816e1097719dd"/>
    private Func<IServiceProvider, HttpApplication> CreateFactory(HttpApplicationOptions options)
    {
        options.ModuleCollection.MakeReadOnly();

        var eventInitializer = GetEventInitializer(options);
        var factory = ActivatorUtilities.CreateFactory(options.ApplicationType, Array.Empty<Type>());
        var moduleFactories = options.Modules
            .Select(m => (m.Key, ActivatorUtilities.CreateFactory(m.Value, Array.Empty<Type>())))
            .ToList();

        // 4.8 (HttpApplicationFactory.FireApplicationOnEnd) runs Application_End on a special instance with no modules.
        _endFactory = sp =>
        {
            var app = (HttpApplication)factory(sp, null);
            app.Initialize(HttpModuleCollection.Empty, _state, eventInitializer);
            return app;
        };

        if (moduleFactories.Count == 0)
        {
            return sp =>
            {
                var app = (HttpApplication)factory(sp, null);
                app.Initialize(HttpModuleCollection.Empty, _state, eventInitializer);
                return app;
            };
        }

        return sp =>
        {
            var app = (HttpApplication)factory(sp, null);
            var modules = new (string, IHttpModule)[moduleFactories.Count];

            for (var i = 0; i < moduleFactories.Count; i++)
            {
                var module = (IHttpModule)moduleFactories[i].Item2(sp, null);
                modules[i] = (moduleFactories[i].Key, module);
            }

            app.Initialize(new(modules), _state, eventInitializer);

            return app;
        };
    }

    private Action<HttpApplication> GetEventInitializer(HttpApplicationOptions options)
    {
        var type = options.ApplicationType;
        var typeName = type.FullName ?? type.Name;
        Action<HttpApplication>? known = default;

        foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            var state = EventParseState.None;

            if (UnsupportedEvents.Contains(method.Name))
            {
                state = EventParseState.NotSupported;
            }
            else if (KnownEvents.TryGetValue(method.Name, out var registration) && CreateHandler(method, ref state) is { } handler)
            {
                known += app => registration(app, handler(app));
            }

            if (state is EventParseState.Registered)
            {
                LogRegistration(typeName, method.Name);
            }
            else if (state is EventParseState.NotSupported)
            {
                LogUnsupported(typeName, method.Name);
            }
            else if (state is EventParseState.InvalidSignature)
            {
                LogInvalid(typeName, method.Name);
            }
        }

        return known ?? (_ => { });
    }

    private static BindableEventHandler? CreateHandler(MethodInfo method, ref EventParseState state)
    {
        var parameters = method.GetParameters();

        if (method.ReturnType == typeof(void))
        {
            if (parameters.Length == 0)
            {
                state = EventParseState.Registered;

                return app =>
                {
                    var d = method.CreateDelegate<Action>(app);

                    return (s, e) => d();
                };
            }

            if (parameters.Length == 2 && parameters[0].ParameterType == typeof(object) && parameters[1].ParameterType == typeof(EventArgs))
            {
                state = EventParseState.Registered;
                return app => method.CreateDelegate<EventHandler>(app);
            }
        }

        state = EventParseState.InvalidSignature;
        return null;
    }

    public void Dispose()
    {
        if (ReferenceEquals(HttpApplicationState.Shared, _state)) HttpApplicationState.Shared = null;
        _state.Dispose();
    }

    private delegate EventHandler BindableEventHandler(HttpApplication app);

    private enum EventParseState
    {
        None,
        Registered,
        NotSupported,
        InvalidSignature,
    }

    private bool _started;

    private void EnsureStartHasBeenCalled()
    {
        if (!_started)
        {
            CallApplicationStart();
        }
    }

    private void CallApplicationStart()
    {
        lock (_factory)
        {
            if (!_started)
            {
                using var scope = _services.CreateScope();

                var app = _factory.Value(_services);

                // ASP.NET Framework (integrated pipeline) gave Application_Start the first request's context with Request and
                // Response hidden ("Request is not available in this context"); Timestamp, Items, Application and Server work.
                var startContext = new DefaultHttpContext
                {
                    RequestServices = scope.ServiceProvider,
                };
                startContext.Features.Set<ITimestampFeature>(new StartTimestampFeature(DateTimeOffset.Now));
                var systemWebContext = startContext.AsSystemWeb();
                systemWebContext.HideRequestResponse = true;
                app.Context = systemWebContext;

                // This is only invoked at the beginning of the application
                // See https://referencesource.microsoft.com/#System.Web/HttpApplication.cs,2417
                // As 4.8 (HttpApplicationFactory.EnsureAppStartCalledForIntegratedMode): Application_Start runs once. If it throws,
                // the request that started it fails with that error and later requests go on without running it again.
                try
                {
                    app.InvokeEvent(ApplicationEvent.ApplicationStart);
                }
                catch (Exception e) when (e is not System.Web.HttpException)
                {
                    throw new System.Web.HttpException(e.Message, e);
                }
                finally
                {
                    _started = true;
                }
            }
        }
    }

    private sealed class StartTimestampFeature(DateTimeOffset timestamp) : ITimestampFeature
    {
        public DateTimeOffset Timestamp => timestamp;
    }
}
