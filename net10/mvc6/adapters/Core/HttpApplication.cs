// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Security.Principal;
using System.Web.Hosting;
using System.Web.SessionState;
using Microsoft.AspNetCore.SystemWebAdapters;
using Microsoft.AspNetCore.SystemWebAdapters.Features;
using Microsoft.Extensions.DependencyInjection;

namespace System.Web;

[Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1063:Implement IDisposable Correctly", Justification = Constants.ApiFromAspNet)]
public partial class HttpApplication : IDisposable
{
    private const string HttpApplicationMustBeInitialized = "HttpApplication must be initialized before use.";

    private HttpApplicationState _state = null!;
    private HttpContext? _context;

    private Dictionary<ApplicationEvent, EventHandler>? _events;
    private HttpModuleCollection? _modules;

    public HttpApplication()
    {
    }

    internal void Initialize(HttpModuleCollection modules, HttpApplicationState state, Action<HttpApplication> eventInitializer)
    {
        _modules = modules;
        _state = state;

        // 4.8 integrated pipeline: global.asax (its Application_* methods and what Init() hooks) is registered with IIS
        // as the last module, so for request events its handlers run after every module's handlers.
        _hookingApp = true;
        eventInitializer(this);
        _hookingApp = false;

        foreach (var module in modules.Modules)
        {
            module.Init(this);
        }

        HookupModuleEventHandlers();

        _hookingApp = true;
        try
        {
            Init();
        }
        finally
        {
            _hookingApp = false;
        }
    }

    // 4.8 (HttpApplicationFactory.ReflectOnMethodInfoIfItLooksLikeEventHandler, HttpApplication.HookupEventHandlersForApplicationAndModules):
    // a global.asax method named <Module>_<Event> or <Module>_On<Event>, where <Module> is the name a module is registered under,
    // is added to that module's event (Profile_MigrateAnonymous, AnonymousIdentification_Creating, FormsAuthentication_OnAuthenticate,
    // ...). It returns void and takes no parameters (EventHandler events only) or (object, EventArgs-derived). Application_* and
    // Session_* methods are wired by the application's event initializer. As in 4.8's integrated mode, an add accessor that
    // throws makes initialization fail.
    private void HookupModuleEventHandlers()
    {
        var type = GetType();

        if (type == typeof(HttpApplication) || _modules is null || _modules.Count == 0)
        {
            return;
        }

        foreach (var m in GetEventHandlerMethods(type))
        {
            var name = m.Name;
            var j = name.IndexOf('_', StringComparison.Ordinal);
            var targetName = name.Substring(0, j);

            if (string.Equals(targetName, "Application", StringComparison.OrdinalIgnoreCase) || string.Equals(targetName, "Session", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (_modules[targetName] is not { } target)
            {
                continue;
            }

            var targetType = target.GetType();
            var events = System.ComponentModel.TypeDescriptor.GetEvents(targetType);
            var eventName = name.Substring(j + 1);
            var foundEvent = events.Find(eventName, true);

            if (foundEvent is null && eventName.Length > 2 && eventName.StartsWith("on", StringComparison.OrdinalIgnoreCase))
            {
                foundEvent = events.Find(eventName.Substring(2), true);
            }

            var addMethod = foundEvent is null ? null : targetType.GetEvent(foundEvent.Name)?.GetAddMethod();

            if (addMethod is null || addMethod.GetParameters() is not { Length: 1 } addParameters)
            {
                continue;
            }

            var handlerType = addParameters[0].ParameterType;
            Delegate? handler;

            if (m.GetParameters().Length == 0)
            {
                if (handlerType != typeof(EventHandler))
                {
                    continue;
                }

                var method = m;
                handler = new EventHandler((s, e) => method.Invoke(method.IsStatic ? null : this, null));
            }
            else
            {
                handler = Delegate.CreateDelegate(handlerType, m.IsStatic ? null : this, m, throwOnBindFailure: false);
            }

            if (handler is null)
            {
                continue;
            }

            try
            {
                addMethod.Invoke(target, new object[] { handler });
            }
            catch (System.Reflection.TargetInvocationException e) when (e.InnerException is not null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            }
        }
    }

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, System.Reflection.MethodInfo[]> s_eventHandlerMethods = new();

    private static System.Reflection.MethodInfo[] GetEventHandlerMethods(Type type) => s_eventHandlerMethods.GetOrAdd(type, static t =>
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        var list = new List<System.Reflection.MethodInfo>();

        foreach (var m in t.GetMethods(all))
        {
            if (LooksLikeEventHandler(m))
            {
                list.Add(m);
            }
        }

        // base class private methods (GetMethods does not return those)
        if (t.BaseType is { } baseType && baseType != typeof(HttpApplication))
        {
            foreach (var m in baseType.GetMethods(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static))
            {
                if (m.IsPrivate && LooksLikeEventHandler(m))
                {
                    list.Add(m);
                }
            }
        }

        return list.ToArray();

        static bool LooksLikeEventHandler(System.Reflection.MethodInfo m)
        {
            if (m.ReturnType != typeof(void))
            {
                return false;
            }

            var parameters = m.GetParameters();

            switch (parameters.Length)
            {
                case 0:
                    break;
                case 2:
                    if (parameters[0].ParameterType != typeof(object))
                    {
                        return false;
                    }

                    if (parameters[1].ParameterType != typeof(EventArgs) && !parameters[1].ParameterType.IsSubclassOf(typeof(EventArgs)))
                    {
                        return false;
                    }

                    break;
                default:
                    return false;
            }

            var j = m.Name.IndexOf('_', StringComparison.Ordinal);
            return j > 0 && j < m.Name.Length - 1;
        }
    });

    private bool _hookingApp;
    private Dictionary<ApplicationEvent, EventHandler>? _appEvents;

    private static bool IsRequestNotification(ApplicationEvent e)
        => e is >= ApplicationEvent.BeginRequest and <= ApplicationEvent.PreSendRequestContent or ApplicationEvent.ExecuteRequestHandler;

    public HttpModuleCollection Modules
        => _modules ?? throw new InvalidOperationException(HttpApplicationMustBeInitialized);

    public HttpApplicationState Application
        => _state ?? throw new InvalidOperationException(HttpApplicationMustBeInitialized);

    public HttpContext Context
    {
        get => _context ?? throw new InvalidOperationException("HttpContext can only be accessed during valid request.");
        internal set
        {
            _context = value;
            if (value is not null)
            {
                HookRequestCompleted(value);
            }
        }
    }

    public HttpRequest Request => Context.Request;

    public HttpResponse Response => Context.Response;

    public HttpServerUtility Server => Context.Server;

    [Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1065:Do not raise exceptions in unexpected locations", Justification = Constants.ApiFromAspNet)]
    public HttpSessionState Session => Context.Session ?? throw new HttpException("Session is not available");

    public static void RegisterModule(Type moduleType)
        => HttpRuntime.WebObjectActivator.GetRequiredService<IModuleRegistrar>().RegisterModule(moduleType);

    public IPrincipal User => Context.User;

    public void CompleteRequest() => Context.Response.End();

    public virtual string? GetVaryByCustomString(HttpContext context, string custom)
    {
        if (string.Equals(custom, "browser", StringComparison.OrdinalIgnoreCase))
        {
            return context?.Request.Browser.Type;
        }

        return null;
    }

    public event EventHandler? BeginRequest
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? AuthenticateRequest
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? PostAuthenticateRequest
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? AuthorizeRequest
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? PostAuthorizeRequest
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? ResolveRequestCache
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? PostResolveRequestCache
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? MapRequestHandler
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? PostMapRequestHandler
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? AcquireRequestState
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? PostAcquireRequestState
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? PreRequestHandlerExecute
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? PostRequestHandlerExecute
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? ReleaseRequestState
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? PostReleaseRequestState
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? UpdateRequestCache
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? PostUpdateRequestCache
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? LogRequest
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? PostLogRequest
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? EndRequest
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? Error
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? Disposed
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    [Diagnostics.CodeAnalysis.SuppressMessage("Usage", "CA1816:Dispose methods should call SuppressFinalize", Justification = Constants.ApiFromAspNet)]
    public void Dispose()
    {
        InvokeEvent(ApplicationEvent.Disposed);

        foreach (var module in Modules.Modules)
        {
            module.Dispose();
        }
    }

    internal event EventHandler? SessionStart
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    internal event EventHandler? SessionEnd
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    internal event EventHandler? ApplicationStart
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    internal event EventHandler? ApplicationEnd
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    internal event EventHandler? ApplicationInit
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? PreSendRequestHeaders
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    public event EventHandler? PreSendRequestContent
    {
        add => AddEvent(value);
        remove => RemoveEvent(value);
    }

    private void AddEvent(EventHandler? handler, [CallerMemberName] string? name = null)
    {
        if (handler is null)
        {
            return;
        }

        if (Enum.TryParse<ApplicationEvent>(name, out var eventName))
        {
            AddEvent(eventName, handler);
        }
        else
        {
            throw new ArgumentOutOfRangeException(nameof(name));
        }
    }

    private void RemoveEvent(EventHandler? handler, [CallerMemberName] string? name = null)
    {
        if (handler is null)
        {
            return;
        }

        if (Enum.TryParse<ApplicationEvent>(name, out var eventName))
        {
            RemoveEvent(eventName, handler);
        }
        else
        {
            throw new ArgumentOutOfRangeException(nameof(name));
        }
    }

    private void AddEvent(ApplicationEvent appEvent, EventHandler handler)
    {
        var events = _hookingApp && IsRequestNotification(appEvent) ? (_appEvents ??= new()) : (_events ??= new());

        if (events.TryGetValue(appEvent, out var existing))
        {
            events[appEvent] = existing + handler;
        }
        else
        {
            events.Add(appEvent, handler);
        }
    }

    private void RemoveEvent(ApplicationEvent appEvent, EventHandler handler)
    {
        if (_appEvents is not null && _appEvents.TryGetValue(appEvent, out var app) && app != (app - handler))
        {
            RemoveFrom(_appEvents, appEvent, handler);
        }
        else if (_events is not null)
        {
            RemoveFrom(_events, appEvent, handler);
        }
    }

    private static void RemoveFrom(Dictionary<ApplicationEvent, EventHandler> events, ApplicationEvent appEvent, EventHandler handler)
    {
        if (events.TryGetValue(appEvent, out var existing))
        {
            if (existing - handler is { } updated)
            {
                events[appEvent] = updated;
            }
            else
            {
                events.Remove(appEvent);
            }
        }
    }

    // Called before the ApplicationStart handlers run (System.Web raises the application start web event and starts the
    // health monitoring heartbeat there, as 4.8 did before Application_Start).
    internal static Action<HttpApplication>? ApplicationStartingHook;

    // 4.8's HttpResponse.ReportRuntimeError for an exception thrown by a module or global.asax request event: System.Web sets it
    // to write the error page (or the <customErrors> redirect) when Application_Error left the error in place.
    internal static Action<HttpContext>? ReportRuntimeErrorHook;

    internal void InvokeEvent(ApplicationEvent appEvent)
    {
        if (appEvent == ApplicationEvent.ApplicationStart)
        {
            ApplicationStartingHook?.Invoke(this);
        }

        EventHandler? modules = null, app = null;
        _events?.TryGetValue(appEvent, out modules);
        _appEvents?.TryGetValue(appEvent, out app);

        if ((modules + app) is { } @event)
        {
            if (appEvent is ApplicationEvent.ApplicationStart or ApplicationEvent.ApplicationInit or ApplicationEvent.ApplicationEnd
                or ApplicationEvent.Disposed or ApplicationEvent.SessionStart or ApplicationEvent.SessionEnd || !TryRunStep(@event))
            {
                @event(this, EventArgs.Empty);
            }
        }
    }
}
