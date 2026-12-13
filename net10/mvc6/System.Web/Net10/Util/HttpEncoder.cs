// 4.8's System.Web.Util.HttpEncoder (System.Web/Util/HttpEncoder.cs), ported: the extensibility point for HTML, attribute, URL,
// header and JavaScript encoding, with HttpEncoder.Current taken from <httpRuntime encoderType="..."> (default HttpEncoder) and
// HttpEncoder.Default. Also 4.8's internal UriUtil path splitting and HttpEncoderUtility, which it and AntiXssEncoder use.
// System.Web.HttpUtility is .NET's own class (System.Web.HttpUtility.dll, forwarded), which does not consult
// HttpEncoder.Current; HttpServerUtility's encoding methods do (see HttpEncoderHooks). The internal decode and URL-token
// helpers 4.8 kept here for HttpUtility are left out, as is the HttpWriter fast path and HttpContext.DisableCustomHttpEncoder
// (4.8 set that only while rendering its own error pages).
#nullable disable
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Web.Compilation;
using System.Web.Hosting;
using System.Xml.Linq;

namespace System.Web.Util {
  public class HttpEncoder {
    static HttpEncoder _customEncoder;
    readonly bool _isDefaultEncoder;
    static readonly Lazy<HttpEncoder> _customEncoderResolver = new Lazy<HttpEncoder>(GetCustomEncoderFromConfig);
    static readonly HttpEncoder _defaultEncoder = new HttpEncoder();

    static readonly string[] _headerEncodingTable = new string[] {
      "%00", "%01", "%02", "%03", "%04", "%05", "%06", "%07",
      "%08", "%09", "%0a", "%0b", "%0c", "%0d", "%0e", "%0f",
      "%10", "%11", "%12", "%13", "%14", "%15", "%16", "%17",
      "%18", "%19", "%1a", "%1b", "%1c", "%1d", "%1e", "%1f"
    };

    public HttpEncoder() {
      _isDefaultEncoder = GetType() == typeof(HttpEncoder);
    }

    public static HttpEncoder Current {
      get {
        if (_customEncoder == null) _customEncoder = _customEncoderResolver.Value;
        return _customEncoder;
      }
      set {
        if (value == null) throw new ArgumentNullException(nameof(value));
        _customEncoder = value;
      }
    }

    public static HttpEncoder Default => _defaultEncoder;

    // <appSettings> aspnet:JavaScriptDoNotEncodeAmpersand (4.8's AppSettings.JavaScriptDoNotEncodeAmpersand).
    static readonly Lazy<bool> _javaScriptDoNotEncodeAmpersand = new(() => {
      try { return bool.TryParse(System.Web.Configuration.WebConfigurationManager.AppSettings?["aspnet:JavaScriptDoNotEncodeAmpersand"], out var v) && v; }
      catch { return false; }
    });

    internal virtual bool JavaScriptEncodeAmpersand => !_javaScriptDoNotEncodeAmpersand.Value;

    static void AppendCharAsUnicodeJavaScript(StringBuilder builder, char c) {
      builder.Append("\\u");
      builder.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
    }

    bool CharRequiresJavaScriptEncoding(char c) {
      return c < 0x20 // control chars always have to be encoded
          || c == '\"' // chars which must be encoded per JSON spec
          || c == '\\'
          || c == '\'' // HTML-sensitive chars encoded for safety
          || c == '<'
          || c == '>'
          || (c == '&' && JavaScriptEncodeAmpersand) // Bug Dev11 #133237. Encode '&' to provide additional security for people who incorrectly call the encoding methods (unless turned off by backcompat switch)
          || c == '\u0085' // newline chars (see Unicode 6.2, Table 5-1 [http://www.unicode.org/versions/Unicode6.2.0/ch05.pdf]) have to be encoded (DevDiv #663531)
          || c == '\u2028'
          || c == '\u2029';
    }

    // <httpRuntime encoderType="..."> from the application's root web.config (4.8's default is System.Web.Util.HttpEncoder).
    internal static string EncoderTypeFromConfig() {
      var root = HostingEnvironment.ApplicationPhysicalPath;
      if (root == null) return null;
      var file = Path.Combine(root, "Web.config");
      if (!File.Exists(file)) file = Path.Combine(root, "web.config");
      if (!File.Exists(file)) return null;
      var runtime = XDocument.Load(file).Root?.Element("system.web")?.Element("httpRuntime");
      return ((string)runtime?.Attribute("encoderType"))?.Trim();
    }

