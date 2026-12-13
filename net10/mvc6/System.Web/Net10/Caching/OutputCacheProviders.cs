// 4.8's output cache extensibility (System.Web/Cache): OutputCacheProvider(+Async, +Collection), the static OutputCache
// (providers from <system.web><caching><outputCache defaultProvider><providers>, Serialize/Deserialize), the entry types a
// provider receives (IOutputCacheEntry, HeaderElement, ResponseElement and its three kinds) and OutputCacheUtility.
// System.Web.Net10.OutputCacheModule stores through the provider HttpApplication.GetOutputCacheProviderName names, as 4.8's
// OutputCacheModule did, and keeps its own in-memory store for "AspNetInternalProvider".
//
// Serialize/Deserialize: 4.8 used BinaryFormatter, which .NET 10 no longer has. They write a compact tagged binary format of
// their own for the types a provider is handed (the entry and vary records, the response elements, header elements) plus
// strings, byte arrays and primitives; anything else throws ArgumentException, as 4.8 did for unsupported types. Data written
// by 4.8's BinaryFormatter can't be read.
#nullable disable
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Configuration.Provider;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Caching;
using System.Text;
using System.Threading.Tasks;
using System.Web.Configuration;
using System.Web.Hosting;
using System.Xml.Linq;
using Microsoft.AspNetCore.SystemWebAdapters.Features;

namespace System.Web.Caching {
  public abstract class OutputCacheProvider : ProviderBase {
    public abstract object Get(string key);
    public abstract object Add(string key, object entry, DateTime utcExpiry);
    public abstract void Set(string key, object entry, DateTime utcExpiry);
    public abstract void Remove(string key);
  }

  public abstract class OutputCacheProviderAsync : OutputCacheProvider {
    public abstract Task<object> GetAsync(string key);
    public abstract Task<object> AddAsync(string key, object entry, DateTime utcExpiry);
    public abstract Task SetAsync(string key, object entry, DateTime utcExpiry);
    public abstract Task RemoveAsync(string key);
  }

  public sealed class OutputCacheProviderCollection : ProviderCollection {
    public new OutputCacheProvider this[string name] => (OutputCacheProvider)base[name];

    public override void Add(ProviderBase provider) {
      ArgumentNullException.ThrowIfNull(provider);
      if (provider is not OutputCacheProvider)
        throw new ArgumentException(CachingSR.Format(CachingSR.Provider_must_implement_type, typeof(OutputCacheProvider).Name), nameof(provider));
      base.Add(provider);
    }

    public void CopyTo(OutputCacheProvider[] array, int index) => base.CopyTo(array, index);
  }

  public interface IOutputCacheEntry {
    List<HeaderElement> HeaderElements { get; set; }
    List<ResponseElement> ResponseElements { get; set; }
  }

  [Serializable]
  public abstract class ResponseElement {
  }

  [Serializable]
  public class FileResponseElement : ResponseElement {
    readonly string _path;
    readonly long _offset;
    readonly long _length;

    public string Path => _path;
    public long Offset => _offset;
    public long Length => _length;

    public FileResponseElement(string path, long offset, long length) {
      ArgumentNullException.ThrowIfNull(path);
      if (offset < 0) throw new ArgumentOutOfRangeException(nameof(offset));
      if (length < 0) throw new ArgumentOutOfRangeException(nameof(length));
      _path = path;
      _offset = offset;
      _length = length;
    }
  }

  [Serializable]
  public class MemoryResponseElement : ResponseElement {
    readonly byte[] _buffer;
    readonly long _length;

    public byte[] Buffer => _buffer;
    public long Length => _length;

    public MemoryResponseElement(byte[] buffer, long length) {
      ArgumentNullException.ThrowIfNull(buffer);
      if (length < 0 || length > buffer.Length) throw new ArgumentOutOfRangeException(nameof(length));
      _buffer = buffer;
      _length = length;
    }
  }

  [Serializable]
  public class SubstitutionResponseElement : ResponseElement {
    readonly HttpResponseSubstitutionCallback _callback;

    public HttpResponseSubstitutionCallback Callback => _callback;

