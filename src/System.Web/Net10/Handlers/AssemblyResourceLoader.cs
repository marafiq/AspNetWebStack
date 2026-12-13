// 4.8's System.Web.Handlers.AssemblyResourceLoader (Handlers/AssemblyResourceLoader.cs): the WebResource.axd handler. It serves an
// embedded resource that its assembly marks with [assembly: WebResource(name, contentType)], from GET
// /WebResource.axd?d=<encrypted "assembly|resource">&t=<assembly timestamp>, as 4.8 did. 4.8 encrypted d with the machine key
// (Page.EncryptString, purpose AssemblyResourceLoader.WebResourceUrl); here it is MachineKey.Protect with that purpose, so URLs
// made by 4.8 do not decrypt here (as with any other machine-key data). The assembly part is "s" for System.Web, "p<name>" for
// any other assembly (4.8 used "f<name,version,culture,token>" for GAC assemblies; there is no GAC on .NET 10, but such URLs are
// still read). WebResource("...") substitution (PerformSubstitution) works as in 4.8.
// Not ported: ScriptManager resource mappings and CDN paths (System.Web.Extensions), the aspnet_client disk overrides for
// WebForms.js / WebUIValidation.js / SmartNav (System.Web's own Web Forms scripts are not embedded here), health-monitoring
// events on failures, and Response.IgnoreFurtherWrites after the resource is written.
#nullable disable
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Net10;
using System.Web.Security;
using System.Web.UI;

namespace System.Web.Handlers {
  public sealed class AssemblyResourceLoader : IHttpHandler {
    const string _webResourceUrl = "WebResource.axd";
    const string Purpose = "AssemblyResourceLoader.WebResourceUrl";

    // 4.8's System.Web.RegularExpressions.WebResourceRegex: <%= WebResource("name") %>.
    static readonly Regex webResourceRegex = new Regex("<%\\s*=\\s*WebResource\\(\"(?<resourceName>[^\"]*)\"\\)\\s*%>", RegexOptions.Multiline | RegexOptions.Singleline);

    static readonly ConcurrentDictionary<(Assembly, string, bool, bool), string> _urlCache = new();
    static readonly ConcurrentDictionary<Assembly, (AssemblyName Name, long Date)> _assemblyInfoCache = new();
    static readonly ConcurrentDictionary<(Assembly, string), (bool Valid, string ContentType, bool PerformSubstitution)> _webResourceCache = new();

    public AssemblyResourceLoader() { }

    static (AssemblyName Name, long Date) GetAssemblyInfo(Assembly assembly) => _assemblyInfoCache.GetOrAdd(assembly, a => {
      long date = 0;
      try {
        if (!string.IsNullOrEmpty(a.Location)) date = File.GetLastWriteTime(a.Location).Ticks;
      }
      catch (IOException) { }
      catch (UnauthorizedAccessException) { }
      return (a.GetName(), date);
    });

    static string FormatWebResourceUrl(string assemblyName, string resourceName, long assemblyDate, bool htmlEncoded) {
      string encryptedData = HttpServerUtility.UrlTokenEncode(MachineKey.Protect(Encoding.UTF8.GetBytes(assemblyName + "|" + resourceName), Purpose));
      return string.Format(CultureInfo.InvariantCulture, _webResourceUrl + (htmlEncoded ? "?d={0}&amp;t={1}" : "?d={0}&t={1}"), encryptedData, assemblyDate);
    }

    static string DecryptString(string encryptedData) {
      byte[] bytes = HttpServerUtility.UrlTokenDecode(encryptedData);
      if (bytes == null) throw new HttpException(404, HandlersSR.AssemblyResourceLoader_InvalidRequest);
      return Encoding.UTF8.GetString(MachineKey.Unprotect(bytes, Purpose));
    }

    static WebResourceAttribute FindWebResourceAttribute(Assembly assembly, string resourceName) {
      foreach (object attr in assembly.GetCustomAttributes(false)) {
        if (attr is WebResourceAttribute wra && string.Equals(wra.WebResource, resourceName, StringComparison.Ordinal)) return wra;
      }
      return null;
    }

    internal static string GetWebResourceUrl(Type type, string resourceName) => GetWebResourceUrl(type, resourceName, false);