    static HttpEncoder GetCustomEncoderFromConfig() {
      string encoderTypeName = EncoderTypeFromConfig();
      if (string.IsNullOrEmpty(encoderTypeName)) return _defaultEncoder;
      Type encoderType;
      try {
        encoderType = BuildManager.GetType(encoderTypeName, true);
      }
      catch (Exception e) {
        throw new System.Configuration.ConfigurationErrorsException(e.Message, e);
      }
      if (encoderType == typeof(HttpEncoder)) return _defaultEncoder;
      if (!typeof(HttpEncoder).IsAssignableFrom(encoderType))
        throw new System.Configuration.ConfigurationErrorsException(string.Format(CultureInfo.CurrentCulture,
          "'{0}' is not allowed here because it does not extend class '{1}'.", encoderType.FullName, typeof(HttpEncoder).FullName));
      return (HttpEncoder)(HttpRuntime.WebObjectActivator?.GetService(encoderType) ?? Activator.CreateInstance(encoderType));
    }

    static string HeaderEncodeInternal(string value) {
      string sanitizedHeader = value;
      if (HeaderValueNeedsEncoding(value)) {
        // DevDiv Bugs 146028
        // Denial Of Service scenarios involving
        // control characters are possible.
        // We are encoding the following characters:
        // - All CTL characters except HT (horizontal tab)
        // - DEL character (\x7f)
        var sb = new StringBuilder();
        foreach (char c in value) {
          if (c < 32 && c != 9) sb.Append(_headerEncodingTable[c]);
          else if (c == 127) sb.Append("%7f");
          else sb.Append(c);
        }
        sanitizedHeader = sb.ToString();
      }
      return sanitizedHeader;
    }

    protected internal virtual void HeaderNameValueEncode(string headerName, string headerValue, out string encodedHeaderName, out string encodedHeaderValue) {
      encodedHeaderName = string.IsNullOrEmpty(headerName) ? headerName : HeaderEncodeInternal(headerName);
      encodedHeaderValue = string.IsNullOrEmpty(headerValue) ? headerValue : HeaderEncodeInternal(headerValue);
    }

    // Returns true if the string contains a control character (other than horizontal tab) or the DEL character.
    static bool HeaderValueNeedsEncoding(string value) {
      foreach (char c in value) {
        if ((c < 32 && c != 9) || c == 127) return true;
      }
      return false;
    }

    internal string HtmlAttributeEncode(string value) {
      if (string.IsNullOrEmpty(value)) return value;
      if (_isDefaultEncoder) {
        // Don't create string writer if we don't have nothing to encode
        int pos = IndexOfHtmlAttributeEncodingChars(value, 0);
        if (pos == -1) return value;
      }
      var writer = new StringWriter(CultureInfo.InvariantCulture);
      HtmlAttributeEncode(value, writer);
      return writer.ToString();
    }

    protected internal virtual void HtmlAttributeEncode(string value, TextWriter output) {
      if (value == null) return;
      if (output == null) throw new ArgumentNullException(nameof(output));
      HtmlAttributeEncodeInternal(value, output);
    }

    static void HtmlAttributeEncodeInternal(string s, TextWriter output) {
      int index = IndexOfHtmlAttributeEncodingChars(s, 0);
      if (index == -1) {
        output.Write(s);
        return;
      }
      output.Write(s.AsSpan(0, index));
      for (int i = index; i < s.Length; i++) {
        char ch = s[i];
        switch (ch) {
          case '<': output.Write("&lt;"); break;
          case '"': output.Write("&quot;"); break;
          case '\'': output.Write("&#39;"); break;
          case '&': output.Write("&amp;"); break;
          default: output.Write(ch); break;
        }
      }
    }

    internal string HtmlDecode(string value) {
      if (string.IsNullOrEmpty(value)) return value;
      if (_isDefaultEncoder) return WebUtility.HtmlDecode(value);
      var writer = new StringWriter(CultureInfo.InvariantCulture);
      HtmlDecode(value, writer);
      return writer.ToString();
    }

    protected internal virtual void HtmlDecode(string value, TextWriter output) {
      WebUtility.HtmlDecode(value, output);
    }

