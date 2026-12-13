// The HttpCapabilitiesBase members that compute rather than read one key, ported from the 4.8 reference source.
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace System.Web.Configuration;

public partial class HttpCapabilitiesBase
{
    private static readonly object _staticLock = new();
    private ArrayList? _browsers;
    private bool _useOptimizedCacheKey = true;

    public static HttpCapabilitiesBase? GetConfigCapabilities(string configKey, HttpRequest request) => request?.Browser;

    public bool UseOptimizedCacheKey => _useOptimizedCacheKey;

    public void DisableOptimizedCacheKey() => _useOptimizedCacheKey = false;

    protected virtual void Init() { }

    public IDictionary Adapters { get; } = new Hashtable(StringComparer.OrdinalIgnoreCase);

    public string? HtmlTextWriter { get => Capability["htmlTextWriter"]; set => Capabilities["htmlTextWriter"] = value; }

    public string Id => _browsers is { Count: > 0 } ? (string)_browsers[_browsers.Count - 1]! : "default";

    public ArrayList Browsers => _browsers ??= new ArrayList();

    public bool IsBrowser(string browserName)
    {
        if (string.IsNullOrEmpty(browserName)) return false;
        if (string.Equals(browserName, Browser, StringComparison.OrdinalIgnoreCase)) return true;
        if (_browsers == null) return false;
        foreach (string b in _browsers) if (string.Equals(browserName, b, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    public void AddBrowser(string browserName)
    {
        lock (_staticLock) (_browsers ??= new ArrayList(6)).Add(browserName.ToLower(CultureInfo.InvariantCulture));
    }

    public Version[] GetClrVersions()
    {
        var ua = _context.Request.Headers.UserAgent.ToString();
        var list = new System.Collections.Generic.List<Version>();
        foreach (Match m in Regex.Matches(ua, @"\.NET CLR (?'clrVersion'[0-9\.]*)"))
            if (global::System.Version.TryParse(m.Groups["clrVersion"].Value, out var v) && v.Major > 0) list.Add(v);
        list.Sort();
        return list.ToArray();
    }

    public Version? ClrVersion { get { var v = GetClrVersions(); return v.Length > 0 ? v[^1] : null; } }

    public virtual int DefaultSubmitButtonLimit => Capability["defaultSubmitButtonLimit"] is { } s ? Convert.ToInt32(s, CultureInfo.InvariantCulture) : 1;

    public virtual double GatewayMinorVersion => Capability["gatewayMinorVersion"] is { } s ? double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture) : 0;

    public virtual bool IsColor => Capability["isColor"] is { } s ? bool.Parse(s) : false;

    public string? MinorVersionString => Capability["minorversion"];

    public virtual string? RequiredMetaTagNameValue => Capability["requiredMetaTagNameValue"];

    public virtual bool SupportsBold => GetBooleanDefault("supportsBold", true);

    public virtual bool SupportsItalic => GetBooleanDefault("supportsItalic", true);

    private int Int(string key) => Convert.ToInt32(Capability[key], CultureInfo.InvariantCulture);

    public virtual int ScreenCharactersWidth => Capability["screenCharactersWidth"] != null ? Int("screenCharactersWidth")
        : Size("screenPixelsWidth", "characterWidth", "defaultScreenPixelsWidth", "defaultCharacterWidth", "defaultScreenCharactersWidth", 640, 8, divide: true);

    public virtual int ScreenCharactersHeight => Capability["screenCharactersHeight"] != null ? Int("screenCharactersHeight")
        : Size("screenPixelsHeight", "characterHeight", "defaultScreenPixelsHeight", "defaultCharacterHeight", "defaultScreenCharactersHeight", 480, 12, divide: true);

    public virtual int ScreenPixelsWidth => Capability["screenPixelsWidth"] != null ? Int("screenPixelsWidth")
        : Size("screenCharactersWidth", "characterWidth", "defaultScreenCharactersWidth", "defaultCharacterWidth", "defaultScreenPixelsWidth", 80, 8, divide: false);

    public virtual int ScreenPixelsHeight => Capability["screenPixelsHeight"] != null ? Int("screenPixelsHeight")
        : Size("screenCharactersHeight", "characterHeight", "defaultScreenCharactersHeight", "defaultCharacterHeight", "defaultScreenPixelsHeight", 40, 12, divide: false);

    // The 4.8 fallback chain: measured size and character size, either measured or the configured defaults.
    private int Size(string size, string unit, string defaultSize, string defaultUnit, string direct, int sizeToUse, int unitToUse, bool divide)
    {
        if (Capability[size] != null && Capability[unit] != null) { sizeToUse = Int(size); unitToUse = Int(unit); }
        else if (Capability[size] != null) { sizeToUse = Int(size); unitToUse = Capability[defaultUnit] != null ? Int(defaultUnit) : unitToUse; }
        else if (Capability[unit] != null) { sizeToUse = Capability[defaultSize] != null ? Int(defaultSize) : sizeToUse; unitToUse = Int(unit); }
        else if (Capability[direct] != null) { sizeToUse = Int(direct); unitToUse = 1; }
        return divide ? sizeToUse / unitToUse : sizeToUse * unitToUse;
    }

    // 4.8: the writer type named by the "tagwriter" capability; HtmlTextWriter lives in System.Web.
    private Type _tagWriter;
    private bool _haveTagWriter;

    public Type TagWriter
    {
        get
        {
            if (!_haveTagWriter)
            {
                var name = this["tagwriter"];
                _tagWriter = string.IsNullOrEmpty(name) ? null
                    : name == "System.Web.UI.HtmlTextWriter" ? global::System.Type.GetType("System.Web.UI.HtmlTextWriter, System.Web", throwOnError: true)
                    : global::System.Type.GetType(name, throwOnError: true);
                _haveTagWriter = true;
            }

            return _tagWriter;
        }
    }

    // 4.8 implements these explicitly for IFilterResolutionService (a Web Forms interface): a filter is a browser name,
    // and the more specific of two matching browser filters wins.
    internal bool EvaluateFilterCore(string filterName) => IsBrowser(filterName);

    internal int CompareFiltersCore(string filter1, string filter2)
    {
        var b1 = !string.IsNullOrEmpty(filter1) && IsBrowser(filter1);
        var b2 = !string.IsNullOrEmpty(filter2) && IsBrowser(filter2);
        if (!b1 && !b2) return 0;
        if (b1 && !b2) return 1;
        if (!b1 && b2) return -1;
        var list = Browsers;
        return list.IndexOf(filter1).CompareTo(list.IndexOf(filter2));
    }
}