    public SubstitutionResponseElement(HttpResponseSubstitutionCallback callback) {
      ArgumentNullException.ThrowIfNull(callback);
      _callback = callback;
    }
  }

  [Serializable]
  public sealed class HeaderElement {
    readonly string _name;
    readonly string _value;

    public string Name => _name;
    public string Value => _value;

    public HeaderElement(string name, string value) {
      ArgumentNullException.ThrowIfNull(name);
      ArgumentNullException.ThrowIfNull(value);
      _name = name;
      _value = value;
    }
  }

  // What the output cache module stores for one response (4.8's internal OutputCacheEntry, with the cache policy settings the
  // module needs to replay the response).
  internal sealed class OutputCacheEntry : IOutputCacheEntry {
    public Guid CachedVaryId;
    public int StatusCode;
    public string StatusDescription;
    public DateTime UtcExpires;
    public DateTime UtcLastModified;
    public HttpCacheability Cacheability;
    public TimeSpan MaxAge;
    public string[] VaryHeaders = Array.Empty<string>();
    public bool IgnoreParams;
    public bool ValidUntilExpires;
    public DateTime UtcAbsoluteExpiry = Cache.NoAbsoluteExpiration;
    public string DependenciesKey;
    public string[] Dependencies;
    public List<KeyValuePair<HttpCacheValidateHandler, object>> ValidationCallbacks = new();
    // Internal store only: the live dependency (files, cache keys, Response.AddCacheDependency) checked before serving.
    [NonSerialized] public CacheDependency Dependency;

    public List<HeaderElement> HeaderElements { get; set; } = new();
    public List<ResponseElement> ResponseElements { get; set; } = new();
  }

  // What a path's cached responses vary by (4.8's CachedVary), learned from the first cached response.
  internal sealed class CachedVary {
    public Guid CachedVaryId = Guid.NewGuid();
    // Params null with IgnoreParams false means every parameter (VaryByParam="*"); Headers null means none.
    public string[] Params;
    public bool IgnoreParams;
    public string[] Headers;
    public string Custom;

    public override bool Equals(object obj) =>
      obj is CachedVary o && IgnoreParams == o.IgnoreParams && Custom == o.Custom && Same(Params, o.Params) && Same(Headers, o.Headers);

    static bool Same(string[] a, string[] b) => a == null ? b == null : b != null && a.SequenceEqual(b);

    public override int GetHashCode() => HashCode.Combine(IgnoreParams, Custom, Params?.Length, Headers?.Length);
  }

  public static class OutputCache {
    internal const string ASPNET_INTERNAL_PROVIDER_NAME = "AspNetInternalProvider";

    static readonly object s_initLock = new();
    static volatile bool s_inited;
    static OutputCacheProvider s_defaultProvider;
    static OutputCacheProviderCollection s_providers;

    // <system.web><caching><outputCache defaultProvider="..."><providers>, read from the application's root web.config the way
    // 4.8's OutputCacheSection did (with <clear/> and <remove>); a provider is created and Initialize'd on first use.
    static void EnsureInitialized() {
      if (s_inited) return;
      lock (s_initLock) {
        if (s_inited) return;
        var (defaultName, settings) = ReadConfig();
        OutputCacheProviderCollection providers = null;
        if (settings.Count > 0) {
          providers = new OutputCacheProviderCollection();
          foreach (var ps in settings) providers.Add(ProvidersHelper.InstantiateProvider(ps, typeof(OutputCacheProvider)));
          providers.SetReadOnly();
        }
        OutputCacheProvider defaultProvider = null;
        if (defaultName != ASPNET_INTERNAL_PROVIDER_NAME) {
          defaultProvider = providers?[defaultName];
          if (defaultProvider == null) throw new ConfigurationErrorsException(CachingSR.Def_provider_not_found);
        }
        s_providers = providers;
        s_defaultProvider = defaultProvider;
        s_inited = true;
      }
    }