    internal string HtmlEncode(string value) {
      if (string.IsNullOrEmpty(value)) return value;
      if (_isDefaultEncoder) return WebUtility.HtmlEncode(value);
      var writer = new StringWriter(CultureInfo.InvariantCulture);
      HtmlEncode(value, writer);
      return writer.ToString();
    }

    protected internal virtual void HtmlEncode(string value, TextWriter output) {
      WebUtility.HtmlEncode(value, output);
    }

    static int IndexOfHtmlAttributeEncodingChars(string s, int startPos) {
      for (int i = startPos; i < s.Length; i++) {
        switch (s[i]) {
          case '<':
          case '"':
          case '\'':
          case '&':
            return i;
        }
      }
      return -1;
    }

    static bool IsNonAsciiByte(byte b) => b >= 0x7F || b < 0x20;

    protected internal virtual string JavaScriptStringEncode(string value) {
      if (string.IsNullOrEmpty(value)) return string.Empty;

      StringBuilder b = null;
      int startIndex = 0;
      int count = 0;
      for (int i = 0; i < value.Length; i++) {
        char c = value[i];

        // Append the unhandled characters (that do not require special treament)
        // to the string builder when special characters are detected.
        if (CharRequiresJavaScriptEncoding(c)) {
          if (b == null) b = new StringBuilder(value.Length + 5);
          if (count > 0) b.Append(value, startIndex, count);
          startIndex = i + 1;
          count = 0;
        }

        switch (c) {
          case '\r': b.Append("\\r"); break;
          case '\t': b.Append("\\t"); break;
          case '\"': b.Append("\\\""); break;
          case '\\': b.Append("\\\\"); break;
          case '\n': b.Append("\\n"); break;
          case '\b': b.Append("\\b"); break;
          case '\f': b.Append("\\f"); break;
          default:
            if (CharRequiresJavaScriptEncoding(c)) AppendCharAsUnicodeJavaScript(b, c);
            else count++;
            break;
        }
      }

      if (b == null) return value;
      if (count > 0) b.Append(value, startIndex, count);
      return b.ToString();
    }

    internal byte[] UrlEncode(byte[] bytes, int offset, int count, bool alwaysCreateNewReturnValue) {
      byte[] encoded = UrlEncode(bytes, offset, count);
      return (alwaysCreateNewReturnValue && encoded != null && encoded == bytes) ? (byte[])encoded.Clone() : encoded;
    }

    protected internal virtual byte[] UrlEncode(byte[] bytes, int offset, int count) {
      if (!ValidateUrlEncodingParameters(bytes, offset, count)) return null;

      int cSpaces = 0;
      int cUnsafe = 0;

      // count them first
      for (int i = 0; i < count; i++) {
        char ch = (char)bytes[offset + i];
        if (ch == ' ') cSpaces++;
        else if (!HttpEncoderUtility.IsUrlSafeChar(ch)) cUnsafe++;
      }

      // nothing to expand?
      if (cSpaces == 0 && cUnsafe == 0) {
        // DevDiv 912606: respect "offset" and "count"
        if (0 == offset && bytes.Length == count) return bytes;
        var subarray = new byte[count];
        Buffer.BlockCopy(bytes, offset, subarray, 0, count);
        return subarray;
      }

      // expand not 'safe' characters into %XX, spaces to +s
      byte[] expandedBytes = new byte[count + cUnsafe * 2];
      int pos = 0;
      for (int i = 0; i < count; i++) {
        byte b = bytes[offset + i];
        char ch = (char)b;
        if (HttpEncoderUtility.IsUrlSafeChar(ch)) {
          expandedBytes[pos++] = b;
        }
        else if (ch == ' ') {
          expandedBytes[pos++] = (byte)'+';
        }
        else {
          expandedBytes[pos++] = (byte)'%';
          expandedBytes[pos++] = (byte)HttpEncoderUtility.IntToHex((b >> 4) & 0xf);
          expandedBytes[pos++] = (byte)HttpEncoderUtility.IntToHex(b & 0x0f);
        }
      }
      return expandedBytes;
    }

    // Helper to encode the non-ASCII url characters only
    internal string UrlEncodeNonAscii(string str, Encoding e) {
      if (string.IsNullOrEmpty(str)) return str;
      if (e == null) e = Encoding.UTF8;
      byte[] bytes = e.GetBytes(str);
      byte[] encodedBytes = UrlEncodeNonAscii(bytes, 0, bytes.Length, false /* alwaysCreateNewReturnValue */);
      return Encoding.ASCII.GetString(encodedBytes);
    }

