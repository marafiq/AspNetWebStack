// In-memory C# compilation for views and other build-provider output. Compiles against everything the app has loaded,
// plus the runtime's own reference set (mscorlib, netstandard and the rest), so .NET Framework-built app assemblies unify.
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Loader;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace System.Web.Compilation {
  internal static class RoslynCompiler {
    static readonly Dictionary<string, MetadataReference> _refCache = new(StringComparer.OrdinalIgnoreCase);
    static int _counter;

    static IEnumerable<MetadataReference> References(IEnumerable<Assembly> extra) {
      var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
      var runtimeDir = Path.GetDirectoryName(typeof(object).Assembly.Location);
      foreach (var f in Directory.EnumerateFiles(runtimeDir, "*.dll")) paths.Add(f);
      foreach (var a in AppDomain.CurrentDomain.GetAssemblies().Concat(extra))
        if (!a.IsDynamic && !string.IsNullOrEmpty(a.Location)) paths.Add(a.Location);
      // Same simple name twice (e.g. the facade System.Web.dll in the runtime folder and ours): keep the loaded one.
      var loaded = AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location)).Select(a => a.Location).ToHashSet(StringComparer.OrdinalIgnoreCase);
      var byName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
      foreach (var p in paths) {
        var n = Path.GetFileNameWithoutExtension(p);
        if (!byName.TryGetValue(n, out var cur) || (loaded.Contains(p) && !loaded.Contains(cur))) byName[n] = p;
      }
      lock (_refCache)
        foreach (var p in byName.Values) {
          if (!_refCache.TryGetValue(p, out var r)) {
            try { r = MetadataReference.CreateFromFile(p); } catch { continue; }
            if (!IsManaged(p)) continue;
            _refCache[p] = r;
          }
          yield return r;
        }
    }
    static bool IsManaged(string p) { try { AssemblyName.GetAssemblyName(p); return true; } catch { return false; } }

    public static CompilerResults Compile(string virtualPath, List<string> sources, IEnumerable<Assembly> extraRefs, CompilerParameters parameters) {
      var parse = new CSharpParseOptions(LanguageVersion.Latest);
      var trees = sources.Select((s, i) => CSharpSyntaxTree.ParseText(Microsoft.CodeAnalysis.Text.SourceText.From(s, System.Text.Encoding.UTF8), parse, path: virtualPath + (i == 0 ? "" : "#" + i)));
      var name = "App_Web_" + Path.GetFileNameWithoutExtension(virtualPath).Replace('.', '_') + "_" + Threading.Interlocked.Increment(ref _counter);
      var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Release,
          allowUnsafe: true, assemblyIdentityComparer: DesktopAssemblyIdentityComparer.Default)
        .WithSpecificDiagnosticOptions(new Dictionary<string, ReportDiagnostic> { ["CS1701"] = ReportDiagnostic.Suppress, ["CS1702"] = ReportDiagnostic.Suppress, ["CS1705"] = ReportDiagnostic.Suppress });
      var compilation = CSharpCompilation.Create(name, trees, References(extraRefs), options);
      using var pe = new MemoryStream();
      using var pdb = new MemoryStream();
      var emit = compilation.Emit(pe, pdb);
      var results = new CompilerResults(new TempFileCollection(BuildManager.CodegenDirectory, false));
      foreach (var d in emit.Diagnostics.Where(d => d.Severity >= DiagnosticSeverity.Warning)) {
        var span = d.Location.GetMappedLineSpan();
        results.Errors.Add(new CompilerError(span.Path, span.StartLinePosition.Line + 1, span.StartLinePosition.Character + 1, d.Id, d.GetMessage()) { IsWarning = d.Severity == DiagnosticSeverity.Warning });
      }
      if (emit.Success) {
        pe.Position = 0; pdb.Position = 0;
        var postProcessorType = AssemblyPostProcessorType();
        if (postProcessorType != null) {
          // <compilation assemblyPostProcessorType>: as 4.8's AssemblyBuilder, let it change the assembly file before it is loaded.
          var path = Path.Combine(BuildManager.CodegenDirectory, name + ".dll");
          File.WriteAllBytes(path, pe.ToArray());
          File.WriteAllBytes(Path.ChangeExtension(path, ".pdb"), pdb.ToArray());
          using (var postProcessor = (IAssemblyPostProcessor)(HttpRuntime.WebObjectActivator?.GetService(postProcessorType) ?? Activator.CreateInstance(postProcessorType))) {
            postProcessor.PostProcessAssembly(path);
          }
          results.PathToAssembly = path;
          results.CompiledAssembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(path);
        }
        else {
          results.CompiledAssembly = AssemblyLoadContext.Default.LoadFromStream(pe, pdb);
        }
      }
      return results;
    }

    static Type AssemblyPostProcessorType() {
      var section = System.Web.Configuration.WebConfigurationManager.GetWebApplicationSection("system.web/compilation") as System.Web.Configuration.CompilationSection;
      var typeName = section?.AssemblyPostProcessorType;
      if (string.IsNullOrEmpty(typeName)) return null;
      var type = System.Web.Configuration.ConfigUtil.GetType(typeName, "assemblyPostProcessorType", section);
      System.Web.Configuration.ConfigUtil.CheckAssignableType(typeof(IAssemblyPostProcessor), type, section, "assemblyPostProcessorType");
      return type;
    }
  }
}
