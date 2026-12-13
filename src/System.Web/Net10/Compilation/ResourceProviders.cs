// 4.8's resource provider model (Compilation/IResourceProvider.cs, IImplicitResourceProvider.cs, ResourceProviderFactory.cs,
// DesignTimeResourceProviderFactoryAttribute.cs, ResourceExpressionBuilder.cs). HttpContext.GetGlobalResourceObject and
// GetLocalResourceObject go through ResourceExpressionBuilder as in 4.8: the factory named by <globalization
// resourceProviderFactoryType> if there is one, otherwise the default ResXResourceProviderFactory, whose providers read the
// App_GlobalResources / App_LocalResources .resx files (System.Web.Net10.AppResources) where 4.8 read the compiled resources
// assemblies. Providers are cached per class key / virtual path for the life of the application, as 4.8 cached them in the
// internal cache. ResourceExpressionBuilder.GetCodeExpression builds 4.8's CodeDom; EvaluateExpression needs a BoundPropertyEntry,
// which only the Web Forms parser makes and which is a stub here.
#nullable disable
using System.CodeDom;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Resources;
using System.Web.Configuration;
using System.Web.Net10;
using System.Web.UI;

namespace System.Web.Compilation {
  public interface IResourceProvider {
    object GetObject(string resourceKey, CultureInfo culture);

    IResourceReader ResourceReader { get; }
  }

  public interface IImplicitResourceProvider {
    object GetObject(ImplicitResourceKey key, CultureInfo culture);

    ICollection GetImplicitResourceKeys(string keyPrefix);
  }

  public sealed class ImplicitResourceKey {
    string _filter;
    string _keyPrefix;
    string _property;

    public ImplicitResourceKey() { }

    public ImplicitResourceKey(string filter, string keyPrefix, string property) {
      _filter = filter;
      _keyPrefix = keyPrefix;
      _property = property;
    }

    public string Filter { get => _filter; set => _filter = value; }

    public string KeyPrefix { get => _keyPrefix; set => _keyPrefix = value; }

    public string Property { get => _property; set => _property = value; }
  }

  // IImplicitResourceProvider on top of any IResourceProvider (meta:resourcekey support).
  internal class DefaultImplicitResourceProvider : IImplicitResourceProvider {
    readonly IResourceProvider _resourceProvider;
    IDictionary _implicitResources;
    bool _attemptedGetPageResources;

    internal DefaultImplicitResourceProvider(IResourceProvider resourceProvider) {
      _resourceProvider = resourceProvider;
    }

    public virtual object GetObject(ImplicitResourceKey entry, CultureInfo culture) => _resourceProvider.GetObject(ConstructFullKey(entry), culture);

    public virtual ICollection GetImplicitResourceKeys(string keyPrefix) {
      EnsureGetPageResources();
      if (_implicitResources == null) return null;
      return (ICollection)_implicitResources[keyPrefix];
    }

    internal void EnsureGetPageResources() {
      if (_attemptedGetPageResources) return;
      _attemptedGetPageResources = true;

      IResourceReader resourceReader = _resourceProvider.ResourceReader;
      if (resourceReader == null) return;

      _implicitResources = new Hashtable(StringComparer.OrdinalIgnoreCase);
      foreach (DictionaryEntry entry in resourceReader) {
        ImplicitResourceKey implicitResKey = ParseFullKey((string)entry.Key);
        if (implicitResKey == null) continue;

        ArrayList controlResources = (ArrayList)_implicitResources[implicitResKey.KeyPrefix];
        if (controlResources == null) {
          controlResources = new ArrayList();
          _implicitResources[implicitResKey.KeyPrefix] = controlResources;
        }
        controlResources.Add(implicitResKey);
      }
    }

    static ImplicitResourceKey ParseFullKey(string key) {
      string filter = string.Empty;
      if (key.IndexOf(':') > 0) {
        string[] parts = key.Split(':');
        if (parts.Length > 2) return null;
        filter = parts[0];
        key = parts[1];
      }

      int periodIndex = key.IndexOf('.');
      if (periodIndex <= 0) return null;

      return new ImplicitResourceKey { Filter = filter, KeyPrefix = key.Substring(0, periodIndex), Property = key.Substring(periodIndex + 1) };
    }

