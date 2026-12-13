// 4.8's MapPathBasedVirtualPathProvider: virtual paths are files and folders under the application root.
using System.Collections;
using System.IO;
using System.Linq;
using System.Web.Hosting;

namespace System.Web.Net10 {
  public sealed class MapPathVirtualPathProvider : VirtualPathProvider {
    static string Map(string vp) => HostingEnvironment.MapPath(VirtualPathUtility.ToAbsolute(vp)) is { } p ? Microsoft.AspNetCore.SystemWebAdapters.CaseInsensitivePath.Resolve(p) : null;
    public override bool FileExists(string virtualPath) { var p = Map(virtualPath); return p != null && File.Exists(p); }
    public override bool DirectoryExists(string virtualDir) { var p = Map(virtualDir); return p != null && Directory.Exists(p); }
    public override VirtualFile GetFile(string virtualPath) => new PhysicalFile(VirtualPathUtility.ToAbsolute(virtualPath));
    public override VirtualDirectory GetDirectory(string virtualDir) => new PhysicalDirectory(VirtualPathUtility.AppendTrailingSlash(VirtualPathUtility.ToAbsolute(virtualDir)));
    public override string GetFileHash(string virtualPath, IEnumerable virtualPathDependencies) {
      long h = 17;
      foreach (string d in virtualPathDependencies) { var p = Map(d); if (p != null && File.Exists(p)) h = h * 31 + File.GetLastWriteTimeUtc(p).Ticks + new FileInfo(p).Length; }
      return h.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
    public override Caching.CacheDependency GetCacheDependency(string virtualPath, IEnumerable virtualPathDependencies, DateTime utcStart) => null;

    sealed class PhysicalFile(string vp) : VirtualFile(vp) { public override Stream Open() => File.OpenRead(Map(VirtualPath)); }
    sealed class PhysicalDirectory(string vp) : VirtualDirectory(vp) {
      string P => Map(VirtualPath);
      public override IEnumerable Directories => Microsoft.AspNetCore.SystemWebAdapters.CaseInsensitivePath.SortedDirectories(P).Select(d => new PhysicalDirectory(VirtualPath + Path.GetFileName(d) + "/")).ToList();
      public override IEnumerable Files => Microsoft.AspNetCore.SystemWebAdapters.CaseInsensitivePath.SortedFiles(P).Select(f => new PhysicalFile(VirtualPath + Path.GetFileName(f))).ToList();
      public override IEnumerable Children => ((IEnumerable)Directories).Cast<object>().Concat(((IEnumerable)Files).Cast<object>()).ToList();
    }
  }
}
