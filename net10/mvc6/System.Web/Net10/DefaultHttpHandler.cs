// 4.8's DefaultHttpHandler. In 4.8 it handed the request back to IIS (ExecuteUrl) in classic mode and threw
// PlatformNotSupportedException in the integrated pipeline. Here a handler is the end of the ASP.NET Core pipeline and cannot
// pass the request on, so BeginProcessRequest runs 4.8's own fallback for when ExecuteUrl isn't available: it calls
// OnExecuteUrlPreconditionFailure (a derived class may throw), refuses POST (405) and classic .asp (403), and serves the static
// file at OverrideExecuteUrlPath() or the request path, as 4.8's StaticFileHandler would (404 when missing; IIS's hidden
// segments and source/config extensions are never served).
#nullable disable
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Hosting;

namespace System.Web {
  public class DefaultHttpHandler : IHttpAsyncHandler {
    static readonly string[] s_blockedExtensions = { ".cs", ".vb", ".cshtml", ".vbhtml", ".config", ".asax", ".dll", ".pdb", ".csproj", ".vbproj", ".master", ".ascx", ".resx", ".asmx", ".aspx", ".ashx", ".svc" };
    static readonly string[] s_hiddenSegments = { "bin", "App_Code", "App_GlobalResources", "App_LocalResources", "App_WebReferences", "App_Data", "App_Browsers" };

    HttpContext _context;
    NameValueCollection _executeUrlHeaders;

    public DefaultHttpHandler() { }

    protected HttpContext Context => _context;

    protected NameValueCollection ExecuteUrlHeaders {
      get {
        if (_executeUrlHeaders == null && _context != null) _executeUrlHeaders = new NameValueCollection(_context.Request.Headers);
        return _executeUrlHeaders;
      }
    }

    public virtual void OnExecuteUrlPreconditionFailure() { }

    public virtual string OverrideExecuteUrlPath() => null;

    public virtual IAsyncResult BeginProcessRequest(HttpContext context, AsyncCallback callback, object state) {
      ArgumentNullException.ThrowIfNull(context);
      _context = context;
      try {
        OnExecuteUrlPreconditionFailure();
        var request = context.Request;
        if (request.HttpMethod == "POST")
          throw new HttpException(405, $"The HTTP verb {request.HttpMethod} used to access path '{request.Path}' is not allowed.");
        if (request.FilePath.EndsWith(".asp", StringComparison.OrdinalIgnoreCase))
          throw new HttpException(403, $"Path '{request.Path}' is forbidden.");
        ServeStaticFile(context, OverrideExecuteUrlPath());
      }
      finally {
        _context = null;
      }
      var tcs = new TaskCompletionSource(state);
      tcs.SetResult();
      callback?.Invoke(tcs.Task);
      return tcs.Task;
    }

    public virtual void EndProcessRequest(IAsyncResult result) {
      _context = null;
    }

    public virtual void ProcessRequest(HttpContext context) =>
      throw new InvalidOperationException("DefaultHttpHandler must be called asynchronously using BeginProcessRequest.");

    public virtual bool IsReusable => false;

    static void ServeStaticFile(HttpContext context, string overridePath) {
      var request = context.Request;
      var virtualPath = overridePath ?? request.FilePath;
      var relative = VirtualPathUtility.ToAppRelative(virtualPath, request.ApplicationPath ?? "/");
      if (relative == null) throw new HttpException(404, "File does not exist.");
      var segments = relative.TrimStart('~', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
      if (segments.Length > 0 && s_hiddenSegments.Contains(segments[0], StringComparer.OrdinalIgnoreCase) ||
          segments.Any(s => s == "..") || s_blockedExtensions.Contains(Path.GetExtension(virtualPath), StringComparer.OrdinalIgnoreCase))
        throw new HttpException(404, "File does not exist.");
      var physicalPath = HostingEnvironment.MapPath(relative);
      if (physicalPath == null || !File.Exists(physicalPath)) throw new HttpException(404, "File does not exist.");
      var info = new FileInfo(physicalPath);
      var response = context.Response;
      response.ContentType = MimeMapping.GetMimeMapping(physicalPath);
      response.Cache.SetLastModified(info.LastWriteTimeUtc);
      if (request.HttpMethod != "HEAD") response.TransmitFile(physicalPath);
    }
  }
}
