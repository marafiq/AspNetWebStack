// The 4.8 build system (BuildManager, BuildProvider, AssemblyBuilder) on .NET 10.
// Build providers registered by libraries (Razor's RazorBuildProvider, MVC's own) run exactly as on 4.8: they produce a CodeDOM tree,
// CodeDOM turns it into C#, and Roslyn compiles it in memory. Compiled types are cached per virtual path and rebuilt when the file changes.
using System.CodeDom;
using System.CodeDom.Compiler;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Versioning;
using System.Web.Hosting;
using System.Web.Util;
using Microsoft.CSharp;

namespace System.Web.Compilation {
  public sealed class CompilerType {
    internal CompilerType(Type codeDomProviderType, CompilerParameters compilerParameters) {
      CodeDomProviderType = codeDomProviderType; CompilerParameters = compilerParameters ?? new CompilerParameters();
    }
    public Type CodeDomProviderType { get; }
    public CompilerParameters CompilerParameters { get; }
    public override int GetHashCode() => CodeDomProviderType.GetHashCode();
    public override bool Equals(object o) => o is CompilerType c && c.CodeDomProviderType == CodeDomProviderType;
  }

  public abstract class BuildProvider {
    // The Razor and other providers register themselves.
    internal static readonly ConcurrentDictionary<string, Type> Registered = new(StringComparer.OrdinalIgnoreCase);
    string _virtualPath;
    protected BuildProvider() { }
    internal void SetVirtualPath(string virtualPath) => _virtualPath = virtualPath;
    public virtual CompilerType CodeCompilerType => null;
    public virtual ICollection VirtualPathDependencies => new[] { _virtualPath };
    protected internal string VirtualPath => _virtualPath;
    protected ICollection ReferencedAssemblies => BuildManager.GetReferencedAssemblies();
    public virtual void GenerateCode(AssemblyBuilder assemblyBuilder) { }
    public virtual Type GetGeneratedType(CompilerResults results) => null;
    public virtual string GetCustomString(CompilerResults results) => null;
    public virtual BuildProviderResultFlags GetResultFlags(CompilerResults results) => BuildProviderResultFlags.Default;
    public virtual void ProcessCompileErrors(CompilerResults results) { }
    protected Stream OpenStream() => OpenStream(_virtualPath);
    protected Stream OpenStream(string virtualPath) => VirtualPathProvider.OpenFile(virtualPath);
    protected TextReader OpenReader() => OpenReader(_virtualPath);
    protected TextReader OpenReader(string virtualPath) => new StreamReader(OpenStream(virtualPath));
    public static void RegisterBuildProvider(string extension, Type providerType) => Registered[extension] = providerType;
    protected CompilerType GetDefaultCompilerTypeForLanguage(string language) => BuildManager.CSharpCompilerType();
    protected CompilerType GetDefaultCompilerType() => BuildManager.CSharpCompilerType();
    protected internal virtual CodeCompileUnit GetCodeCompileUnit(out IDictionary linePragmasTable) { linePragmasTable = null; return null; }
  }

  public class AssemblyBuilder {
    internal readonly List<CodeCompileUnit> Units = new();
    internal readonly List<string> Sources = new();
    internal readonly List<Assembly> References = new();
    internal AssemblyBuilder(CodeDomProvider provider) => CodeDomProvider = provider;
    public CodeDomProvider CodeDomProvider { get; }
    public void AddAssemblyReference(Assembly a) => References.Add(a);
    public TextWriter CreateCodeFile(BuildProvider buildProvider) => new SourceWriter(Sources);
    public void AddCodeCompileUnit(BuildProvider buildProvider, CodeCompileUnit compileUnit) => Units.Add(compileUnit);
    public void GenerateTypeFactory(string typeName) { }
    public Stream CreateEmbeddedResource(BuildProvider buildProvider, string name) => new MemoryStream();
    public string GetTempFilePhysicalPath(string extension) => Path.Combine(BuildManager.CodegenDirectory, Guid.NewGuid().ToString("N") + "." + extension.TrimStart('.'));
    sealed class SourceWriter(List<string> sink) : StringWriter { protected override void Dispose(bool disposing) { if (disposing) sink.Add(ToString()); base.Dispose(disposing); } }
  }

