// System.Web 4.8's session state extensibility types that HttpSessionState and HttpContext.Session need: IHttpSessionState
// (what HttpSessionState wraps when a session state module, such as System.Web's SessionStateModule in mode="Custom", supplies the
// session), ISessionStateItemCollection and HttpSessionStateContainer. They live here, beside HttpSessionState, and System.Web
// forwards them. Ported from the reference source (State/SessionState.cs, SessionStateItemCollection.cs, SessionStateContainer.cs).
#nullable disable
using System.Collections;
using System.Collections.Specialized;
using System.Globalization;
using System.Text;
using System.Threading;

namespace System.Web.SessionState;

public interface IHttpSessionState
{
    string SessionID { get; }

    int Timeout { get; set; }

    bool IsNewSession { get; }

    SessionStateMode Mode { get; }

    bool IsCookieless { get; }

    HttpCookieMode CookieMode { get; }

    void Abandon();

    int LCID { get; set; }

    int CodePage { get; set; }

    HttpStaticObjectsCollection StaticObjects { get; }

    object this[string name] { get; set; }

    object this[int index] { get; set; }

    void Add(string name, object value);

    void Remove(string name);

    void RemoveAt(int index);

    void Clear();

    void RemoveAll();

    int Count { get; }

    NameObjectCollectionBase.KeysCollection Keys { get; }

    IEnumerator GetEnumerator();

    void CopyTo(Array array, int index);

    object SyncRoot { get; }

    bool IsReadOnly { get; }

    bool IsSynchronized { get; }
}

public interface ISessionStateItemCollection : ICollection
{
    object this[string name] { get; set; }

    object this[int index] { get; set; }

    void Remove(string name);

    void RemoveAt(int index);

    void Clear();

    NameObjectCollectionBase.KeysCollection Keys { get; }

    bool Dirty { get; set; }
}

public class HttpSessionStateContainer : IHttpSessionState
{
    // 4.8's SessionStateModule.MAX_CACHE_BASED_TIMEOUT_MINUTES.
    internal const int MaxCacheBasedTimeoutMinutes = 365 * 24 * 60;

    private readonly string _id;
    private readonly ISessionStateItemCollection _sessionItems;
    private readonly HttpStaticObjectsCollection _staticObjects;
    private int _timeout;
    private readonly bool _newSession;
    private readonly HttpCookieMode _cookieMode;
    private readonly SessionStateMode _mode;
    private bool _abandon;
    private readonly bool _isReadonly;

    public HttpSessionStateContainer(
        string id,
        ISessionStateItemCollection sessionItems,
        HttpStaticObjectsCollection staticObjects,
        int timeout,
        bool newSession,
        HttpCookieMode cookieMode,
        SessionStateMode mode,
        bool isReadonly)
    {
        ArgumentNullException.ThrowIfNull(id);
        _id = id;
        _sessionItems = sessionItems;
        _staticObjects = staticObjects;
        _timeout = timeout;
        _newSession = newSession;
        _cookieMode = cookieMode;
        _mode = mode;
        _isReadonly = isReadonly;
    }

    public string SessionID => _id;

    public int Timeout
    {
        get => _timeout;
        set
        {
            if (value <= 0)
            {
                throw new ArgumentException("The argument to SetTimeout must be greater than 0.");
            }

            if (value > MaxCacheBasedTimeoutMinutes && (Mode == SessionStateMode.InProc || Mode == SessionStateMode.StateServer))
            {
                throw new ArgumentException("For InProc and StateServer modes, the session timeout value cannot be larger than one year.");
            }

            _timeout = value;
        }
    }

    public bool IsNewSession => _newSession;

    public SessionStateMode Mode => _mode;

    // 4.8 asks the module when it built the container; a container built by other code reports its cookie mode.
    public bool IsCookieless => CookieMode == HttpCookieMode.UseUri;

    public HttpCookieMode CookieMode => _cookieMode;

    public void Abandon() => _abandon = true;

    public int LCID
    {
        get => Thread.CurrentThread.CurrentCulture.LCID;
        set => Thread.CurrentThread.CurrentCulture = CultureInfo.ReadOnly(new CultureInfo(value));
    }

    public int CodePage
    {
        get => HttpContext.Current is { } context ? context.Response.ContentEncoding.CodePage : Encoding.Default.CodePage;
        set
        {
            if (HttpContext.Current is { } context)
            {
                context.Response.ContentEncoding = Encoding.GetEncoding(value);
            }
        }
    }

    public bool IsAbandoned => _abandon;

    public HttpStaticObjectsCollection StaticObjects => _staticObjects;

    public object this[string name]
    {
        get => _sessionItems[name];
        set => _sessionItems[name] = value;
    }

    public object this[int index]
    {
        get => _sessionItems[index];
        set => _sessionItems[index] = value;
    }

    public void Add(string name, object value) => _sessionItems[name] = value;

    public void Remove(string name) => _sessionItems.Remove(name);

    public void RemoveAt(int index) => _sessionItems.RemoveAt(index);

    public void Clear() => _sessionItems.Clear();

    public void RemoveAll() => Clear();

    public int Count => _sessionItems.Count;

    public NameObjectCollectionBase.KeysCollection Keys => _sessionItems.Keys;

    public IEnumerator GetEnumerator() => _sessionItems.GetEnumerator();

    public void CopyTo(Array array, int index)
    {
        for (var e = GetEnumerator(); e.MoveNext();)
        {
            array.SetValue(e.Current, index++);
        }
    }

    public object SyncRoot => this;

    public bool IsReadOnly => _isReadonly;

    public bool IsSynchronized => false;
}
