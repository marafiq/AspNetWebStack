// 4.8 request validation on .NET 10: RequestValidator (with <httpRuntime requestValidationType>), granular validation of
// Request.Form and Request.QueryString in requestValidationMode 4.0 and later (Request.Unvalidated and MVC's [ValidateInput(false)]
// and [AllowHtml] read around it), and the Request.Path check against <httpRuntime requestPathInvalidCharacters>.
using System.IO;
using System.Linq;
using System.Web.Hosting;
using System.Web.Util;
using System.Xml.Linq;

namespace System.Web {
  [Serializable]
  public sealed class HttpRequestValidationException : HttpException {
    public HttpRequestValidationException() { }
    public HttpRequestValidationException(string message) : base(message) { }
    public HttpRequestValidationException(string message, Exception innerException) : base(message, innerException) { }
  }
}

namespace System.Web.Util {
  public class RequestValidator {
    static RequestValidator _current;
    static readonly Lazy<RequestValidator> _fromConfig = new(() => {
      var name = System.Web.Net10.RequestValidationConfig.Settings.ValidatorType;
      if (string.IsNullOrEmpty(name)) return new RequestValidator();
      var type = Type.GetType(name, false) ?? AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name.Split(',')[0].Trim(), false)).FirstOrDefault(t => t != null)
                 ?? throw new System.Configuration.ConfigurationErrorsException($"Could not load type '{name}' (requestValidationType).");
      if (!typeof(RequestValidator).IsAssignableFrom(type)) throw new System.Configuration.ConfigurationErrorsException($"Type '{name}' does not inherit from 'System.Web.Util.RequestValidator'.");
      return (RequestValidator)Activator.CreateInstance(type);
    });

    public static RequestValidator Current {
      get => _current ??= _fromConfig.Value;
      set => _current = value ?? throw new ArgumentNullException(nameof(value));
    }

    public RequestValidator() { }

    public bool InvokeIsValidRequestString(HttpContext context, string value, RequestValidationSource requestValidationSource, string collectionKey, out int validationFailureIndex)
      => IsValidRequestString(context, value, requestValidationSource, collectionKey, out validationFailureIndex);

    protected internal virtual bool IsValidRequestString(HttpContext context, string value, RequestValidationSource requestValidationSource, string collectionKey, out int validationFailureIndex) {
      if (requestValidationSource == RequestValidationSource.Headers) { validationFailureIndex = 0; return true; }
      return !CrossSiteScriptingValidation.IsDangerousString(value, out validationFailureIndex);
    }
  }
}

namespace System.Web.Net10 {
  public static class RequestValidationConfig {
    public sealed record Values(Version Mode, string ValidatorType, char[] InvalidPathCharacters);

    static readonly Lazy<Values> _settings = new(() => {
      XElement runtime = null;
      try {
        var root = HostingEnvironment.ApplicationPhysicalPath;
        if (root != null) {
          var file = Path.Combine(root, "Web.config");
          if (!File.Exists(file)) file = Path.Combine(root, "web.config");
          if (File.Exists(file)) runtime = XDocument.Load(file).Root?.Element("system.web")?.Element("httpRuntime");
        }
      } catch { }
      // 4.8: requestValidationMode defaults to 4.5 when <httpRuntime targetFramework> is 4.5 or later, otherwise 4.0.
      var target = Version.TryParse((string)runtime?.Attribute("targetFramework") ?? "", out var t) ? t : null;
      var mode = Version.TryParse((string)runtime?.Attribute("requestValidationMode") ?? "", out var m) ? m
               : target != null && target >= new Version(4, 5) ? new Version(4, 5) : new Version(4, 0);
      var chars = ((string)runtime?.Attribute("requestPathInvalidCharacters") ?? "<,>,*,%,&,:,\\,?")
                  .Split(',').Select(s => s.Trim()).Where(s => s.Length > 0).Select(s => s == "\\" ? '\\' : s[0]).ToArray();
      return new Values(mode, (string)runtime?.Attribute("requestValidationType"), chars);
    });

    public static Values Settings => _settings.Value;

    static string SourceName(RequestValidationSource s) => s switch {
      RequestValidationSource.Cookies => "Request.Cookies",
      RequestValidationSource.Files => "Request.Files",
      RequestValidationSource.Form => "Request.Form",
      RequestValidationSource.Headers => "Request.Headers",
      RequestValidationSource.Path => "Request.Path",
      RequestValidationSource.PathInfo => "Request.PathInfo",
      RequestValidationSource.QueryString => "Request.QueryString",
      RequestValidationSource.RawUrl => "Request.RawUrl",
      _ => "Request." + s,
    };

    // 4.8 HttpRequest.ValidateString.
    internal static void ValidateString(HttpRequest request, string value, string collectionKey, int source) {
      if (value == null) return;
      if (value.IndexOf('\0') > -1) value = value.Replace("\0", string.Empty);
      var requestCollection = (RequestValidationSource)source;
      if (RequestValidator.Current.IsValidRequestString(HttpContext.Current, value, requestCollection, collectionKey, out var index)) return;
      var detected = collectionKey + "=\"";
      int start = index - 10;
      if (start <= 0) start = 0; else detected += "...";
      int end = index + 20;
      if (end >= value.Length) { end = value.Length; detected += value.Substring(start, end - start) + "\""; }
      else detected += value.Substring(start, end - start) + "...\"";
      throw new HttpRequestValidationException(SR.GetString(SR.Dangerous_input_detected, SourceName(requestCollection), detected));
    }

    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Init() {
      // <customErrors mode> drives HttpContext.IsCustomErrorEnabled.
      HttpContext.CustomErrorsResolver = c => CustomErrors.IsEnabled(c.Request.IsLocal);
      HttpRequest.ValueValidator = (request, value, key, source) => {
        if (HostingEnvironment.ApplicationPhysicalPath == null || Settings.Mode < new Version(4, 0)) return;
        ValidateString(request, value, key, source);
      };
    }
  }

  // 4.8 checked Request.Path against requestPathInvalidCharacters before the pipeline ran (HTTP 400).
  public sealed class RequestPathValidationModule : IHttpModule {
    public void Init(HttpApplication app) => app.BeginRequest += (s, e) => {
      var context = ((HttpApplication)s).Context;
      var path = context.Request.Path;
      var chars = RequestValidationConfig.Settings.InvalidPathCharacters;
      int i = chars.Length == 0 ? -1 : path.IndexOfAny(chars);
      if (i < 0) return;
      context.Response.Clear();
      context.Response.StatusCode = 400;
      context.Response.ContentType = "text/html";
      context.Response.Write("<html><head><title>Bad Request</title></head><body><h2>Server Error in '/' Application.</h2><h3>"
        + HttpUtility.HtmlEncode(SR.GetString(SR.Dangerous_input_detected, "Request.Path", path[i].ToString())) + "</h3></body></html>");
      context.ApplicationInstance.CompleteRequest();
    };
    public void Dispose() { }
  }
}
