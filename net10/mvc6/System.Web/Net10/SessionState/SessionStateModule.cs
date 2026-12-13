// 4.8's SessionStateModule (reference source State/SessionStateModule.cs) for <sessionState mode="Custom">: it reads the
// <system.web><sessionState> element of the application's web.config (customProvider and <providers>, sessionIDManagerType,
// cookieName, cookieSameSite, timeout, regenerateExpiredSessionId), creates the SessionStateStoreProviderBase and the
// ISessionIDManager per HttpApplication instance as 4.8 does, and on each request
//   AcquireRequestState: gets the item (GetItemExclusive, or GetItem for an IReadOnlySessionState handler or a ReadOnly
//     SessionStateBehavior), polling every 500 ms while another request holds the lock, and attaches an HttpSessionStateContainer,
//     so HttpContext.Session is the 4.8 HttpSessionState over it; a new session raises Start;
//   ReleaseRequestState: saves (SetAndReleaseItemExclusive) when the items changed or the session is new, otherwise releases the
//     lock (ReleaseItemExclusive); Abandon removes the item (RemoveItem); untouched new sessions are not stored;
//   EndRequest: releases a request that never reached ReleaseRequestState (an error or Response.End), and calls EndRequest.
// Session_End is raised as in 4.8: when global.asax handles it (or code adds an End handler) the module hands the provider an
// expire callback (SetItemExpireCallback), and Session_End runs when the provider calls it, and for an abandoned session that
// was never stored when the provider said it supports expiry. Global.asax's Session_Start runs when the session is new (the
// adapters raise it right after AcquireRequestState).
// Every other mode (InProc, the default; Off; StateServer; SQLServer) leaves session state to the adapters, unchanged.
// Not ported: cookieless session IDs (see SessionIDManager), partitionResolverType (StateServer/SQLServer only), impersonation
// (useHostingIdentity), and the per-session request queue limit (aspnet:RequestQueueLimitPerSession).
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Compilation;
using System.Web.Configuration;
using System.Web.Hosting;
using System.Xml.Linq;

namespace System.Web.SessionState {
  public sealed class SessionStateModule : ISessionStateModule {
    internal const int TIMEOUT_DEFAULT = 20;
    internal const SessionStateMode MODE_DEFAULT = SessionStateMode.InProc;
    const int LOCKED_ITEM_POLLING_INTERVAL = 500; // milliseconds

    static int s_timeout;
    static bool s_configRegenerateExpiredSessionId;
    internal static HttpCookieMode s_configCookieless;
    internal static SessionStateMode s_configMode;

    /* per application vars */
    HttpApplication _app;
    EventHandler _sessionStartEventHandler;
    ISessionIDManager _idManager;
    bool _usingAspnetSessionIdManager;
    SessionStateStoreProviderBase _store;
    bool _supportSessionExpiry;
    readonly SessionOnEndTarget _onEndTarget = new SessionOnEndTarget();

    /* per request data goes in _rq* variables */
    bool _acquireCalled;
    bool _releaseCalled;
    HttpSessionStateContainer _rqSessionState;
    string _rqId;
    bool _rqIdNew;
    ISessionStateItemCollection _rqSessionItems;
    HttpStaticObjectsCollection _rqStaticObjects;
    bool _rqIsNewSession;
    bool _rqSessionStateNotFound;
    bool _rqReadonly;
    HttpContext _rqContext;
    SessionStateStoreData _rqItem;
    object _rqLockId;
    TimeSpan _rqExecutionTimeout;
    bool _rqAddedCookie;
    SessionStateActions _rqActionFlags;
    bool _rqSupportSessionIdReissue;

    // Set by the handler wrapper (System.Web.Net10.ErrorHandlingHandler) when a handler's exception became the error page: 4.8
    // skipped to EndRequest with Context.Error still set, so the session was released without saving.
    internal const string HandlerErrorKey = "System.Web.SessionState.HandlerError";

    public SessionStateModule() { }

    SessionStateStoreProviderBase InitCustomStore(SessionStateConfig config) {
      string providerName = config.CustomProvider;
      if (string.IsNullOrEmpty(providerName))
        throw new ConfigurationErrorsException(string.Format(CultureInfo.CurrentCulture, SessionStateMessages.Invalid_session_custom_provider, providerName), config.File, 0);
      if (!config.Providers.TryGetValue(providerName, out var ps))
        throw new ConfigurationErrorsException(string.Format(CultureInfo.CurrentCulture, SessionStateMessages.Missing_session_custom_provider, providerName), config.File, 0);
      return (SessionStateStoreProviderBase)ProvidersHelper.InstantiateProvider(ps, typeof(SessionStateStoreProviderBase));
    }