    static string ConstructFullKey(ImplicitResourceKey entry) {
      string key = entry.KeyPrefix + "." + entry.Property;
      if (entry.Filter.Length > 0) key = entry.Filter + ":" + key;
      return key;
    }
  }

  public abstract class ResourceProviderFactory {
    protected ResourceProviderFactory() { }

    public abstract IResourceProvider CreateGlobalResourceProvider(string classKey);

    public abstract IResourceProvider CreateLocalResourceProvider(string virtualPath);
  }

  // 4.8's default factory over ResourceManager-based providers; here over the .resx files (AppResources).
  internal class ResXResourceProviderFactory : ResourceProviderFactory {
    public override IResourceProvider CreateGlobalResourceProvider(string classKey) => new GlobalResXResourceProvider(classKey);

    public override IResourceProvider CreateLocalResourceProvider(string virtualPath) => new LocalResXResourceProvider(virtualPath);
  }

  internal sealed class GlobalResXResourceProvider : IResourceProvider {
    readonly string _classKey;

    internal GlobalResXResourceProvider(string classKey) { _classKey = classKey; }

    public object GetObject(string resourceKey, CultureInfo culture) => AppResources.GetGlobal(_classKey, resourceKey, culture);

    // App resources don't support implicit resources, so 4.8 never needed (and refused) the reader.
    public IResourceReader ResourceReader => throw new NotSupportedException();
  }

  internal sealed class LocalResXResourceProvider : IResourceProvider {
    readonly string _virtualPath;

    internal LocalResXResourceProvider(string virtualPath) { _virtualPath = virtualPath; }

    public object GetObject(string resourceKey, CultureInfo culture) => AppResources.GetLocal(_virtualPath, resourceKey, culture);

    public IResourceReader ResourceReader => AppResources.GetLocalNeutral(_virtualPath) is { } entries ? new DictionaryResourceReader(entries) : null;
  }

  // An IResourceReader over the neutral .resx entries (4.8 returned a ResourceReader over the page's compiled .resources stream).
  internal sealed class DictionaryResourceReader : IResourceReader {
    readonly IDictionary<string, object> _entries;

    internal DictionaryResourceReader(IDictionary<string, object> entries) { _entries = entries; }

    public IDictionaryEnumerator GetEnumerator() {
      var table = new Hashtable(StringComparer.OrdinalIgnoreCase);
      foreach (var kv in _entries) table[kv.Key] = kv.Value;
      return table.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public void Close() { }

    public void Dispose() { }
  }

  [AttributeUsage(AttributeTargets.Class)]
  public sealed class DesignTimeResourceProviderFactoryAttribute : Attribute {
    readonly string _factoryTypeName;

    public DesignTimeResourceProviderFactoryAttribute(Type factoryType) {
      _factoryTypeName = factoryType.AssemblyQualifiedName;
    }

    public DesignTimeResourceProviderFactoryAttribute(string factoryTypeName) {
      _factoryTypeName = factoryTypeName;
    }

    public string FactoryTypeName => _factoryTypeName;

    public override bool IsDefaultAttribute() => _factoryTypeName == null;
  }

  [ExpressionPrefix("Resources")]
  [ExpressionEditor("System.Web.UI.Design.ResourceExpressionEditor, " + CompilationSR.SystemDesign)]
  public class ResourceExpressionBuilder : ExpressionBuilder {
    static ResourceProviderFactory s_resourceProviderFactory;
    // 4.8 kept the providers in the internal cache under CacheInternal.PrefixResourceProvider + class name / virtual path.
    static readonly ConcurrentDictionary<string, IResourceProvider> s_globalProviders = new(StringComparer.Ordinal);
    static readonly ConcurrentDictionary<string, IResourceProvider> s_localProviders = new(StringComparer.Ordinal);

    public ResourceExpressionBuilder() { }

    public override bool SupportsEvaluate => true;

    public static ResourceExpressionFields ParseExpression(string expression) => ParseExpressionInternal(expression);

