// App_GlobalResources and App_LocalResources, read by the default ResourceProviderFactory (ResXResourceProviderFactory) behind
// HttpContext.GetGlobalResourceObject / GetLocalResourceObject, as 4.8's ResXResourceProviderFactory read the compiled resources.
// 4.8 compiles each .resx into a satellite resource; here the .resx XML is read directly, with the same culture fallback
// (Strings.fr-CA.resx, then Strings.fr.resx, then Strings.resx).
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Resources;
using System.Web.Hosting;
using System.Xml.Linq;

namespace System.Web.Net10 {
  internal static class AppResources {
    static readonly ConcurrentDictionary<string, Dictionary<string, object>> _files = new(StringComparer.OrdinalIgnoreCase);

    internal static object GetGlobal(string classKey, string resourceKey, CultureInfo culture) {
      var root = HostingEnvironment.ApplicationPhysicalPath;
      if (root == null) return null;
      var dir = CaseInsensitive(Path.Combine(root, "App_GlobalResources"));
      // 4.8: no App_GlobalResources means no resources assembly, and the provider returns null.
      if (!Directory.Exists(dir)) return null;
      var value = Lookup(dir, classKey, resourceKey, culture, out var classFound);
      // 4.8's ResourceManager fails when the resource class does not exist, and returns null for a missing key in an existing class.
      if (!classFound) throw MissingClass(classKey);
      return value;
    }

    // virtualPath is the page or view, e.g. ~/Views/Home/Index.cshtml; its resources live in App_LocalResources beside it.
    internal static object GetLocal(string virtualPath, string resourceKey, CultureInfo culture) {
      var dir = LocalDirectory(virtualPath);
      // 4.8's LocalResXResourceProvider: no local resources assembly for the folder is an error.
      if (dir == null) throw new InvalidOperationException(Compilation.CompilationSR.ResourceExpresionBuilder_PageResourceNotFound);
      var fileName = VirtualPathUtility.GetFileName(virtualPath);
      var value = Lookup(dir, fileName, resourceKey, culture, out var found);
      // The folder has resources, but none for this page: 4.8's ResourceManager found no neutral resources and failed.
      if (!found) throw MissingClass(fileName);
      return value;
    }

    // The neutral (culture-less) entries of a page's local resources, as 4.8's LocalResXResourceProvider.ResourceReader enumerated
    // them; null when the page has none.
    internal static IDictionary<string, object> GetLocalNeutral(string virtualPath) {
      var dir = LocalDirectory(virtualPath);
      if (dir == null) return null;
      var file = CaseInsensitive(Path.Combine(dir, VirtualPathUtility.GetFileName(virtualPath) + ".resx"));
      return File.Exists(file) ? Load(file) : null;
    }

    // App_LocalResources/DataAnnotation.Localization*.resx at the application root (4.7.2's ResourceFileStringLocalizerProvider).
    internal static object GetAppLocal(string baseName, string resourceKey, CultureInfo culture, out bool found) {
      found = false;
      var root = HostingEnvironment.ApplicationPhysicalPath;
      if (root == null) return null;
      return Lookup(Path.Combine(root, "App_LocalResources"), baseName, resourceKey, culture, out found);
    }

    // The App_LocalResources folder beside virtualPath, if it holds any .resx (4.8 builds a local resources assembly only then).
    static string LocalDirectory(string virtualPath) {
      string physical;
      try {
        physical = HostingEnvironment.MapPath(VirtualPathUtility.GetDirectory(VirtualPathUtility.ToAppRelative(virtualPath)));
      }
      catch (ArgumentException) { return null; }
      catch (HttpException) { return null; }
      if (physical == null) return null;
      var dir = CaseInsensitive(Path.Combine(physical, "App_LocalResources"));
      if (!Directory.Exists(dir)) return null;
      using var e = Directory.EnumerateFiles(dir, "*.resx").GetEnumerator();
      return e.MoveNext() ? dir : null;
    }

    static MissingManifestResourceException MissingClass(string baseName) =>
      new($"Could not find any resources appropriate for the specified culture or the neutral culture.  Make sure \"{baseName}.resources\" was correctly embedded or linked into the application resources at compile time, or that all the satellite assemblies required are loadable and fully signed.");

    static string CaseInsensitive(string path) => Microsoft.AspNetCore.SystemWebAdapters.CaseInsensitivePath.Resolve(path);

    static object Lookup(string dir, string baseName, string key, CultureInfo culture, out bool anyFile) {
      anyFile = false;
      dir = CaseInsensitive(dir);
      if (!Directory.Exists(dir)) return null;
      for (var c = culture ?? CultureInfo.CurrentUICulture; ; c = c.Parent) {
        var name = string.IsNullOrEmpty(c.Name) ? baseName + ".resx" : baseName + "." + c.Name + ".resx";
        var file = CaseInsensitive(Path.Combine(dir, name));
        if (File.Exists(file)) {
          anyFile = true;
          if (Load(file).TryGetValue(key, out var value)) return value;
        }
        if (string.IsNullOrEmpty(c.Name)) break;
      }
      return null;
    }

    static Dictionary<string, object> Load(string file) => _files.GetOrAdd(file + "|" + File.GetLastWriteTimeUtc(file).Ticks, _ => {
      var d = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
      foreach (var data in XDocument.Load(file).Root.Elements("data")) {
        // String entries only; typed entries (images, ResXFileRef) need System.Windows.Forms and are left out.
        if (data.Attribute("type") != null || data.Attribute("mimetype") != null) continue;
        d[(string)data.Attribute("name")] = (string)data.Element("value") ?? "";
      }
      return d;
    });
  }
}