    internal byte[] UrlEncodeNonAscii(byte[] bytes, int offset, int count, bool alwaysCreateNewReturnValue) {
      if (!ValidateUrlEncodingParameters(bytes, offset, count)) return null;

      int cNonAscii = 0;
      // count them first
      for (int i = 0; i < count; i++) {
        if (IsNonAsciiByte(bytes[offset + i])) cNonAscii++;
      }

      // nothing to expand?
      if (!alwaysCreateNewReturnValue && cNonAscii == 0) return bytes;

      // expand not 'safe' characters into %XX, spaces to +s
      byte[] expandedBytes = new byte[count + cNonAscii * 2];
      int pos = 0;
      for (int i = 0; i < count; i++) {
        byte b = bytes[offset + i];
        if (IsNonAsciiByte(b)) {
          expandedBytes[pos++] = (byte)'%';
          expandedBytes[pos++] = (byte)HttpEncoderUtility.IntToHex((b >> 4) & 0xf);
          expandedBytes[pos++] = (byte)HttpEncoderUtility.IntToHex(b & 0x0f);
        }
        else {
          expandedBytes[pos++] = b;
        }
      }
      return expandedBytes;
    }

    // 4.8 targets 4.6 or later here: only the path of an absolute URL is encoded (DevDiv #211105).
    protected internal virtual string UrlPathEncode(string value) {
      if (string.IsNullOrEmpty(value)) return value;

      bool isValidUrl = UriUtil.TrySplitUriForPathEncode(value, out string schemeAndAuthority, out string path, out string queryAndFragment, checkScheme: false);
      if (!isValidUrl) {
        // If the value is not a valid url, we treat it as a relative url.
        // We don't need to extract query string from the url since UrlPathEncode()
        // does not encode query string.
        schemeAndAuthority = null;
        path = value;
        queryAndFragment = null;
      }

      return schemeAndAuthority + UrlPathEncodeImpl(path) + queryAndFragment;
    }

    // This is the original UrlPathEncode(string)
    string UrlPathEncodeImpl(string value) {
      if (string.IsNullOrEmpty(value)) return value;

      // recurse in case there is a query string
      int i = value.IndexOf('?');
      if (i >= 0) return UrlPathEncodeImpl(value.Substring(0, i)) + value.Substring(i);

      // encode DBCS characters and spaces only
      return HttpEncoderUtility.UrlEncodeSpaces(UrlEncodeNonAscii(value, Encoding.UTF8));
    }

    internal static bool ValidateUrlEncodingParameters(byte[] bytes, int offset, int count) {
      if (bytes == null && count == 0) return false;
      if (bytes == null) throw new ArgumentNullException(nameof(bytes));
      if (offset < 0 || offset > bytes.Length) throw new ArgumentOutOfRangeException(nameof(offset));
      if (count < 0 || offset + count > bytes.Length) throw new ArgumentOutOfRangeException(nameof(count));
      return true;
    }
  }

  internal static class HttpEncoderUtility {
    public static int HexToInt(char h) =>
      (h >= '0' && h <= '9') ? h - '0' :
      (h >= 'a' && h <= 'f') ? h - 'a' + 10 :
      (h >= 'A' && h <= 'F') ? h - 'A' + 10 :
      -1;

    public static char IntToHex(int n) => n <= 9 ? (char)(n + '0') : (char)(n - 10 + 'a');

