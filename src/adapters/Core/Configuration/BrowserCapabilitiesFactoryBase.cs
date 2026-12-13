// Ported from the .NET Framework 4.8 reference source (System.Web/Configuration/BrowserCapabilitiesFactoryBase.cs).
// Base class of the factory that 4.8 compiled from the .browser files; BrowserCapabilitiesFactory derives from it.
// Dropped: CompareFilters (used only by the .browser file compiler and the control adapters' filter resolution, neither ported).
#nullable disable

using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Text;

namespace System.Web.Configuration;

public class BrowserCapabilitiesFactoryBase
{
    private IDictionary _matchedHeaders;
    private IDictionary _browserElements;
    private readonly object _lock = new object();

    public BrowserCapabilitiesFactoryBase()
    {
    }

    [EditorBrowsable(EditorBrowsableState.Advanced)]
    protected IDictionary BrowserElements
    {
        get
        {
            if (_browserElements == null)
                lock (_lock)
                {
                    if (_browserElements == null)
                    {
                        Hashtable browserElements = Hashtable.Synchronized(new Hashtable(StringComparer.OrdinalIgnoreCase));
                        PopulateBrowserElements(browserElements);
                        _browserElements = browserElements;
                    }
                }

            return _browserElements;
        }
    }

    [EditorBrowsable(EditorBrowsableState.Advanced)]
    protected virtual void PopulateBrowserElements(IDictionary dictionary)
    {
    }

    internal IDictionary InternalGetMatchedHeaders() => MatchedHeaders;

    internal IDictionary InternalGetBrowserElements() => BrowserElements;

    [EditorBrowsable(EditorBrowsableState.Advanced)]
    protected IDictionary MatchedHeaders
    {
        get
        {
            if (_matchedHeaders == null)
                lock (_lock)
                {
                    if (_matchedHeaders == null)
                    {
                        Hashtable matchedHeaders = Hashtable.Synchronized(new Hashtable(24, StringComparer.OrdinalIgnoreCase));
                        PopulateMatchedHeaders(matchedHeaders);
                        _matchedHeaders = matchedHeaders;
                    }
                }

            return _matchedHeaders;
        }
    }

    [EditorBrowsable(EditorBrowsableState.Advanced)]
    protected virtual void PopulateMatchedHeaders(IDictionary dictionary)
    {
    }

    public virtual void ConfigureBrowserCapabilities(NameValueCollection headers, HttpBrowserCapabilities browserCaps)
    {
    }

    public virtual void ConfigureCustomCapabilities(NameValueCollection headers, HttpBrowserCapabilities browserCaps)
    {
    }

    internal static string GetBrowserCapKey(IDictionary headers, HttpRequest request)
    {
        StringBuilder sb = new StringBuilder();
        foreach (string key in headers.Keys)
        {
            if (key.Length == 0)
            {
                sb.Append(HttpCapabilitiesDefaultProvider.GetUserAgent(request));
            }
            else
            {
                sb.Append(request.Headers[key]);
            }

            sb.Append('\n');
        }

        return sb.ToString();
    }

    internal HttpBrowserCapabilities GetHttpBrowserCapabilities(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        NameValueCollection headers = request.Headers;
        HttpBrowserCapabilities browserCaps = new HttpBrowserCapabilities();
        Hashtable values = new Hashtable(180, StringComparer.OrdinalIgnoreCase);
        values[string.Empty] = HttpCapabilitiesDefaultProvider.GetUserAgent(request);
        browserCaps.Capabilities = values;
        ConfigureBrowserCapabilities(headers, browserCaps);
        ConfigureCustomCapabilities(headers, browserCaps);

        return browserCaps;
    }

    protected bool IsBrowserUnknown(HttpCapabilitiesBase browserCaps)
    {
        if (browserCaps.Browsers == null || browserCaps.Browsers.Count <= 1)
        {
            return true;
        }

        return false;
    }
}