    ISessionIDManager InitSessionIDManager(SessionStateConfig config) {
      string sessionIDManagerType = config.SessionIDManagerType;
      ISessionIDManager iManager;
      if (string.IsNullOrEmpty(sessionIDManagerType)) {
        iManager = new SessionIDManager();
        _usingAspnetSessionIdManager = true;
      }
      else {
        Type managerType;
        try { managerType = BuildManager.GetType(sessionIDManagerType, true, false); }
        catch (Exception e) when (e is not ConfigurationException) { throw new ConfigurationErrorsException(e.Message, e, config.File, 0); }
        if (!typeof(ISessionIDManager).IsAssignableFrom(managerType))
          throw new ConfigurationErrorsException($"Type '{managerType.FullName}' does not inherit from '{typeof(ISessionIDManager).FullName}'.", config.File, 0);
        iManager = (ISessionIDManager)(HttpRuntime.WebObjectActivator?.GetService(managerType) ?? Activator.CreateInstance(managerType));
      }
      iManager.Initialize();
      return iManager;
    }

    public void Init(HttpApplication app) {
      ArgumentNullException.ThrowIfNull(app);
      var config = SessionStateConfig.Current;
      // InProc, Off, StateServer and SQLServer: the adapters keep providing session state.
      if (config.Mode != SessionStateMode.Custom) return;

      SessionStateHooks.ModuleOwnsSession = true;
      s_timeout = config.TimeoutMinutes;
      s_configRegenerateExpiredSessionId = config.RegenerateExpiredSessionId;
      s_configCookieless = config.Cookieless;
      s_configMode = config.Mode;

      _app = app;
      app.AcquireRequestState += OnAcquireState;
      app.ReleaseRequestState += OnReleaseState;
      app.EndRequest += OnEndRequest;
      _store = InitCustomStore(config);
      _idManager = InitSessionIDManager(config);

      // 4.8 hooks global.asax's Session_End to this module's End event.
      if (app.HasSessionEndHandler) AddEndHandler();
    }

    public void Dispose() => _store?.Dispose();

    void ResetPerRequestFields() {
      _rqSessionState = null;
      _rqId = null;
      _rqSessionItems = null;
      _rqStaticObjects = null;
      _rqIsNewSession = false;
      _rqSessionStateNotFound = true;
      _rqReadonly = false;
      _rqItem = null;
      _rqContext = null;
      _rqLockId = null;
      _rqExecutionTimeout = TimeSpan.Zero;
      _rqAddedCookie = false;
      _rqIdNew = false;
      _rqActionFlags = 0;
      _rqSupportSessionIdReissue = false;
    }

    public event EventHandler Start {
      add => _sessionStartEventHandler += value;
      remove => _sessionStartEventHandler -= value;
    }

    // Global.asax's Session_Start (bound to the application, not to this event, on .NET 10) counts as a Start handler too.
    bool HasStartHandler => _sessionStartEventHandler != null || (_app != null && _app.HasSessionStartHandler);

    void OnStart(EventArgs e) => _sessionStartEventHandler?.Invoke(this, e);

    // As in 4.8, End only counts its handlers: when the provider calls the expire callback, global.asax's Session_End runs.
    public event EventHandler End {
      add => AddEndHandler();
      remove {
        lock (_onEndTarget) {
          --_onEndTarget.SessionEndEventHandlerCount;
          if (_store != null && _onEndTarget.SessionEndEventHandlerCount == 0) {
            _store.SetItemExpireCallback(null);
            _supportSessionExpiry = false;
          }
        }
      }
    }

    void AddEndHandler() {
      lock (_onEndTarget) {
        if (_store != null && _onEndTarget.SessionEndEventHandlerCount == 0)
          _supportSessionExpiry = _store.SetItemExpireCallback(new SessionStateItemExpireCallback(_onEndTarget.RaiseSessionOnEnd));
        ++_onEndTarget.SessionEndEventHandlerCount;
      }
    }