    // Page.ClientScript.GetWebResourceUrl's URL: /<app>/WebResource.axd?d=...&t=...
    internal static string GetWebResourceUrl(Type type, string resourceName, bool htmlEncoded) {
      if (type == null) throw new ArgumentNullException(nameof(type));
      if (string.IsNullOrEmpty(resourceName)) throw new ArgumentNullException(nameof(resourceName));
      return GetWebResourceUrlInternal(type.Assembly, resourceName, htmlEncoded, forSubstitution: false);
    }

    internal static string GetWebResourceUrlInternal(Assembly assembly, string resourceName, bool htmlEncoded, bool forSubstitution) {
      if (!HandlerMappingModule.IsMapped(typeof(AssemblyResourceLoader)))
        throw new InvalidOperationException(HandlersSR.AssemblyResourceLoader_HandlerNotRegistered);

      return _urlCache.GetOrAdd((assembly, resourceName, htmlEncoded, forSubstitution), key => {
        var (name, date) = GetAssemblyInfo(key.Item1);
        // 4.8: "s" for System.Web, "f" + full name for GAC assemblies, otherwise "p" + the simple name.
        string urlAssemblyName = key.Item1 == typeof(AssemblyResourceLoader).Assembly ? "s" : "p" + name.Name;
        string url = FormatWebResourceUrl(urlAssemblyName, key.Item2, date, key.Item3);
        // In a substitution the URL stays relative to the resource, which already comes from the application root.
        string appPath = HttpRuntime.AppDomainAppVirtualPath;
        if (!key.Item4 && appPath != null) url = VirtualPathUtility.AppendTrailingSlash(appPath) + url;
        return url;
      });
    }

    static Assembly LoadAssembly(AssemblyName name) {
      foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies()) {
        if (a.IsDynamic) continue;
        AssemblyName n = a.GetName();
        if (!string.Equals(n.Name, name.Name, StringComparison.OrdinalIgnoreCase)) continue;
        if (name.Version != null && n.Version != name.Version) continue;
        return a;
      }
      return Assembly.Load(name);
    }

    bool IHttpHandler.IsReusable => true;

