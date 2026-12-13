// 4.8's session state store provider contract and the small session state types around it, as the reference source has them
// (State/ISessionStateStore.cs, IPartialSessionState.cs, ISessionStateModule.cs, StateRuntime.cs). StateRuntime is the ASP.NET
// State Service's (aspnet_state.exe) COM entry point; .NET 10 has no state service to host it, so it only refuses requests.
using System.Collections.Generic;
using System.Configuration.Provider;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace System.Web.SessionState {
  [Flags]
  public enum SessionStateActions {
    None = 0x00000000,
    InitializeItem = 0x00000001,
  }

  public delegate void SessionStateItemExpireCallback(string id, SessionStateStoreData item);

  public abstract class SessionStateStoreProviderBase : ProviderBase {
    public abstract void Dispose();

    // Called with null to stop the callbacks. Returns whether the store calls back when an item expires (Session_End).
    public abstract bool SetItemExpireCallback(SessionStateItemExpireCallback expireCallback);

    public abstract void InitializeRequest(HttpContext context);

    public abstract SessionStateStoreData GetItem(HttpContext context, string id, out bool locked, out TimeSpan lockAge, out object lockId, out SessionStateActions actions);

    public abstract SessionStateStoreData GetItemExclusive(HttpContext context, string id, out bool locked, out TimeSpan lockAge, out object lockId, out SessionStateActions actions);

    public abstract void ReleaseItemExclusive(HttpContext context, string id, object lockId);

    public abstract void SetAndReleaseItemExclusive(HttpContext context, string id, SessionStateStoreData item, object lockId, bool newItem);

    public abstract void RemoveItem(HttpContext context, string id, object lockId, SessionStateStoreData item);

    public abstract void ResetItemTimeout(HttpContext context, string id);

    public abstract SessionStateStoreData CreateNewStoreData(HttpContext context, int timeout);

    public abstract void CreateUninitializedItem(HttpContext context, string id, int timeout);

    public abstract void EndRequest(HttpContext context);
  }

  public class SessionStateStoreData {
    readonly ISessionStateItemCollection _sessionItems;
    readonly HttpStaticObjectsCollection _staticObjects;
    int _timeout;

    public SessionStateStoreData(ISessionStateItemCollection sessionItems, HttpStaticObjectsCollection staticObjects, int timeout) {
      _sessionItems = sessionItems;
      _staticObjects = staticObjects;
      _timeout = timeout;
    }

    public virtual ISessionStateItemCollection Items => _sessionItems;

    public virtual HttpStaticObjectsCollection StaticObjects => _staticObjects;

    public virtual int Timeout {
      get => _timeout;
      set => _timeout = value;
    }
  }

  // Marker for handlers that use granular session state (4.8 reads it only in its own InProc store; so does nobody here).
  public interface IPartialSessionState {
    IList<string> PartialSessionStateKeys { get; }
  }

  public interface ISessionStateModule : IHttpModule {
    void ReleaseSessionState(HttpContext context);

    Task ReleaseSessionStateAsync(HttpContext context);
  }

  [ComImport, Guid("7297744b-e188-40bf-b7e9-56698d25cf44"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
  public interface IStateRuntime {
    void StopProcessing();

    void ProcessRequest(
      [In, MarshalAs(UnmanagedType.SysInt)] IntPtr tracker,
      [In, MarshalAs(UnmanagedType.I4)] int verb,
      [In, MarshalAs(UnmanagedType.LPWStr)] string uri,
      [In, MarshalAs(UnmanagedType.I4)] int exclusive,
      [In, MarshalAs(UnmanagedType.I4)] int timeout,
      [In, MarshalAs(UnmanagedType.I4)] int lockCookieExists,
      [In, MarshalAs(UnmanagedType.I4)] int lockCookie,
      [In, MarshalAs(UnmanagedType.I4)] int contentLength,
      [In, MarshalAs(UnmanagedType.SysInt)] IntPtr content);

    void ProcessRequest(
      [In, MarshalAs(UnmanagedType.SysInt)] IntPtr tracker,
      [In, MarshalAs(UnmanagedType.I4)] int verb,
      [In, MarshalAs(UnmanagedType.LPWStr)] string uri,
      [In, MarshalAs(UnmanagedType.I4)] int exclusive,
      [In, MarshalAs(UnmanagedType.I4)] int extraFlags,
      [In, MarshalAs(UnmanagedType.I4)] int timeout,
      [In, MarshalAs(UnmanagedType.I4)] int lockCookieExists,
      [In, MarshalAs(UnmanagedType.I4)] int lockCookie,
      [In, MarshalAs(UnmanagedType.I4)] int contentLength,
      [In, MarshalAs(UnmanagedType.SysInt)] IntPtr content);
  }

  public sealed class StateRuntime : IStateRuntime {
    const string NotSupported = "The ASP.NET State Service (StateServer session state) is not available on .NET 10. Use mode=\"Custom\" with a session state store provider.";

    public StateRuntime() { }

    public void StopProcessing() { }

    public void ProcessRequest(IntPtr tracker, int verb, string uri, int exclusive, int timeout, int lockCookieExists, int lockCookie, int contentLength, IntPtr content)
      => ProcessRequest(tracker, verb, uri, exclusive, 0, timeout, lockCookieExists, lockCookie, contentLength, content);

    public void ProcessRequest(IntPtr tracker, int verb, string uri, int exclusive, int extraFlags, int timeout, int lockCookieExists, int lockCookie, int contentLength, IntPtr content)
      => throw new PlatformNotSupportedException(NotSupported);
  }
}