    /*
     * Acquire session state. 4.8 polls a locked item on a timer; the .NET 10 pipeline raises AcquireRequestState synchronously,
     * so this waits on the request's thread, with the same interval and the same execution timeout.
     */
    void OnAcquireState(object source, EventArgs e) {
      _acquireCalled = true;
      _releaseCalled = false;
      ResetPerRequestFields();
      _rqContext = ((HttpApplication)source).Context;

      _store.InitializeRequest(_rqContext);
      bool requiresState = _rqContext.RequiresSessionState;

      if (_idManager.InitializeRequest(_rqContext, false, out _rqSupportSessionIdReissue)) return;

      _rqId = _idManager.GetSessionID(_rqContext);

      if (!requiresState) {
        if (_rqId != null) _store.ResetItemTimeout(_rqContext, _rqId);
        return;
      }

      _rqExecutionTimeout = TimeSpan.FromSeconds(_rqContext.Server.ScriptTimeout);
      _rqReadonly = _rqContext.ReadOnlySessionState;

      bool isCompleted = true;
      if (_rqId != null) {
        isCompleted = GetSessionStateItem();
      }
      else {
        bool redirected = CreateSessionId();
        _rqIdNew = true;
        if (redirected) {
          if (s_configRegenerateExpiredSessionId) CreateUninitializedSessionState();
          return;
        }
      }

      if (!isCompleted) PollLockedSession();
      CompleteAcquireState();
    }

    internal bool CreateSessionId() {
      _rqId = _idManager.CreateSessionID(_rqContext);
      _idManager.SaveSessionID(_rqContext, _rqId, out bool redirected, out _rqAddedCookie);
      return redirected;
    }

    void CompleteAcquireState() {
      if (_rqItem != null) {
        _rqSessionStateNotFound = false;
        _rqIsNewSession = (_rqActionFlags & SessionStateActions.InitializeItem) != 0;
      }
      else {
        _rqIsNewSession = true;
        _rqSessionStateNotFound = true;
        // The request has an ID whose session expired: a new ID when asked to regenerate it and the ID manager can reissue it.
        if (!_rqIdNew && s_configRegenerateExpiredSessionId && _rqSupportSessionIdReissue) {
          if (CreateSessionId()) {
            CreateUninitializedSessionState();
            return;
          }
        }
      }

      InitStateStoreItem(true);

      if (_rqIsNewSession) OnStart(EventArgs.Empty);
    }

    void CreateUninitializedSessionState() => _store.CreateUninitializedItem(_rqContext, _rqId, s_timeout);

    internal void InitStateStoreItem(bool addToContext) {
      _rqItem ??= _store.CreateNewStoreData(_rqContext, s_timeout);
      _rqSessionItems = _rqItem.Items ?? throw new HttpException(SessionStateMessages.Null_value_for_SessionStateItemCollection);
      _rqStaticObjects = _rqItem.StaticObjects;
      _rqSessionItems.Dirty = false;
      _rqSessionState = new HttpSessionStateContainer(_rqId, _rqSessionItems, _rqStaticObjects, _rqItem.Timeout, _rqIsNewSession, s_configCookieless, s_configMode, _rqReadonly);
      if (addToContext) SessionStateUtility.AddHttpSessionStateToContext(_rqContext, _rqSessionState);
    }

    bool GetSessionStateItem() {
      bool isCompleted = true;
      bool locked;
      TimeSpan lockAge;

      if (_rqReadonly) {
        _rqItem = _store.GetItem(_rqContext, _rqId, out locked, out lockAge, out _rqLockId, out _rqActionFlags);
      }
      else {
        _rqItem = _store.GetItemExclusive(_rqContext, _rqId, out locked, out lockAge, out _rqLockId, out _rqActionFlags);
        // The item is gone (expired or abandoned) and nobody holds it: create an uninitialized one under the same ID and lock it.
        if (_rqItem == null && !locked && _rqId != null) {
          if (!(s_configCookieless == HttpCookieMode.UseUri && s_configRegenerateExpiredSessionId)) {
            CreateUninitializedSessionState();
            _rqItem = _store.GetItemExclusive(_rqContext, _rqId, out locked, out lockAge, out _rqLockId, out _rqActionFlags);
          }
        }
      }

      if (_rqItem == null && locked) {
        // A lock held longer than the execution timeout belongs to a request that is gone: release it.
        if (lockAge >= _rqExecutionTimeout) _store.ReleaseItemExclusive(_rqContext, _rqId, _rqLockId);
        isCompleted = false;
      }
      return isCompleted;
    }

    void PollLockedSession() {
      var started = _rqContext.Timestamp;
      while (true) {
        if (DateTime.Now - started > _rqExecutionTimeout) throw new HttpException(SessionStateMessages.Request_timed_out);
        Thread.Sleep(LOCKED_ITEM_POLLING_INTERVAL);
        if (GetSessionStateItem()) return;
      }
    }

    internal bool SessionIDManagerUseCookieless => !_usingAspnetSessionIdManager && s_configCookieless == HttpCookieMode.UseUri;