    void IHttpHandler.ProcessRequest(HttpContext context) {
      // No extra content in this handler (such as Application.BeginRequest output).
      context.Response.Clear();

      Stream resourceStream = null;
      try {
        string encryptedData = context.Request.QueryString["d"];
        if (string.IsNullOrEmpty(encryptedData)) throw new HttpException(404, HandlersSR.AssemblyResourceLoader_InvalidRequest);

        string decryptedData = DecryptString(encryptedData);

        int separatorIndex = decryptedData.IndexOf('|');
        if (separatorIndex < 0) throw new HttpException(404, HandlersSR.AssemblyResourceLoader_InvalidRequest);

        string assemblyName = decryptedData.Substring(0, separatorIndex);
        if (string.IsNullOrEmpty(assemblyName)) throw new HttpException(404, HandlersSR.Format(HandlersSR.AssemblyResourceLoader_AssemblyNotFound, assemblyName));

        string resourceName = decryptedData.Substring(separatorIndex + 1);
        if (string.IsNullOrEmpty(resourceName)) throw new HttpException(404, HandlersSR.Format(HandlersSR.AssemblyResourceLoader_ResourceNotFound, resourceName));

        char nameType = assemblyName[0];
        assemblyName = assemblyName.Substring(1);

        Assembly assembly;
        if (nameType == 'f') {
          // A full name: name,version,culture,public key token.
          string[] parts = assemblyName.Split(',');
          if (parts.Length != 4) throw new HttpException(404, HandlersSR.AssemblyResourceLoader_InvalidRequest);

          var realName = new AssemblyName { Name = parts[0], Version = new Version(parts[1]) };
          realName.CultureInfo = parts[2].Length > 0 ? new CultureInfo(parts[2]) : CultureInfo.InvariantCulture;
          string token = parts[3];
          byte[] tokenBytes = new byte[token.Length / 2];
          for (int i = 0; i < tokenBytes.Length; i++)
            tokenBytes[i] = byte.Parse(token.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
          realName.SetPublicKeyToken(tokenBytes);
          assembly = LoadAssembly(realName);
        }
        else if (nameType == 's') {
          assembly = typeof(AssemblyResourceLoader).Assembly;
        }
        else if (nameType == 'p') {
          assembly = LoadAssembly(new AssemblyName(assemblyName));
        }
        else {
          throw new HttpException(404, HandlersSR.AssemblyResourceLoader_InvalidRequest);
        }

        if (assembly == null) throw new HttpException(404, HandlersSR.AssemblyResourceLoader_InvalidRequest);

        // Is the resource marked with [WebResource] and present? (cached, as in 4.8)
        var info = _webResourceCache.GetOrAdd((assembly, resourceName), key => {
          WebResourceAttribute wra = FindWebResourceAttribute(key.Item1, key.Item2);
          if (wra == null) return (false, string.Empty, false);
          using Stream s = key.Item1.GetManifestResourceStream(wra.WebResource);
          return (s != null, wra.ContentType, wra.PerformSubstitution);
        });

        if (info.Valid) {
          // Cache the resource on the client and in output caches.
          HttpCachePolicy cachePolicy = context.Response.Cache;
          cachePolicy.SetCacheability(HttpCacheability.Public);
          cachePolicy.VaryByParams["d"] = true;
          cachePolicy.SetOmitVaryStar(true);
          cachePolicy.SetExpires(DateTime.Now + TimeSpan.FromDays(365));
          cachePolicy.SetValidUntilExpires(true);
          cachePolicy.SetLastModified(new DateTime(GetAssemblyInfo(assembly).Date));

          resourceStream = assembly.GetManifestResourceStream(resourceName);
          if (resourceStream != null) {
            context.Response.ContentType = info.ContentType;

            if (info.PerformSubstitution) {
              using var reader = new StreamReader(resourceStream, true);
              string content = reader.ReadToEnd();

              // Replace each WebResource("name") with that resource's URL.
              var newContent = new StringBuilder();
              int startIndex = 0;
              foreach (Match match in webResourceRegex.Matches(content)) {
                newContent.Append(content, startIndex, match.Index - startIndex);
                string embeddedResourceName = match.Groups["resourceName"].Value;
                if (embeddedResourceName.Length > 0) {
                  if (string.Equals(embeddedResourceName, resourceName, StringComparison.Ordinal))
                    throw new HttpException(404, HandlersSR.Format(HandlersSR.AssemblyResourceLoader_NoCircularReferences, resourceName));
                  newContent.Append(GetWebResourceUrlInternal(assembly, embeddedResourceName, htmlEncoded: false, forSubstitution: true));
                }
                startIndex = match.Index + match.Length;
              }
              newContent.Append(content, startIndex, content.Length - startIndex);

              var writer = new StreamWriter(context.Response.OutputStream, reader.CurrentEncoding, 1024, leaveOpen: true);
              writer.Write(newContent.ToString());
              writer.Flush();
            }
            else {
              resourceStream.CopyTo(context.Response.OutputStream);
              context.Response.OutputStream.Flush();
            }
          }
        }
      }
      catch {
        // 4.8 (MSRC 10405) swallows every failure, so no decryption detail reaches the error page, and answers 404 below.
        resourceStream?.Dispose();
        resourceStream = null;
      }

      if (resourceStream == null) throw new HttpException(404, HandlersSR.AssemblyResourceLoader_InvalidRequest);
      resourceStream.Dispose();
    }
  }

  // Messages from the .NET Framework System.Web resources (reference source System.Web.txt) used by the handlers.
  internal static class HandlersSR {
    internal static string Format(string format, params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);

    internal const string AssemblyResourceLoader_HandlerNotRegistered = "The WebResource.axd handler must be registered in the configuration to process this request.\r\n\r\n<!-- Web.Config Configuration File -->\r\n\r\n<configuration>\r\n    <system.web>\r\n        <httpHandlers>\r\n            <add path=\"WebResource.axd\" verb=\"GET\" type=\"System.Web.Handlers.AssemblyResourceLoader\" validate=\"True\" />\r\n        </httpHandlers>\r\n    </system.web>\r\n</configuration>";
    internal const string AssemblyResourceLoader_InvalidRequest = "This is an invalid webresource request.";
    internal const string AssemblyResourceLoader_AssemblyNotFound = "Assembly {0} not found.";
    internal const string AssemblyResourceLoader_ResourceNotFound = "Resource {0} not found in assembly.";
    internal const string AssemblyResourceLoader_NoCircularReferences = "The resource '{0}' cannot contain a reference to itself.";
  }
}