    static (string DefaultProvider, List<ProviderSettings> Providers) ReadConfig() {
      var list = new List<ProviderSettings>();
      string defaultName = ASPNET_INTERNAL_PROVIDER_NAME;
      var root = HostingEnvironment.ApplicationPhysicalPath;
      if (root == null) return (defaultName, list);
      var file = Path.Combine(root, "Web.config");
      if (!File.Exists(file)) file = Path.Combine(root, "web.config");
      if (!File.Exists(file)) return (defaultName, list);
      var oc = XDocument.Load(file).Root?.Element("system.web")?.Element("caching")?.Element("outputCache");
      if (oc == null) return (defaultName, list);
      if ((string)oc.Attribute("defaultProvider") is { Length: > 0 } d) defaultName = d;
      foreach (var e in oc.Element("providers")?.Elements() ?? Enumerable.Empty<XElement>()) {
        var name = (string)e.Attribute("name");
        switch (e.Name.LocalName) {
          case "clear": list.Clear(); break;
          case "remove": list.RemoveAll(p => p.Name == name); break;
          case "add":
            if (string.IsNullOrEmpty(name)) throw new ConfigurationErrorsException(CachingSR.Format(CachingSR.Missing_required_attribute, "name", "add"));
            var ps = new ProviderSettings(name, (string)e.Attribute("type"));
            foreach (var a in e.Attributes()) if (a.Name.LocalName is not ("name" or "type")) ps.Parameters[a.Name.LocalName] = a.Value;
            list.RemoveAll(p => p.Name == name);
            list.Add(ps);
            break;
        }
      }
      return (defaultName, list);
    }

    public static string DefaultProviderName {
      get {
        EnsureInitialized();
        return s_defaultProvider != null ? s_defaultProvider.Name : ASPNET_INTERNAL_PROVIDER_NAME;
      }
    }

    public static OutputCacheProviderCollection Providers {
      get {
        EnsureInitialized();
        return s_providers;
      }
    }

    // The provider HttpApplication.GetOutputCacheProviderName names for this request; null means the internal cache.
    internal static OutputCacheProvider GetProvider(HttpContext context) {
      if (context == null) return null;
      var app = context.ApplicationInstance;
      string name = app != null ? app.GetOutputCacheProviderName(context) : DefaultProviderName;
      if (name == null) throw new ProviderException(CachingSR.Format(CachingSR.GetOutputCacheProviderName_Invalid, name));
      if (name == ASPNET_INTERNAL_PROVIDER_NAME) return null;
      var provider = Providers?[name];
      if (provider == null) throw new ProviderException(CachingSR.Format(CachingSR.GetOutputCacheProviderName_Invalid, name));
      return provider;
    }

    internal static OutputCacheProvider GetProviderByName(string providerName) {
      var provider = Providers?[providerName];
      if (provider == null) throw new ProviderException(CachingSR.Format(CachingSR.Provider_Not_Found, providerName));
      return provider;
    }

    // 4.8's CacheDependency.IsFileDependency: only plain file dependencies can be handed to a custom provider.
    internal static bool IsFileDependency(CacheDependency d) {
      if (d is AggregateCacheDependency agg) return agg.IsFileDependency();
      if (d.GetType() != typeof(CacheDependency)) return false;
      var monitors = d.ChangeMonitors.ToList();
      return monitors.Count > 0 && monitors.All(m => m is FileChangeMonitor);
    }

    // ---------------------------------------------------------------- Serialize / Deserialize
    const int Magic = 0x434F5341; // "ASOC"
    const byte Version = 1;

    enum Tag : byte {
      Null, String, Bytes, Boolean, Byte, SByte, Char, Int16, UInt16, Int32, UInt32, Int64, UInt64, Single, Double, Decimal, DateTime, TimeSpan, Guid,
      MemoryResponseElement = 40, FileResponseElement, SubstitutionResponseElement, HeaderElement, OutputCacheEntry = 60, CachedVary,
    }

    public static void Serialize(Stream stream, object data) {
      ArgumentNullException.ThrowIfNull(stream);
      if (!IsSupported(data, topLevel: true)) throw new ArgumentException(CachingSR.OutputCacheExtensibility_CantSerializeDeserializeType);
      using var w = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
      w.Write(Magic);
      w.Write(Version);
      WriteValue(w, data);
      w.Flush();
    }