    /*
     * Release session state
     */
    void OnReleaseState(object source, EventArgs eventArgs) {
      bool setItemCalled = false;
      _releaseCalled = true;
      var context = ((HttpApplication)source).Context;

      if (_rqSessionState != null) {
        SessionStateUtility.RemoveHttpSessionStateFromContext(_rqContext);

        // Don't store untouched new sessions (static objects are never accessed on .NET 10).
        if (_rqSessionStateNotFound && !HasStartHandler && !_rqSessionItems.Dirty) {
        }
        else if (_rqSessionState.IsAbandoned) {
          if (_rqSessionStateNotFound) {
            if (_supportSessionExpiry) _onEndTarget.RaiseSessionOnEnd(_rqId, _rqItem);
          }
          else {
            _store.RemoveItem(_rqContext, _rqId, _rqLockId, _rqItem);
          }
        }
        else if (!_rqReadonly || (_rqIsNewSession && HasStartHandler && !SessionIDManagerUseCookieless)) {
          if (context.Error == null && !context.Items.Contains(HandlerErrorKey) && (_rqSessionStateNotFound || _rqSessionItems.Dirty || _rqItem.Timeout != _rqSessionState.Timeout)) {
            if (_rqItem.Timeout != _rqSessionState.Timeout) _rqItem.Timeout = _rqSessionState.Timeout;
            setItemCalled = true;
            _store.SetAndReleaseItemExclusive(_rqContext, _rqId, _rqItem, _rqLockId, _rqSessionStateNotFound);
          }
          else if (!_rqSessionStateNotFound) {
            _store.ReleaseItemExclusive(_rqContext, _rqId, _rqLockId);
          }
        }
      }

      // A cookie for a session that was never stored is taken back while the response can still change.
      if (_rqAddedCookie && !setItemCalled && !context.Response.HeadersWritten) _idManager.RemoveSessionID(_rqContext);

      // 4.8 (integrated pipeline) skips EndRequest for a request that needs no session.
      if (!context.RequiresSessionState) {
        _acquireCalled = false;
        _releaseCalled = false;
        ResetPerRequestFields();
      }
    }

    /*
     * End of request processing. Possibly does release if skipped due to errors
     */
    void OnEndRequest(object source, EventArgs eventArgs) {
      var context = ((HttpApplication)source).Context;
      if (!context.RequiresSessionState) {
        _acquireCalled = false;
        _releaseCalled = false;
        ResetPerRequestFields();
        return;
      }

      try {
        if (!_releaseCalled) {
          if (_acquireCalled) {
            // The request short-circuited (an error, Response.End): release here.
            OnReleaseState(source, eventArgs);
          }
          else {
            // 'advise': the session was not acquired; just keep it alive.
            _rqContext ??= context;
            _store.InitializeRequest(_rqContext);
            _idManager.InitializeRequest(_rqContext, true, out _);
            string id = _idManager.GetSessionID(context);
            if (id != null) _store.ResetItemTimeout(context, id);
          }
        }
        _store.EndRequest(_rqContext ?? context);
      }
      finally {
        _acquireCalled = false;
        _releaseCalled = false;
        ResetPerRequestFields();
      }
    }

    public void ReleaseSessionState(HttpContext context) {
      ArgumentNullException.ThrowIfNull(context);
      if (_acquireCalled && !_releaseCalled) {
        try { OnReleaseState(context.ApplicationInstance, null); }
        catch { }
      }
    }

    public Task ReleaseSessionStateAsync(HttpContext context) {
      ReleaseSessionState(context);
      return Task.CompletedTask;
    }
  }

  /*
   * Calls Session_End. An object other than the module, as in 4.8, because the module may be disposed when a session ends.
   */
  sealed class SessionOnEndTarget {
    internal int SessionEndEventHandlerCount { get; set; }

    internal void RaiseOnEnd(HttpSessionState sessionState) {
      if (SessionEndEventHandlerCount > 0) HttpApplication.EndSession(sessionState);
    }

    internal void RaiseSessionOnEnd(string id, SessionStateStoreData item) {
      var container = new HttpSessionStateContainer(id, item.Items, item.StaticObjects, item.Timeout, false,
        SessionStateModule.s_configCookieless, SessionStateModule.s_configMode, true);
      var sessionState = new HttpSessionState(container);
      // 4.8 runs it on a work item (a thread-pool thread).
      ThreadPool.UnsafeQueueUserWorkItem(_ => {
        try { RaiseOnEnd(sessionState); }
        catch { }
      }, null);
    }
  }

