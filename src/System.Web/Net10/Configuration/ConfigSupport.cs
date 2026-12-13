// Internal helpers that 4.8's System.Web.Configuration section classes call (System.Web.Util's StringUtil, HashCodeCombiner,
// VersionUtil, BinaryCompatibility and System.Web.Configuration's ConfigUtil), ported with only the members those classes use.
// They live in System.Web.Configuration so that they take precedence over same-named helpers elsewhere in this assembly.
#nullable disable
using System.Configuration;
using System.IO;
using System.Threading;
using System.Web.Compilation;
using System.Web.Hosting;
using System.Xml;
using System.Xml.Linq;

namespace System.Web.Configuration {
  internal static class VersionUtil {
    public static readonly Version Framework00 = new Version(0, 0);
    public static readonly Version Framework20 = new Version(2, 0);
    public static readonly Version Framework35 = new Version(3, 5);
    public static readonly Version Framework40 = new Version(4, 0);
    public static readonly Version Framework45 = new Version(4, 5);
    public static readonly Version Framework451 = new Version(4, 5, 1);
    public static readonly Version Framework452 = new Version(4, 5, 2);
    public static readonly Version Framework46 = new Version(4, 6);
    public static readonly Version Framework461 = new Version(4, 6, 1);
    public static readonly Version Framework463 = new Version(4, 6, 3);
    public static readonly Version Framework472 = new Version(4, 7, 2);
    public static readonly Version Framework48 = new Version(4, 8);
    public static readonly Version FrameworkDefault = Framework40;
    public const string FrameworkDefaultString = "4.0";
  }

  // 4.8's BinaryCompatibility: the framework the application targets, from <httpRuntime targetFramework> in its root
  // web.config (read directly, as 4.8 did before the configuration system was up). No targetFramework means 4.0 quirks.
  internal sealed class BinaryCompatibility {
    static BinaryCompatibility _current;
    internal static BinaryCompatibility Current {
      get {
        var c = _current;
        if (c != null && c._root == HostingEnvironment.ApplicationPhysicalPath) return c;
        return _current = new BinaryCompatibility(HostingEnvironment.ApplicationPhysicalPath);
      }
    }

    readonly string _root;
    BinaryCompatibility(string root) {
      _root = root;
      Version target = null;
      try {
        if (root != null) {
          var file = Path.Combine(root, "Web.config");
          if (!File.Exists(file)) file = Path.Combine(root, "web.config");
          if (File.Exists(file)) {
            var value = (string)XDocument.Load(file).Root?.Element("system.web")?.Element("httpRuntime")?.Attribute("targetFramework");
            if (!string.IsNullOrEmpty(value)) Version.TryParse(value, out target);
          }
        }
      }
      catch (XmlException) { }
      TargetFramework = target ?? VersionUtil.Framework40;
      TargetsAtLeastFramework45 = TargetFramework >= VersionUtil.Framework45;
    }

    internal Version TargetFramework { get; }
    internal bool TargetsAtLeastFramework45 { get; }
  }

  internal static class ConfigUtil {
    internal static void CheckBaseType(Type expectedBaseType, Type userBaseType, string propertyName, ConfigurationElement configElement) {
      if (!expectedBaseType.IsAssignableFrom(userBaseType)) {
        throw new ConfigurationErrorsException(
            SR.GetString(SR.Invalid_type_to_inherit_from, userBaseType.FullName, expectedBaseType.FullName),
            configElement.ElementInformation.Properties[propertyName].Source,
            configElement.ElementInformation.Properties[propertyName].LineNumber);
      }
    }

    internal static Type GetType(string typeName, string propertyName, ConfigurationElement configElement, XmlNode node, bool checkAptcaBit, bool ignoreCase) {
      try {
        return BuildManager.GetType(typeName, true, ignoreCase);
      }
      catch (Exception e) {
        if (e is ThreadAbortException || e is StackOverflowException || e is OutOfMemoryException) throw;
        if (node != null) throw new ConfigurationErrorsException(e.Message, e, node);
        if (configElement != null) {
          throw new ConfigurationErrorsException(e.Message, e,
              configElement.ElementInformation.Properties[propertyName].Source,
              configElement.ElementInformation.Properties[propertyName].LineNumber);
        }
        throw new ConfigurationErrorsException(e.Message, e);
      }
    }