  internal enum PreStartInitStage { BeforePreStartInit, DuringPreStartInit, AfterPreStartInit }

  public sealed class BuildManager {
    sealed record Entry(Type Type, Assembly Assembly, string CustomString, DateTime Stamp);
    static readonly ConcurrentDictionary<string, Entry> _compiled = new(StringComparer.OrdinalIgnoreCase);
    static readonly List<Assembly> _added = new();
    static readonly object _buildLock = new();
    internal static Type GlobalAsaxType;
    // 4.8's BuildManager.PreStartInitStage: the host moves it on around the PreApplicationStart methods.
    internal static PreStartInitStage PreStartInitStage = PreStartInitStage.BeforePreStartInit;
    internal static string CodegenDirectory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "mvc6-codegen", Environment.ProcessId.ToString())).FullName;

    BuildManager() { }
    internal static CompilerType CSharpCompilerType() => new(typeof(CSharpCodeProvider), new CompilerParameters());

    public static IList CodeAssemblies => Array.Empty<Assembly>();
    public static bool? BatchCompilationEnabled { get; set; }
    public static bool IsPrecompiledApp => false;
    public static bool IsUpdatablePrecompiledApp => false;
    public static FrameworkName TargetFramework => new(".NETFramework,Version=v4.8");
    public static void AddReferencedAssembly(Assembly assembly) { lock (_added) _added.Add(assembly); }

    // 4.8 returns the bin assemblies plus those in <compilation><assemblies>. Here: every assembly the app loaded that isn't part of .NET itself.
    public static ICollection GetReferencedAssemblies() {
      var list = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && !IsFrameworkAssembly(a)).ToList();
      lock (_added) foreach (var a in _added) if (!list.Contains(a)) list.Add(a);
      return list;
    }
    static bool IsFrameworkAssembly(Assembly a) {
      var n = a.GetName().Name;
      return n.StartsWith("System.", StringComparison.Ordinal) && !n.StartsWith("System.Web", StringComparison.Ordinal) || n == "System" || n == "mscorlib" || n == "netstandard"
          || n.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) || n.StartsWith("Microsoft.Extensions", StringComparison.Ordinal)
          || n.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal) || n.StartsWith("Microsoft.Win32", StringComparison.Ordinal) || n == "Microsoft.CSharp" || n == "Microsoft.VisualBasic";
    }
    public static void AddCompilationDependency(string dependency) { }
    public static Type GetType(string typeName, bool throwOnError) => GetType(typeName, throwOnError, false);
    public static Type GetType(string typeName, bool throwOnError, bool ignoreCase) {
      var t = Type.GetType(typeName, false, ignoreCase);
      if (t == null) foreach (Assembly a in GetReferencedAssemblies()) { t = a.GetType(typeName, false, ignoreCase); if (t != null) break; }
      if (t == null && throwOnError) throw new HttpException($"Could not load type '{typeName}'.");
      return t;
    }
    public static Type GetGlobalAsaxType() => GlobalAsaxType ?? typeof(HttpApplication);
    public static ICollection GetVirtualPathDependencies(string virtualPath) => new[] { virtualPath };
    public static Type GetCompiledType(string virtualPath) => Compile(virtualPath, true).Type;
    public static object CreateInstanceFromVirtualPath(string virtualPath, Type requiredBaseType) {
      var t = GetCompiledType(virtualPath);
      if (requiredBaseType != null && !requiredBaseType.IsAssignableFrom(t)) throw new HttpException($"'{virtualPath}' is not allowed here because it does not extend class '{requiredBaseType.FullName}'.");
      return Activator.CreateInstance(t);
    }
    public static IWebObjectFactory GetObjectFactory(string virtualPath, bool throwIfNotFound) {
      var e = Compile(virtualPath, throwIfNotFound);
      return e?.Type == null ? null : new ActivatorFactory(e.Type);
    }
    public static Assembly GetCompiledAssembly(string virtualPath) => Compile(virtualPath, true).Assembly;
    public static string GetCompiledCustomString(string virtualPath) => Compile(virtualPath, true).CustomString;
    public static BuildDependencySet GetCachedBuildDependencySet(HttpContext context, string virtualPath) => null;
    public static BuildDependencySet GetCachedBuildDependencySet(HttpContext context, string virtualPath, bool ensureIsUpToDate) => null;
    public static Stream CreateCachedFile(string fileName) => File.Create(Path.Combine(CodegenDirectory, fileName));
    public static Stream ReadCachedFile(string fileName) { var p = Path.Combine(CodegenDirectory, fileName); return File.Exists(p) ? File.OpenRead(p) : null; }

    sealed class ActivatorFactory(Type t) : IWebObjectFactory { public object CreateInstance() => Activator.CreateInstance(t); }

    static Entry Compile(string virtualPath, bool throwIfNotFound) {
      virtualPath = VirtualPathUtility.ToAbsolute(virtualPath);
      var vpp = HostingEnvironment.VirtualPathProvider;
      if (vpp != null && !vpp.FileExists(virtualPath)) {
        if (!throwIfNotFound) return null;
        throw new HttpException(404, $"The file '{virtualPath}' does not exist.");
      }
      var stamp = File.GetLastWriteTimeUtc(HostingEnvironment.MapPath(virtualPath));
      if (_compiled.TryGetValue(virtualPath, out var hit) && hit.Stamp == stamp) return hit;
      lock (_buildLock) {
        if (_compiled.TryGetValue(virtualPath, out hit) && hit.Stamp == stamp) return hit;
        var ext = Path.GetExtension(virtualPath);
        if (!BuildProvider.Registered.TryGetValue(ext, out var providerType))
          throw new HttpException(404, $"There is no build provider registered for the extension '{ext}'.");
        var provider = (BuildProvider)Activator.CreateInstance(providerType);
        provider.SetVirtualPath(virtualPath);
        var compilerType = provider.CodeCompilerType ?? CSharpCompilerType();
        var codeDom = (CodeDomProvider)Activator.CreateInstance(compilerType.CodeDomProviderType);
        var builder = new AssemblyBuilder(codeDom);
        provider.GenerateCode(builder);
        var sources = new List<string>(builder.Sources);
        foreach (var unit in builder.Units) {
          using var w = new StringWriter();
          codeDom.GenerateCodeFromCompileUnit(unit, w, new CodeGeneratorOptions { BlankLinesBetweenMembers = false });
          sources.Add(w.ToString());
        }
        var sw = Diagnostics.Stopwatch.StartNew();
        if (Net10.Trace.On) Console.Error.WriteLine($"[mvc6] compile {virtualPath} ...");
        var results = RoslynCompiler.Compile(virtualPath, sources, builder.References, compilerType.CompilerParameters);
        if (Net10.Trace.On) Console.Error.WriteLine($"[mvc6] compiled {virtualPath} in {sw.ElapsedMilliseconds} ms");
        if (results.Errors.HasErrors) {
          provider.ProcessCompileErrors(results);
          throw new HttpCompileException(results, sources.FirstOrDefault());
        }
        var entry = new Entry(provider.GetGeneratedType(results), results.CompiledAssembly, provider.GetCustomString(results), stamp);
        _compiled[virtualPath] = entry;
        return entry;
      }
    }
  }
}

namespace System.Web.Net10 {
  internal static class Trace { internal static readonly bool On = Environment.GetEnvironmentVariable("MVC6_TRACE") == "1"; }
}
