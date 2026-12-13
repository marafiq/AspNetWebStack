// Pieces of 4.8's startup: PreApplicationStartMethod, dynamic module registration, MIME types, and the Microsoft.Web.Infrastructure helpers.
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.StaticFiles;

namespace System.Web {
  [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
  public sealed class PreApplicationStartMethodAttribute : Attribute {
    public PreApplicationStartMethodAttribute(Type type, string methodName) { Type = type; MethodName = methodName; }
    public Type Type { get; }
    public string MethodName { get; }
  }

  public static class MimeMapping {
    static readonly FileExtensionContentTypeProvider _provider = new();
    public static string GetMimeMapping(string fileName) {
      ArgumentNullException.ThrowIfNull(fileName);
      return _provider.TryGetContentType(fileName, out var t) ? t : "application/octet-stream";
    }
  }
}

namespace System.Web.Net10 {
  // What 4.8's runtime kept for the host: modules registered from PreApplicationStart code, the application type.
  public static class HostState {
    public static readonly List<Type> DynamicModules = new();
    public static Type GlobalAsaxType { get => Compilation.BuildManager.GlobalAsaxType; set => Compilation.BuildManager.GlobalAsaxType = value; }
  }
}

namespace Microsoft.Web.Infrastructure.DynamicModuleHelper {
  public static class DynamicModuleUtility {
    public static void RegisterModule(Type moduleType) { lock (System.Web.Net10.HostState.DynamicModules) System.Web.Net10.HostState.DynamicModules.Add(moduleType); }
  }
}

namespace Microsoft.Web.Infrastructure.DynamicValidationHelper {
  public static class ValidationUtility {
    // ASP.NET Core does not validate request input, so there is nothing to defer.
    public static void EnableDynamicValidation(System.Web.HttpContext context) { }
    public static void GetUnvalidatedCollections(System.Web.HttpContext context, out Func<System.Collections.Specialized.NameValueCollection> formGetter, out Func<System.Collections.Specialized.NameValueCollection> queryStringGetter) {
      formGetter = () => context.Request.Unvalidated.Form; queryStringGetter = () => context.Request.Unvalidated.QueryString;
    }
    public static bool? IsValidationEnabled(System.Web.HttpContext context) => false;
  }
}

namespace Microsoft.Web.Infrastructure {
  public static class HttpContextHelper {
    public static void ExecuteInNullContext(Action action) {
      var saved = System.Web.HttpContext.Current;
      try { System.Web.HttpContext.Current = null; action(); } finally { System.Web.HttpContext.Current = saved; }
    }
  }
  public static class InfrastructureHelper {
    public static void UnloadAppDomain() => Environment.Exit(0);
    // 4.8: CodeDomProvider.IsDefinedExtension, over .NET Framework's built-in CodeDOM compilers (C#, VB, JScript, J#, C++).
    static readonly string[] s_codeDomExtensions = { ".cs", "cs", ".vb", "vb", ".js", "js", ".jsl", "jsl", ".java", "java", ".h", "h" };
    public static bool IsCodeDomDefinedExtension(string extension) => Array.Exists(s_codeDomExtensions, e => string.Equals(e, extension, StringComparison.OrdinalIgnoreCase));
  }
}

namespace System.Web.Net10 {
  // Registered first. 4.8 initialized modules during the first request, so Init code may read application.Context; give it that request.
  public sealed class ContextDuringInitModule : IHttpModule {
    static readonly Reflection.PropertyInfo _context = typeof(HttpApplication).GetProperty(nameof(HttpApplication.Context));
    public void Init(HttpApplication application) {
      var current = HttpContext.Current;
      if (current != null) _context.GetSetMethod(true)?.Invoke(application, new object[] { current });
    }
    public void Dispose() { }
  }
}