    internal static Type GetType(string typeName, string propertyName, ConfigurationElement configElement) => GetType(typeName, propertyName, configElement, true);
    internal static Type GetType(string typeName, string propertyName, ConfigurationElement configElement, bool checkAptcaBit) => GetType(typeName, propertyName, configElement, checkAptcaBit, false);
    internal static Type GetType(string typeName, string propertyName, ConfigurationElement configElement, bool checkAptcaBit, bool ignoreCase) => GetType(typeName, propertyName, configElement, null, checkAptcaBit, ignoreCase);
    internal static Type GetType(string typeName, XmlNode node) => GetType(typeName, node, false);
    internal static Type GetType(string typeName, XmlNode node, bool ignoreCase) => GetType(typeName, null, null, node, true, ignoreCase);

    internal static void CheckAssignableType(Type baseType, Type type, ConfigurationElement configElement, string propertyName) {
      if (!baseType.IsAssignableFrom(type)) {
        throw new ConfigurationErrorsException(
            SR.GetString(SR.Type_doesnt_inherit_from_type, type.FullName, baseType.FullName),
            configElement.ElementInformation.Properties[propertyName].Source, configElement.ElementInformation.Properties[propertyName].LineNumber);
      }
    }

    internal static void CheckAssignableType(Type baseType, Type baseType2, Type type, ConfigurationElement configElement, string propertyName) {
      if (!baseType.IsAssignableFrom(type) && !baseType2.IsAssignableFrom(type)) {
        throw new ConfigurationErrorsException(
            SR.GetString(SR.Type_doesnt_inherit_from_type, type.FullName, baseType.FullName),
            configElement.ElementInformation.Properties[propertyName].Source,
            configElement.ElementInformation.Properties[propertyName].LineNumber);
      }
    }

    internal static bool IsTypeHandlerOrFactory(Type t) => typeof(IHttpHandler).IsAssignableFrom(t) || typeof(IHttpHandlerFactory).IsAssignableFrom(t);

    internal static ConfigurationErrorsException MakeConfigurationErrorsException(string message, Exception innerException = null, PropertyInformation configProperty = null)
      => new ConfigurationErrorsException(message, innerException, configProperty?.Source, configProperty?.LineNumber ?? 0);

    // If a section's property still has its 4.0 default and the application targets 4.5 or later, give it its 4.5 default.
    internal static void SetFX45DefaultValue(ConfigurationSection configSection, ConfigurationProperty property, object newDefaultValue) {
      if (BinaryCompatibility.Current.TargetsAtLeastFramework45 && !configSection.IsReadOnly()) {
        PropertyInformation propInfo = configSection.ElementInformation.Properties[property.Name];
        if (propInfo.ValueOrigin == PropertyValueOrigin.Default) {
          try { propInfo.Value = newDefaultValue; }
          catch (ConfigurationErrorsException) { }
        }
      }
    }
  }

