// HttpSessionState members from System.Web 4.8 that the adapters did not have, found by the member-level contract diff.
#nullable disable
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace System.Web.SessionState;

public partial class HttpSessionState
{
    // 4.8 stores items in insertion order; an index refers to that order.
    public object this[int index]
    {
        get => _container is { } c ? c[index] : State[KeyAt(index)];
        set
        {
            if (_container is { } c)
            {
                c[index] = value;
            }
            else
            {
                State[KeyAt(index)] = value;
            }
        }
    }

    public void RemoveAt(int index)
    {
        if (_container is { } c)
        {
            c.RemoveAt(index);
        }
        else
        {
            State.Remove(KeyAt(index));
        }
    }

    private string KeyAt(int index)
    {
        var key = State.Keys.ElementAtOrDefault(index);
        return key ?? throw new ArgumentOutOfRangeException(nameof(index));
    }

    public HttpSessionState Contents => this;

    public NameObjectCollectionBase.KeysCollection Keys => _container is { } c ? c.Keys : new KeyList(State.Keys).Keys;

    // KeysCollection has no public constructor; a small NameObjectCollectionBase holding the names provides one.
    private sealed class KeyList : NameObjectCollectionBase
    {
        public KeyList(System.Collections.Generic.IEnumerable<string> keys)
        {
            foreach (var key in keys)
            {
                BaseAdd(key, null);
            }

            IsReadOnly = true;
        }
    }

    public HttpStaticObjectsCollection StaticObjects => _container is { } c ? c.StaticObjects : _staticObjects;

    private readonly HttpStaticObjectsCollection _staticObjects = new HttpStaticObjectsCollection();

    // 4.8: the code page and LCID read and set the current response encoding and thread culture.
    public int CodePage
    {
        get => _container is { } c ? c.CodePage : HttpContext.Current?.Response.ContentEncoding.CodePage ?? System.Text.Encoding.UTF8.CodePage;
        set
        {
            if (_container is { } c)
            {
                c.CodePage = value;
            }
            else if (HttpContext.Current is { } context)
            {
                context.Response.ContentEncoding = System.Text.Encoding.GetEncoding(value);
            }
        }
    }

    public int LCID
    {
        get => _container is { } c ? c.LCID : Thread.CurrentThread.CurrentCulture.LCID;
        set
        {
            if (_container is { } c)
            {
                c.LCID = value;
            }
            else
            {
                Thread.CurrentThread.CurrentCulture = CultureInfo.ReadOnly(new CultureInfo(value));
            }
        }
    }

    public HttpCookieMode CookieMode => _container is { } c ? c.CookieMode : HttpCookieMode.UseCookies;

    public bool IsCookieless => _container is { } c && c.IsCookieless;
}