    public override object ParseExpression(string expression, Type propertyType, ExpressionBuilderContext context) {
      ResourceExpressionFields fields = null;
      try {
        fields = ParseExpressionInternal(expression);
      }
      catch {
      }

      if (fields == null) throw new HttpException(CompilationSR.Format(CompilationSR.Invalid_res_expr, expression));

      // Check that the resource exists in the neutral culture (not possible without a virtual path, as in the designer).
      if (context.VirtualPathObject != null) {
        IResourceProvider resourceProvider = GetResourceProvider(fields, context.VirtualPathObject);
        object o = null;
        if (resourceProvider != null) {
          try {
            o = resourceProvider.GetObject(fields.ResourceKey, CultureInfo.InvariantCulture);
          }
          catch { }
        }

        if (o == null) throw new HttpException(CompilationSR.Format(CompilationSR.Res_not_found, fields.ResourceKey));
      }

      return fields;
    }

    public override CodeExpression GetCodeExpression(BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context) {
      ResourceExpressionFields fields = (ResourceExpressionFields)parsedData;
      if (fields.ClassKey.Length == 0) return GetPageResCodeExpression(fields.ResourceKey, entry);
      return GetAppResCodeExpression(fields.ClassKey, fields.ResourceKey, entry);
    }

    public override object EvaluateExpression(object target, BoundPropertyEntry entry, object parsedData, ExpressionBuilderContext context) {
      ResourceExpressionFields fields = (ResourceExpressionFields)parsedData;
      IResourceProvider resourceProvider = GetResourceProvider(fields, context.VirtualPathObject);

      if (entry.Type == typeof(string)) return GetResourceObject(resourceProvider, fields.ResourceKey, null);

      // Not a string property: convert the resource value to the property's type.
      return GetResourceObject(resourceProvider, fields.ResourceKey, null, entry.DeclaringType, entry.PropertyInfo.Name);
    }

    CodeExpression GetAppResCodeExpression(string classKey, string resourceKey, BoundPropertyEntry entry) {
      // this.GetGlobalResourceObject(classKey, resourceKey[, typeof(DeclaringType), propertyName])
      CodeMethodInvokeExpression expr = new CodeMethodInvokeExpression();
      expr.Method.TargetObject = new CodeThisReferenceExpression();
      expr.Method.MethodName = "GetGlobalResourceObject";
      expr.Parameters.Add(new CodePrimitiveExpression(classKey));
      expr.Parameters.Add(new CodePrimitiveExpression(resourceKey));
      if (entry.Type != typeof(string) && entry.Type != null) {
        expr.Parameters.Add(new CodeTypeOfExpression(entry.DeclaringType));
        expr.Parameters.Add(new CodePrimitiveExpression(entry.PropertyInfo.Name));
      }
      return expr;
    }

    CodeExpression GetPageResCodeExpression(string resourceKey, BoundPropertyEntry entry) {
      // this.GetLocalResourceObject(resourceKey[, typeof(DeclaringType), propertyName])
      CodeMethodInvokeExpression expr = new CodeMethodInvokeExpression();
      expr.Method.TargetObject = new CodeThisReferenceExpression();
      expr.Method.MethodName = "GetLocalResourceObject";
      expr.Parameters.Add(new CodePrimitiveExpression(resourceKey));
      if (entry.Type != typeof(string) && entry.Type != null) {
        expr.Parameters.Add(new CodeTypeOfExpression(entry.DeclaringType));
        expr.Parameters.Add(new CodePrimitiveExpression(entry.PropertyInfo.Name));
      }
      return expr;
    }

    internal static object GetGlobalResourceObject(string classKey, string resourceKey) => GetGlobalResourceObject(classKey, resourceKey, null, null, null);

    internal static object GetGlobalResourceObject(string classKey, string resourceKey, Type objType, string propName, CultureInfo culture) {
      IResourceProvider resourceProvider = GetGlobalResourceProvider(classKey);
      return GetResourceObject(resourceProvider, resourceKey, culture, objType, propName);
    }

    internal static object GetLocalResourceObject(string virtualPath, string resourceKey, CultureInfo culture) =>
      GetResourceObject(GetLocalResourceProvider(virtualPath), resourceKey, culture);

    internal static object GetResourceObject(IResourceProvider resourceProvider, string resourceKey, CultureInfo culture) =>
      GetResourceObject(resourceProvider, resourceKey, culture, null, null);

    internal static object GetResourceObject(IResourceProvider resourceProvider, string resourceKey, CultureInfo culture, Type objType, string propName) {
      if (resourceProvider == null) return null;