    public static object Deserialize(Stream stream) {
      ArgumentNullException.ThrowIfNull(stream);
      using var r = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
      object data;
      try {
        if (r.ReadInt32() != Magic || r.ReadByte() != Version) throw new ArgumentException(CachingSR.OutputCacheExtensibility_CantSerializeDeserializeType);
        data = ReadValue(r);
      }
      catch (EndOfStreamException e) {
        throw new ArgumentException(CachingSR.OutputCacheExtensibility_CantSerializeDeserializeType, e);
      }
      if (!IsSupported(data, topLevel: true)) throw new ArgumentException(CachingSR.OutputCacheExtensibility_CantSerializeDeserializeType);
      return data;
    }

    static bool IsSupported(object data, bool topLevel) => data switch {
      null => !topLevel,
      OutputCacheEntry or CachedVary or ResponseElement or HeaderElement or string or byte[] => true,
      bool or byte or sbyte or char or short or ushort or int or uint or long or ulong or float or double or decimal or DateTime or TimeSpan or Guid => true,
      _ => false,
    };

    static void WriteString(BinaryWriter w, string s) {
      w.Write(s != null);
      if (s != null) w.Write(s);
    }

    static string ReadString(BinaryReader r) => r.ReadBoolean() ? r.ReadString() : null;

    static void WriteStrings(BinaryWriter w, string[] a) {
      w.Write(a?.Length ?? -1);
      if (a != null) foreach (var s in a) WriteString(w, s);
    }

    static string[] ReadStrings(BinaryReader r) {
      var n = r.ReadInt32();
      if (n < 0) return null;
      var a = new string[n];
      for (int i = 0; i < n; i++) a[i] = ReadString(r);
      return a;
    }

    // A substitution or validation callback travels as its static method (4.8 serialized the declaring type and method name).
    static void WriteMethod(BinaryWriter w, Delegate d) {
      if (!d.Method.IsStatic || d.Target != null) throw new ArgumentException(CachingSR.OutputCacheExtensibility_CantSerializeDeserializeType);
      w.Write(d.Method.DeclaringType.AssemblyQualifiedName);
      w.Write(d.Method.Name);
    }

    static T ReadMethod<T>(BinaryReader r) where T : Delegate {
      var type = Type.GetType(r.ReadString(), throwOnError: true);
      return (T)Delegate.CreateDelegate(typeof(T), type, r.ReadString());
    }

