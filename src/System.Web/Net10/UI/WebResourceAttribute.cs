// 4.8's System.Web.UI.WebResourceAttribute (UI/WebResourceAttribute.cs): marks an embedded resource of an assembly as one that
// WebResource.axd (System.Web.Handlers.AssemblyResourceLoader) may serve, with its content type.
#nullable disable
namespace System.Web.UI {
  [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
  public sealed class WebResourceAttribute : Attribute {
    readonly string _contentType;
    bool _performSubstitution;
    readonly string _webResource;
    string _cdnPath;
    string _cdnPathSecureConnection;
    bool _cdnSupportsSecureConnection;

    internal const string _microsoftCdnBasePath = "http://ajax.aspnetcdn.com/ajax/4.6/1/";

    public WebResourceAttribute(string webResource, string contentType) {
      if (string.IsNullOrEmpty(webResource)) throw new ArgumentException($"The string parameter '{nameof(webResource)}' cannot be null or empty.", nameof(webResource));
      if (string.IsNullOrEmpty(contentType)) throw new ArgumentException($"The string parameter '{nameof(contentType)}' cannot be null or empty.", nameof(contentType));
      _contentType = contentType;
      _webResource = webResource;
      _performSubstitution = false;
    }

    public string CdnPath {
      get => _cdnPath ?? string.Empty;
      set => _cdnPath = value;
    }

    public string LoadSuccessExpression { get; set; }

    internal string CdnPathSecureConnection {
      get {
        if (_cdnPathSecureConnection == null) {
          string cdnPath = CdnPath;
          if (string.IsNullOrEmpty(cdnPath) || !CdnSupportsSecureConnection || !cdnPath.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            cdnPath = string.Empty;
          else
            cdnPath = "https" + cdnPath.Substring(4);
          _cdnPathSecureConnection = cdnPath;
        }
        return _cdnPathSecureConnection;
      }
    }

    public bool CdnSupportsSecureConnection {
      get => _cdnSupportsSecureConnection;
      set => _cdnSupportsSecureConnection = value;
    }

    public string ContentType => _contentType;

    public bool PerformSubstitution {
      get => _performSubstitution;
      set => _performSubstitution = value;
    }

    public string WebResource => _webResource;
  }
}