      object o = resourceProvider.GetObject(resourceKey, culture);
      if (objType == null) return o;

      // Only string values are converted.
      if (o is not string s) return o;
      return ObjectFromString(s, objType, propName);
    }

    static object ObjectFromString(string value, Type objType, string propName) {
      PropertyDescriptor pd = TypeDescriptor.GetProperties(objType)[propName];
      if (pd == null) return null;
      TypeConverter converter = pd.Converter;
      if (converter == null) return null;
      return converter.ConvertFromInvariantString(value);
    }

    // Accepted syntaxes: "resourceKey" and "classKey, resourceKey".
    static ResourceExpressionFields ParseExpressionInternal(string expression) {
      string classKey = null;
      string resourceKey = null;

      if (expression.Length == 0) return new ResourceExpressionFields(classKey, resourceKey);

      string[] parts = expression.Split(',');
      if (parts.Length > 2) return null;

      if (parts.Length == 1) {
        resourceKey = parts[0].Trim();
      }
      else {
        classKey = parts[0].Trim();
        resourceKey = parts[1].Trim();
      }
      return new ResourceExpressionFields(classKey, resourceKey);
    }

    static IResourceProvider GetResourceProvider(ResourceExpressionFields fields, string virtualPath) {
      if (fields.ClassKey.Length == 0) return GetLocalResourceProvider(virtualPath);
      return GetGlobalResourceProvider(fields.ClassKey);
    }

    static ResourceProviderFactory EnsureResourceProviderFactory() {
      if (s_resourceProviderFactory != null) return s_resourceProviderFactory;

      var globConfig = WebConfigurationManager.GetWebApplicationSection("system.web/globalization") as GlobalizationSection;
      Type t = globConfig?.ResourceProviderFactoryTypeInternal;

      // A type from config wins; otherwise the default factory.
      ResourceProviderFactory factory = t == null
        ? new ResXResourceProviderFactory()
        // 4.8's HttpRuntime.CreatePublicInstanceByWebObjectActivator.
        : (ResourceProviderFactory)(HttpRuntime.WebObjectActivator?.GetService(t) ?? Activator.CreateInstance(t));
      s_resourceProviderFactory = factory;
      return factory;
    }

    static IResourceProvider GetGlobalResourceProvider(string classKey) {
      // 4.8 keyed the cache by the resource class's full name (Resources.<classKey>).
      string cacheKey = "Resources." + classKey;
      if (s_globalProviders.TryGetValue(cacheKey, out var provider) && provider != null) return provider;

      provider = EnsureResourceProviderFactory().CreateGlobalResourceProvider(classKey);
      if (provider != null) s_globalProviders[cacheKey] = provider;
      return provider;
    }

    internal static IResourceProvider GetLocalResourceProvider(TemplateControl templateControl) => GetLocalResourceProvider(templateControl.AppRelativeVirtualPath);

    internal static IResourceProvider GetLocalResourceProvider(string virtualPath) {
      // 4.8 created a VirtualPath object here, which rejects null and empty paths.
      if (string.IsNullOrEmpty(virtualPath)) throw new ArgumentNullException(nameof(virtualPath));
      // 4.8 keyed by the virtual path string (rooted).
      string cacheKey = VirtualPathUtility.IsAppRelative(virtualPath) ? VirtualPathUtility.ToAbsolute(virtualPath) : virtualPath;
      if (s_localProviders.TryGetValue(cacheKey, out var provider) && provider != null) return provider;

      provider = EnsureResourceProviderFactory().CreateLocalResourceProvider(cacheKey);
      if (provider != null) s_localProviders[cacheKey] = provider;
      return provider;
    }

    // A ResourceExpressionFields for 'automatic' (implicit) resources, where the pieces are already known.
    internal static object GetParsedData(string resourceKey) => new ResourceExpressionFields(string.Empty, resourceKey);
  }

  public sealed class ResourceExpressionFields {
    readonly string _classKey;
    readonly string _resourceKey;

    internal ResourceExpressionFields(string classKey, string resourceKey) {
      _classKey = classKey;
      _resourceKey = resourceKey;
    }

    public string ClassKey => _classKey ?? string.Empty;

    public string ResourceKey => _resourceKey ?? string.Empty;
  }
}