    static void WriteValue(BinaryWriter w, object value) {
      switch (value) {
        case null: w.Write((byte)Tag.Null); break;
        case string s: w.Write((byte)Tag.String); w.Write(s); break;
        case byte[] b: w.Write((byte)Tag.Bytes); w.Write(b.Length); w.Write(b); break;
        case bool v: w.Write((byte)Tag.Boolean); w.Write(v); break;
        case byte v: w.Write((byte)Tag.Byte); w.Write(v); break;
        case sbyte v: w.Write((byte)Tag.SByte); w.Write(v); break;
        case char v: w.Write((byte)Tag.Char); w.Write((ushort)v); break;
        case short v: w.Write((byte)Tag.Int16); w.Write(v); break;
        case ushort v: w.Write((byte)Tag.UInt16); w.Write(v); break;
        case int v: w.Write((byte)Tag.Int32); w.Write(v); break;
        case uint v: w.Write((byte)Tag.UInt32); w.Write(v); break;
        case long v: w.Write((byte)Tag.Int64); w.Write(v); break;
        case ulong v: w.Write((byte)Tag.UInt64); w.Write(v); break;
        case float v: w.Write((byte)Tag.Single); w.Write(v); break;
        case double v: w.Write((byte)Tag.Double); w.Write(v); break;
        case decimal v: w.Write((byte)Tag.Decimal); w.Write(v); break;
        case DateTime v: w.Write((byte)Tag.DateTime); w.Write(v.ToBinary()); break;
        case TimeSpan v: w.Write((byte)Tag.TimeSpan); w.Write(v.Ticks); break;
        case Guid v: w.Write((byte)Tag.Guid); w.Write(v.ToByteArray()); break;
        case MemoryResponseElement m:
          w.Write((byte)Tag.MemoryResponseElement);
          w.Write(m.Length);
          w.Write(m.Buffer, 0, checked((int)m.Length));
          break;
        case FileResponseElement f:
          w.Write((byte)Tag.FileResponseElement); w.Write(f.Path); w.Write(f.Offset); w.Write(f.Length);
          break;
        case SubstitutionResponseElement sub:
          w.Write((byte)Tag.SubstitutionResponseElement); WriteMethod(w, sub.Callback);
          break;
        case HeaderElement h:
          w.Write((byte)Tag.HeaderElement); w.Write(h.Name); w.Write(h.Value);
          break;
        case CachedVary cv:
          w.Write((byte)Tag.CachedVary);
          w.Write(cv.CachedVaryId.ToByteArray()); WriteStrings(w, cv.Params); w.Write(cv.IgnoreParams); WriteStrings(w, cv.Headers); WriteString(w, cv.Custom);
          break;
        case OutputCacheEntry e:
          w.Write((byte)Tag.OutputCacheEntry);
          w.Write(e.CachedVaryId.ToByteArray());
          w.Write(e.StatusCode);
          WriteString(w, e.StatusDescription);
          w.Write(e.UtcExpires.ToBinary());
          w.Write(e.UtcLastModified.ToBinary());
          w.Write((int)e.Cacheability);
          w.Write(e.MaxAge.Ticks);
          WriteStrings(w, e.VaryHeaders);
          w.Write(e.IgnoreParams);
          w.Write(e.ValidUntilExpires);
          w.Write(e.UtcAbsoluteExpiry.ToBinary());
          WriteString(w, e.DependenciesKey);
          WriteStrings(w, e.Dependencies);
          w.Write(e.ValidationCallbacks.Count);
          foreach (var cb in e.ValidationCallbacks) {
            WriteMethod(w, cb.Key);
            if (!IsSupported(cb.Value, topLevel: false)) throw new ArgumentException(CachingSR.OutputCacheExtensibility_CantSerializeDeserializeType);
            WriteValue(w, cb.Value);
          }
          w.Write(e.HeaderElements?.Count ?? 0);
          foreach (var h in e.HeaderElements ?? new()) { w.Write(h.Name); w.Write(h.Value); }
          w.Write(e.ResponseElements?.Count ?? 0);
          foreach (var re in e.ResponseElements ?? new()) WriteValue(w, re);
          break;
        default:
          throw new ArgumentException(CachingSR.OutputCacheExtensibility_CantSerializeDeserializeType);
      }
    }