  internal static class StringUtil {
    internal static bool EqualsIgnoreCase(string s1, string s2) {
      if (string.IsNullOrEmpty(s1) && string.IsNullOrEmpty(s2)) return true;
      if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2)) return false;
      if (s2.Length != s1.Length) return false;
      return string.Compare(s1, 0, s2, 0, s2.Length, StringComparison.OrdinalIgnoreCase) == 0;
    }
    internal static bool StringStartsWith(string s1, string s2) => s1 != null && s2 != null && s1.StartsWith(s2, StringComparison.Ordinal);
    internal static bool StringStartsWithIgnoreCase(string s1, string s2) {
      if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2)) return false;
      if (s2.Length > s1.Length) return false;
      return s1.StartsWith(s2, StringComparison.OrdinalIgnoreCase);
    }
    internal static bool StringEndsWith(string s, char c) => !string.IsNullOrEmpty(s) && s[^1] == c;
    internal static bool StringStartsWith(string s, char c) => !string.IsNullOrEmpty(s) && s[0] == c;
    internal static string CheckAndTrimString(string paramValue, string paramName) => CheckAndTrimString(paramValue, paramName, true);
    internal static string CheckAndTrimString(string paramValue, string paramName, bool throwIfNull) => CheckAndTrimString(paramValue, paramName, throwIfNull, -1);
    internal static string CheckAndTrimString(string paramValue, string paramName, bool throwIfNull, int lengthToCheck) {
      if (paramValue == null) {
        if (throwIfNull) throw new ArgumentNullException(paramName);
        return null;
      }
      string trimmedValue = paramValue.Trim();
      if (trimmedValue.Length == 0) throw new ArgumentException(SR.GetString(SR.PersonalizationProviderHelper_TrimmedEmptyString, paramName));
      if (lengthToCheck > -1 && trimmedValue.Length > lengthToCheck)
        throw new ArgumentException(SR.GetString(SR.StringUtil_Trimmed_String_Exceed_Maximum_Length, paramValue, paramName, lengthToCheck.ToString(System.Globalization.CultureInfo.InvariantCulture)));
      return trimmedValue;
    }

    // 4.8's non-randomized string hash (the .NET Framework 32-bit string hash), so hashes are stable across processes.
    internal static unsafe int GetNonRandomizedHashCode(string s, bool ignoreCase = false) {
      if (ignoreCase) s = s.ToLower(System.Globalization.CultureInfo.InvariantCulture);
      fixed (char* src = s) {
        int hash1 = (5381 << 16) + 5381;
        int hash2 = hash1;
        int* pint = (int*)src;
        int len = s.Length;
        while (len > 2) {
          hash1 = ((hash1 << 5) + hash1 + (hash1 >> 27)) ^ pint[0];
          hash2 = ((hash2 << 5) + hash2 + (hash2 >> 27)) ^ pint[1];
          pint += 2;
          len -= 4;
        }
        if (len > 0) hash1 = ((hash1 << 5) + hash1 + (hash1 >> 27)) ^ pint[0];
        return hash1 + (hash2 * 1566083941);
      }
    }
    internal static int GetStringHashCode(string s) => GetNonRandomizedHashCode(s);
    internal static string[] ObjectArrayToStringArray(object[] objectArray) {
      string[] stringKeys = new string[objectArray.Length];
      objectArray.CopyTo(stringKeys, 0);
      return stringKeys;
    }
    internal static bool ContainsWhiteSpace(string s) {
      for (int i = s.Length - 1; i >= 0; i--) if (char.IsWhiteSpace(s[i])) return true;
      return false;
    }
  }

  internal sealed class HashCodeCombiner {
    long _combinedHash;
    internal HashCodeCombiner() { _combinedHash = 5381; }
    internal HashCodeCombiner(long initialCombinedHash) { _combinedHash = initialCombinedHash; }
    internal static int CombineHashCodes(int h1, int h2) => ((h1 << 5) + h1) ^ h2;
    internal static int CombineHashCodes(int h1, int h2, int h3) => CombineHashCodes(CombineHashCodes(h1, h2), h3);
    internal static int CombineHashCodes(int h1, int h2, int h3, int h4) => CombineHashCodes(CombineHashCodes(h1, h2), CombineHashCodes(h3, h4));
    internal static int CombineHashCodes(int h1, int h2, int h3, int h4, int h5) => CombineHashCodes(CombineHashCodes(h1, h2, h3, h4), h5);
    internal void AddInt(int n) { _combinedHash = ((_combinedHash << 5) + _combinedHash) ^ n; }
    internal void AddObject(int n) => AddInt(n);
    internal void AddObject(bool b) => AddInt(b.GetHashCode());
    internal void AddObject(long l) => AddInt(l.GetHashCode());
    internal void AddObject(string s) { if (s != null) AddInt(StringUtil.GetStringHashCode(s)); }
    internal void AddObject(Type t) { if (t != null) AddObject(t.AssemblyQualifiedName); }
    internal void AddObject(object o) { if (o != null) AddInt(o.GetHashCode()); }
    internal void AddCaseInsensitiveString(string s) { if (s != null) AddInt(StringUtil.GetNonRandomizedHashCode(s, ignoreCase: true)); }
    internal long CombinedHash => _combinedHash;
    internal int CombinedHash32 => _combinedHash.GetHashCode();
    internal string CombinedHashString => _combinedHash.ToString("x", System.Globalization.CultureInfo.InvariantCulture);
  }

  internal static class Debug {
    [System.Diagnostics.Conditional("DEBUG")] internal static void Assert(bool condition) { }
    [System.Diagnostics.Conditional("DEBUG")] internal static void Assert(bool condition, string message) { }
    [System.Diagnostics.Conditional("DEBUG")] internal static void Trace(string tagName, string message) { }
    [System.Diagnostics.Conditional("DEBUG")] internal static void Fail(string message) { }
  }

  // <httpCookies sameSite>: "Unspecified" is SameSiteMode -1, as in 4.8's HttpCookie.SameSiteConverter.
  internal sealed class SameSiteConverter : ComponentModel.EnumConverter {
    public SameSiteConverter() : base(typeof(SameSiteMode)) { }
    public override object ConvertFrom(ComponentModel.ITypeDescriptorContext context, System.Globalization.CultureInfo culture, object value) {
      if (value is string s && s.Equals("Unspecified", StringComparison.InvariantCultureIgnoreCase)) return (SameSiteMode)(-1);
      return base.ConvertFrom(context, culture, value);
    }
  }

  // pages/namespaces entries, as 4.8's NamespaceCollection keeps them for the page parser.
  internal sealed class NamespaceEntry { internal string Namespace; internal int Line; internal string VirtualPath; }

  internal static class ExceptionUtil {
    internal static ArgumentException ParameterInvalid(string parameter) => new ArgumentException(SR.GetString(SR.Parameter_Invalid, parameter), parameter);
    internal static ArgumentException ParameterNullOrEmpty(string parameter) => new ArgumentException(SR.GetString(SR.Parameter_NullOrEmpty, parameter), parameter);
    internal static ArgumentException PropertyInvalid(string property) => new ArgumentException(SR.GetString(SR.Property_Invalid, property), property);
    internal static Exception PropertyNullOrEmpty(string property) => new ArgumentException(SR.GetString(SR.Property_NullOrEmpty, property), property);
    internal static Exception UnexpectedError(string methodName) => new InvalidOperationException(SR.GetString(SR.Unexpected_Error, methodName));
  }

  internal static class FileUtil {
    // 4.8 rejected physical paths that are not canonical (".." segments, 8.3 names and the like) before using them.
    internal static bool IsSuspiciousPhysicalPath(string physicalPath) {
      if (physicalPath == null) return false;
      if (physicalPath.IndexOfAny(Path.GetInvalidPathChars()) != -1) return true;
      try {
        return physicalPath.Length > 0 && string.Compare(physicalPath, Path.GetFullPath(physicalPath), StringComparison.OrdinalIgnoreCase) != 0;
      }
      catch (Exception e) when (e is PathTooLongException || e is NotSupportedException || e is ArgumentException || e is IOException) {
        return true;
      }
    }
  }

  // The few members of 4.8's internal VirtualPath that these classes use, over a rooted virtual path string.
  internal sealed class ConfigVirtualPath {
    readonly string _path;
    ConfigVirtualPath(string path) { _path = path; }

    internal static ConfigVirtualPath Create(string virtualPath) {
      if (string.IsNullOrEmpty(virtualPath)) throw new ArgumentNullException(nameof(virtualPath));
      if (virtualPath[0] == '~') virtualPath = VirtualPathUtility.ToAbsolute(virtualPath);
      return CreateAbsolute(virtualPath);
    }

    internal static ConfigVirtualPath CreateAbsolute(string virtualPath) {
      if (string.IsNullOrEmpty(virtualPath)) throw new ArgumentNullException(nameof(virtualPath));
      virtualPath = virtualPath.Replace('\\', '/');
      if (virtualPath[0] != '/') throw new ArgumentException(SR.GetString(SR.Path_must_be_rooted, virtualPath));
      if (virtualPath.Contains("..", StringComparison.Ordinal) || virtualPath.Contains("//", StringComparison.Ordinal))
        throw new HttpException(SR.GetString(SR.Invalid_vpath, virtualPath));
      return new ConfigVirtualPath(virtualPath);
    }

    internal static ConfigVirtualPath CreateAbsoluteAllowNull(string virtualPath) => string.IsNullOrEmpty(virtualPath) ? null : CreateAbsolute(virtualPath);
    internal static string GetVirtualPathString(ConfigVirtualPath virtualPath) => virtualPath?.VirtualPathString;
    internal string VirtualPathString => _path;
    internal string VirtualPathStringNoTrailingSlash => _path.Length > 1 && _path[^1] == '/' ? _path[..^1] : _path;
  }

  // The 4.8 defaults that <sessionState> takes from SessionStateModule and SessionIDManager.
  internal static class SessionStateDefaults {
    internal const string SQL_CONNECTION_STRING_DEFAULT = "data source=localhost;Integrated Security=SSPI";
    internal const string STATE_CONNECTION_STRING_DEFAULT = "tcpip=loopback:42424";
    internal const int TIMEOUT_DEFAULT = 20;
    internal const SessionState.SessionStateMode MODE_DEFAULT = SessionState.SessionStateMode.InProc;
    internal const int MAX_CACHE_BASED_TIMEOUT_MINUTES = 365 * 24 * 60;
    internal const HttpCookieMode COOKIEMODE_DEFAULT = HttpCookieMode.UseCookies;
    internal const string SESSION_COOKIE_DEFAULT = "ASP.NET_SessionId";
    internal const int STATE_NETWORK_TIMEOUT_DEFAULT = 10;
    internal const int SQL_COMMAND_TIMEOUT_DEFAULT = 30;
  }

  // 4.8's WebConfigurationHost defaults for the site arguments of OpenWebConfiguration and WebConfigurationFileMap.
  internal static class WebConfigurationHost {
    internal const string DefaultSiteID = "1";
    internal const string DefaultSiteName = "Default Web Site";
    internal static bool IsValidSiteArgument(string site) {
      if (!string.IsNullOrEmpty(site)) {
        char first = site[0];
        char last = site[^1];
        if (first == '/' || first == '\\' || last == '/' || last == '\\') return false;
      }
      return true;
    }
  }
}
