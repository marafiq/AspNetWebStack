// The two directions between the adapters' session (ISessionState, behind ISessionStateFeature) and 4.8's IHttpSessionState, so
// one HttpSessionState class serves both: the adapters' own session (InProc and the rest), and a session that a session state
// module attaches with SessionStateUtility.AddHttpSessionStateToContext (System.Web's SessionStateModule in mode="Custom").
#nullable disable
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SystemWebAdapters.SessionState;

namespace System.Web.SessionState;

public partial class HttpSessionState
{
    // ISessionState over a container, for adapters code that reads HttpSessionState.State (SessionEventsMiddleware and the like).
    private sealed class ContainerSessionState(IHttpSessionState container) : ISessionState
    {
        public string SessionID => container.SessionID;

        public bool IsReadOnly => container.IsReadOnly;

        public int Timeout
        {
            get => container.Timeout;
            set => container.Timeout = value;
        }

        public bool IsNewSession => container.IsNewSession;

        public int Count => container.Count;

        public bool IsSynchronized => container.IsSynchronized;

        public object SyncRoot => container.SyncRoot;

        public bool IsAbandoned
        {
            get => container is HttpSessionStateContainer c && c.IsAbandoned;
            set
            {
                if (value)
                {
                    container.Abandon();
                }
            }
        }

        public object this[string key]
        {
            get => container[key];
            set => container[key] = value;
        }

        public void Remove(string key) => container.Remove(key);

        public void Clear() => container.Clear();

        public IEnumerable<string> Keys => container.Keys.Cast<string>();

        // The module that attached the container saves it; nothing to commit here.
        public Task CommitAsync(CancellationToken token) => Task.CompletedTask;

        public void Dispose()
        {
        }
    }

    // IHttpSessionState over the adapters' session, for SessionStateUtility.GetHttpSessionStateFromContext.
    private sealed class FeatureSessionContainer(HttpSessionState session) : IHttpSessionState
    {
        public string SessionID => session.SessionID;

        public int Timeout
        {
            get => session.Timeout;
            set => session.Timeout = value;
        }

        public bool IsNewSession => session.IsNewSession;

        public SessionStateMode Mode => session.Mode;

        public bool IsCookieless => session.IsCookieless;

        public HttpCookieMode CookieMode => session.CookieMode;

        public void Abandon() => session.Abandon();

        public int LCID
        {
            get => session.LCID;
            set => session.LCID = value;
        }

        public int CodePage
        {
            get => session.CodePage;
            set => session.CodePage = value;
        }

        public HttpStaticObjectsCollection StaticObjects => session.StaticObjects;

        public object this[string name]
        {
            get => session[name];
            set => session[name] = value;
        }

        public object this[int index]
        {
            get => session[index];
            set => session[index] = value;
        }

        public void Add(string name, object value) => session.Add(name, value);

        public void Remove(string name) => session.Remove(name);

        public void RemoveAt(int index) => session.RemoveAt(index);

        public void Clear() => session.Clear();

        public void RemoveAll() => session.RemoveAll();

        public int Count => session.Count;

        public NameObjectCollectionBase.KeysCollection Keys => session.Keys;

        public IEnumerator GetEnumerator() => session.GetEnumerator();

        public void CopyTo(Array array, int index) => session.CopyTo(array, index);

        public object SyncRoot => session.SyncRoot;

        public bool IsReadOnly => session.IsReadOnly;

        public bool IsSynchronized => session.IsSynchronized;
    }
}

// What System.Web's SessionStateModule tells the adapters, and the context key 4.8 keeps the session under.
internal static class SessionStateHooks
{
    // 4.8's SessionStateUtility.SESSION_KEY: HttpContext.Items holds the HttpSessionState a module attached.
    internal const string SessionKey = "AspSession";

    // Set when SessionStateModule runs in mode="Custom": it owns the session, so the adapters' session loading stands aside.
    internal static volatile bool ModuleOwnsSession;

    // System.Web hands over <sessionState cookieName timeout> for the InProc session.
    internal static Func<(string CookieName, int Timeout)>? InProcSettings;
}