    static object ReadValue(BinaryReader r) {
      var tag = (Tag)r.ReadByte();
      switch (tag) {
        case Tag.Null: return null;
        case Tag.String: return r.ReadString();
        case Tag.Bytes: return r.ReadBytes(r.ReadInt32());
        case Tag.Boolean: return r.ReadBoolean();
        case Tag.Byte: return r.ReadByte();
        case Tag.SByte: return r.ReadSByte();
        case Tag.Char: return (char)r.ReadUInt16();
        case Tag.Int16: return r.ReadInt16();
        case Tag.UInt16: return r.ReadUInt16();
        case Tag.Int32: return r.ReadInt32();
        case Tag.UInt32: return r.ReadUInt32();
        case Tag.Int64: return r.ReadInt64();
        case Tag.UInt64: return r.ReadUInt64();
        case Tag.Single: return r.ReadSingle();
        case Tag.Double: return r.ReadDouble();
        case Tag.Decimal: return r.ReadDecimal();
        case Tag.DateTime: return DateTime.FromBinary(r.ReadInt64());
        case Tag.TimeSpan: return new TimeSpan(r.ReadInt64());
        case Tag.Guid: return new Guid(r.ReadBytes(16));
        case Tag.MemoryResponseElement: {
          var length = r.ReadInt64();
          return new MemoryResponseElement(r.ReadBytes(checked((int)length)), length);
        }
        case Tag.FileResponseElement: return new FileResponseElement(r.ReadString(), r.ReadInt64(), r.ReadInt64());
        case Tag.SubstitutionResponseElement: return new SubstitutionResponseElement(ReadMethod<HttpResponseSubstitutionCallback>(r));
        case Tag.HeaderElement: return new HeaderElement(r.ReadString(), r.ReadString());
        case Tag.CachedVary:
          return new CachedVary { CachedVaryId = new Guid(r.ReadBytes(16)), Params = ReadStrings(r), IgnoreParams = r.ReadBoolean(), Headers = ReadStrings(r), Custom = ReadString(r) };
        case Tag.OutputCacheEntry: {
          var e = new OutputCacheEntry {
            CachedVaryId = new Guid(r.ReadBytes(16)), StatusCode = r.ReadInt32(), StatusDescription = ReadString(r),
            UtcExpires = DateTime.FromBinary(r.ReadInt64()), UtcLastModified = DateTime.FromBinary(r.ReadInt64()),
            Cacheability = (HttpCacheability)r.ReadInt32(), MaxAge = new TimeSpan(r.ReadInt64()), VaryHeaders = ReadStrings(r),
            IgnoreParams = r.ReadBoolean(), ValidUntilExpires = r.ReadBoolean(), UtcAbsoluteExpiry = DateTime.FromBinary(r.ReadInt64()),
            DependenciesKey = ReadString(r), Dependencies = ReadStrings(r),
          };
          for (int i = 0, n = r.ReadInt32(); i < n; i++) {
            var handler = ReadMethod<HttpCacheValidateHandler>(r);
            e.ValidationCallbacks.Add(new(handler, ReadValue(r)));
          }
          for (int i = 0, n = r.ReadInt32(); i < n; i++) e.HeaderElements.Add(new HeaderElement(r.ReadString(), r.ReadString()));
          for (int i = 0, n = r.ReadInt32(); i < n; i++) e.ResponseElements.Add((ResponseElement)ReadValue(r));
          return e;
        }
        default:
          throw new ArgumentException(CachingSR.OutputCacheExtensibility_CantSerializeDeserializeType);
      }
    }
  }

  public static class OutputCacheUtility {
    // There is no kernel (http.sys) cache in front of Kestrel, so a response is never kernel cached.
    public static string SetupKernelCaching(string originalCacheUrl, HttpResponse response) {
      ArgumentNullException.ThrowIfNull(response);
      return null;
    }

    public static void FlushKernelCache(string cacheKey) { }

    // The response's dependencies (AddFileDependency/AddCacheItemDependency/AddCacheDependency), as 4.8's
    // HttpResponse.CreateCacheDependencyForResponse; null when there are none.
    public static CacheDependency CreateCacheDependency(HttpResponse response) {
      ArgumentNullException.ThrowIfNull(response);
      var files = response.FileDependencies.Cast<object>().Select(f => ResolveFile(f?.ToString())).Where(f => f != null).ToArray();
      var keys = response.CacheItemDependencies.Cast<object>().Select(k => k?.ToString()).Where(k => k != null).ToArray();
      var others = response.CacheDependencies.Cast<CacheDependency>().Where(d => d != null).ToArray();
      CacheDependency dependency = files.Length > 0 || keys.Length > 0 ? new CacheDependency(files, keys) : null;
      if (others.Length == 0) return dependency;
      var agg = new AggregateCacheDependency();
      if (dependency != null) agg.Add(dependency);
      agg.Add(others);
      return agg;
    }

    static string ResolveFile(string file) {
      if (string.IsNullOrEmpty(file)) return null;
      // Response.AddFileDependency takes physical file names; only an app-relative "~/" name is mapped.
      return file.StartsWith('~') ? HostingEnvironment.MapPath(file) ?? file : file;
    }

    // The response body so far, as one MemoryResponseElement (4.8 returned its internal buffer list, which callers treated as opaque).
    public static ArrayList GetContentBuffers(HttpResponse response) {
      ArgumentNullException.ThrowIfNull(response);
      try { response.Output.Flush(); } catch (ObjectDisposedException) { }
      var body = response.Response.HttpContext.Features.Get<IHttpResponseCaptureFeature>()?.GetBufferedContent() ?? Array.Empty<byte>();
      return new ArrayList { new MemoryResponseElement(body, body.Length) };
    }