    // Set of safe chars, from RFC 1738.4 minus '+'
    public static bool IsUrlSafeChar(char ch) {
      if ((ch >= 'a' && ch <= 'z') || (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9')) return true;
      switch (ch) {
        case '-':
        case '_':
        case '.':
        case '!':
        case '*':
        case '(':
        case ')':
          return true;
      }
      return false;
    }

    //  Helper to encode spaces only
    internal static string UrlEncodeSpaces(string str) {
      if (str != null && str.IndexOf(' ') >= 0) str = str.Replace(" ", "%20");
      return str;
    }
  }

  internal static class UriUtil {
    static readonly char[] _queryFragmentSeparators = new char[] { '?', '#' };

    // Just extracts the query string and fragment from the input path by splitting on the separator characters.
    // Doesn't perform any validation as to whether the input represents a valid URL.
    // Concatenating the pieces back together will form the original input string.
    internal static void ExtractQueryAndFragment(string input, out string path, out string queryAndFragment) {
      int queryFragmentSeparatorPos = input.IndexOfAny(_queryFragmentSeparators);
      if (queryFragmentSeparatorPos != -1) {
        path = input.Substring(0, queryFragmentSeparatorPos);
        queryAndFragment = input.Substring(queryFragmentSeparatorPos);
      }
      else {
        // no query or fragment separator
        path = input;
        queryAndFragment = null;
      }
    }

    // Schemes that are generally considered safe for the purposes of redirects or other places where URLs are rendered to the page.
    internal static bool IsSafeScheme(string url) {
      return url.IndexOf(":", StringComparison.Ordinal) == -1 ||
             url.StartsWith("http:", StringComparison.OrdinalIgnoreCase) ||
             url.StartsWith("https:", StringComparison.OrdinalIgnoreCase) ||
             url.StartsWith("ftp:", StringComparison.OrdinalIgnoreCase) ||
             url.StartsWith("file:", StringComparison.OrdinalIgnoreCase) ||
             url.StartsWith("news:", StringComparison.OrdinalIgnoreCase);
    }

    // Attempts to split a URI into its constituent pieces.
    // Even if this method returns true, one or more of the out parameters might contain a null or empty string, e.g. if there is no query / fragment.
    // Concatenating the pieces back together will form the original input string.
    internal static bool TrySplitUriForPathEncode(string input, out string schemeAndAuthority, out string path, out string queryAndFragment, bool checkScheme) {
      // Strip off ?query and #fragment if they exist, since we're not going to look at them
      ExtractQueryAndFragment(input, out string inputWithoutQueryFragment, out queryAndFragment);

      // Use Uri class to parse the url into authority and path, use that to help decide
      // where to split the string. Do not rebuild the url from the Uri instance, as that
      // might have subtle changes from the original string (for example, see below about "://").
      bool isValidScheme = checkScheme ? IsSafeScheme(inputWithoutQueryFragment) : true;
      if (isValidScheme && Uri.TryCreate(inputWithoutQueryFragment, UriKind.Absolute, out Uri uri)) {
        string authority = uri.Authority; // e.g. "foo:81" in "http://foo:81/bar"
        if (!string.IsNullOrEmpty(authority)) {
          // don't make any assumptions about the scheme or the "://" part.
          // For example, the "//" could be missing, or there could be "///" as in "file:///C:\foo.txt"
          // To retain the same string as originally given, find the authority in the original url and include
          // everything up to that.
          int authorityIndex = inputWithoutQueryFragment.IndexOf(authority, StringComparison.OrdinalIgnoreCase);
          if (authorityIndex != -1) {
            int schemeAndAuthorityLength = authorityIndex + authority.Length;
            schemeAndAuthority = inputWithoutQueryFragment.Substring(0, schemeAndAuthorityLength);
            path = inputWithoutQueryFragment.Substring(schemeAndAuthorityLength);
            return true;
          }
        }
      }

      // Not a safe URL
      schemeAndAuthority = null;
      path = null;
      queryAndFragment = null;
      return false;
    }
  }
}

namespace System.Web.Util {
  // Routes HttpServerUtility (adapters) through HttpEncoder.Current, as 4.8's HttpUtility did.
  internal sealed class HttpEncoderServerHook : HttpServerEncoderHook {
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Init() { Hook = new HttpEncoderServerHook(); }

    internal override string HtmlEncode(string s) => HttpEncoder.Current.HtmlEncode(s);
    internal override void HtmlEncode(string s, TextWriter output) => HttpEncoder.Current.HtmlEncode(s, output);
    internal override string HtmlDecode(string s) => HttpEncoder.Current.HtmlDecode(s);
    internal override void HtmlDecode(string s, TextWriter output) => HttpEncoder.Current.HtmlDecode(s, output);
    internal override string UrlEncode(string s, Encoding e) {
      if (s == null) return null;
      byte[] bytes = e.GetBytes(s);
      byte[] encoded = HttpEncoder.Current.UrlEncode(bytes, 0, bytes.Length, false);
      return encoded == null ? null : Encoding.ASCII.GetString(encoded);
    }
    internal override string UrlPathEncode(string s) => HttpEncoder.Current.UrlPathEncode(s);
  }
}