  // The <system.web><sessionState> element of the application's root web.config, with 4.8's defaults.
  internal sealed class SessionStateConfig {
    internal SessionStateMode Mode = SessionStateModule.MODE_DEFAULT;
    internal string CustomProvider = string.Empty;
    internal readonly Dictionary<string, ProviderSettings> Providers = new(StringComparer.Ordinal);
    internal HttpCookieMode Cookieless = SessionIDManager.COOKIEMODE_DEFAULT;
    internal string CookieName = SessionIDManager.SESSION_COOKIE_DEFAULT;
    internal SameSiteMode CookieSameSite = SameSiteMode.Lax;
    internal int TimeoutMinutes = SessionStateModule.TIMEOUT_DEFAULT;
    internal bool RegenerateExpiredSessionId = true;
    internal string SessionIDManagerType = string.Empty;
    internal string File;

    static readonly Lazy<SessionStateConfig> s_current = new(Load);

    internal static SessionStateConfig Current => s_current.Value;

    static SessionStateConfig Load() {
      var config = new SessionStateConfig();
      var root = HostingEnvironment.ApplicationPhysicalPath;
      if (root == null) return config;
      var file = Path.Combine(root, "Web.config");
      if (!System.IO.File.Exists(file)) file = Path.Combine(root, "web.config");
      if (!System.IO.File.Exists(file)) return config;
      XElement element;
      try { element = XDocument.Load(file).Root?.Element("system.web")?.Element("sessionState"); }
      catch { return config; }
      if (element == null) return config;
      config.File = file;
      string A(string name) => (string)element.Attribute(name);

      if (A("mode") is { } mode && Enum.TryParse<SessionStateMode>(mode, true, out var m) && Enum.IsDefined(m)) config.Mode = m;
      // Only mode="Custom" is read further; the other modes stay with the adapters, as they are.
      if (config.Mode != SessionStateMode.Custom) return config;

      try {
        config.CustomProvider = A("customProvider") ?? string.Empty;
        config.CookieName = A("cookieName") ?? config.CookieName;
        config.SessionIDManagerType = A("sessionIDManagerType") ?? string.Empty;
        if (A("cookieless") is { } cookieless) config.Cookieless = ConvertToCookieMode(cookieless);
        if (A("cookieSameSite") is { } sameSite) config.CookieSameSite = Enum.Parse<SameSiteMode>(sameSite, true);
        if (A("regenerateExpiredSessionId") is { } regenerate) config.RegenerateExpiredSessionId = bool.Parse(regenerate);
        if (A("timeout") is { } timeout) {
          config.TimeoutMinutes = string.Equals(timeout.Trim(), "Infinite", StringComparison.Ordinal) ? int.MaxValue : int.Parse(timeout, CultureInfo.InvariantCulture);
          if (config.TimeoutMinutes < 1) throw new ConfigurationErrorsException("The value for the property 'timeout' is not valid. The error is: The time span value must be positive.");
        }
      }
      catch (Exception e) when (e is FormatException or ArgumentException or OverflowException) {
        throw new ConfigurationErrorsException(e.Message, e, file, 0);
      }

      foreach (var child in element.Element("providers")?.Elements() ?? Enumerable.Empty<XElement>()) {
        var name = (string)child.Attribute("name");
        switch (child.Name.LocalName) {
          case "clear": config.Providers.Clear(); break;
          case "remove": if (name != null) config.Providers.Remove(name); break;
          case "add":
            if (name == null) throw new ConfigurationErrorsException("The attribute 'name' is missing in a <sessionState><providers><add> element.", file, 0);
            var settings = new ProviderSettings(name, (string)child.Attribute("type"));
            foreach (var a in child.Attributes()) {
              if (a.IsNamespaceDeclaration || a.Name.LocalName is "name" or "type") continue;
              settings.Parameters[a.Name.LocalName] = a.Value;
            }
            config.Providers[name] = settings;
            break;
        }
      }
      return config;
    }

    // 4.8's SessionStateSection.ConvertToCookieMode: "true" and "false" as well as the HttpCookieMode names.
    static HttpCookieMode ConvertToCookieMode(string s) {
      if (s == "true") return HttpCookieMode.UseUri;
      if (s == "false") return HttpCookieMode.UseCookies;
      if (Enum.TryParse<HttpCookieMode>(s, false, out var mode) && Enum.IsDefined(mode)) return mode;
      throw new ConfigurationErrorsException($"The value for the property 'cookieless' is not valid: '{s}'.");
    }
  }
}