    // Replaces the response body with the given buffers (ResponseElements or byte arrays).
    public static void SetContentBuffers(HttpResponse response, ArrayList buffers) {
      ArgumentNullException.ThrowIfNull(response);
      ArgumentNullException.ThrowIfNull(buffers);
      response.ClearContent();
      var context = HttpContext.Current;
      foreach (var b in buffers) WriteElement(response, context, b);
    }

    internal static void WriteElement(HttpResponse response, HttpContext context, object element) {
      switch (element) {
        case MemoryResponseElement m: response.OutputStream.Write(m.Buffer, 0, checked((int)m.Length)); break;
        case byte[] bytes: response.OutputStream.Write(bytes, 0, bytes.Length); break;
        case FileResponseElement f: {
          using var fs = new FileStream(f.Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
          fs.Seek(f.Offset, SeekOrigin.Begin);
          var buffer = new byte[81920];
          for (long left = f.Length; left > 0;) {
            int n = fs.Read(buffer, 0, (int)Math.Min(buffer.Length, left));
            if (n <= 0) break;
            response.OutputStream.Write(buffer, 0, n);
            left -= n;
          }
          break;
        }
        case SubstitutionResponseElement s: {
          var text = s.Callback(context);
          if (!string.IsNullOrEmpty(text)) {
            var bytes = response.ContentEncoding.GetBytes(text);
            response.OutputStream.Write(bytes, 0, bytes.Length);
          }
          break;
        }
        case null: break;
        default: throw new ArgumentException(CachingSR.OutputCacheExtensibility_CantSerializeDeserializeType);
      }
    }

    public static IEnumerable<KeyValuePair<HttpCacheValidateHandler, object>> GetValidationCallbacks(HttpResponse response) {
      ArgumentNullException.ThrowIfNull(response);
      return new List<KeyValuePair<HttpCacheValidateHandler, object>>(response.Cache.ValidationCallbacks);
    }
  }

  internal static class CachingSR {
    internal const string Provider_must_implement_type = "Provider must implement the class '{0}'.";
    internal const string Def_provider_not_found = "Default provider not found";
    internal const string Missing_required_attribute = "The '{0}' attribute must be specified on the '{1}' tag.";
    internal const string Provider_Not_Found = "Provider '{0}' was not found.";
    internal const string GetOutputCacheProviderName_Invalid = "HttpApplication.GetOutputCacheProviderName returned '{0}', but the provider was not found.";
    internal const string OutputCacheExtensibility_CantSerializeDeserializeType = "The provided parameter is not of a supported type for serialization and/or deserialization.";
    internal const string Provider_does_not_support_policy_for_responses = "When using a custom output cache provider like '{0}', only the following expiration policies and cache features are supported:  file dependencies, absolute expirations, static validation callbacks and static substitution callbacks.";
    internal const string Cache_dependency_used_more_that_once = "An attempt was made to reference a CacheDependency object from more than one Cache entry.";
    internal const string Database_not_enabled_for_notification = "The database '{0}' is not enabled for SQL cache notification.\r\n\r\nTo enable a database for SQL cache notification, please use the System.Web.Caching.SqlCacheDependencyAdmin.EnableNotifications method, or the command line tool aspnet_regsql. To use the tool, please run 'aspnet_regsql.exe -?' for more information.";
    internal const string Table_not_enabled_for_notification = "The '{0}' table in the database '{1}' is not enabled for SQL cache notification.\r\n\r\nPlease make sure the table exists, and the table name used for cache dependency matches exactly the table name used in cache notification registration.\r\n\r\nTo enable a table for SQL cache notification, please use SqlCacheDependencyAdmin.EnableTableForNotifications method, or the command line tool aspnet_regsql. To use the tool, please run 'aspnet_regsql.exe -?' for more information.\r\n\r\nTo get a list of enabled tables in the database, please use SqlCacheDependencyManager.GetTablesEnabledForNotifications method, or the command line tool aspnet_regsql.";

    internal static string Format(string format, params object[] args) => string.Format(System.Globalization.CultureInfo.CurrentCulture, format, args);
  }
}
