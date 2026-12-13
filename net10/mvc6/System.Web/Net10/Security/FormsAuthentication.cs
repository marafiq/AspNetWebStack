// 4.8's forms authentication on .NET 10: the same API, the same <authentication mode="Forms"><forms .../> settings, the same
// ticket format (FormsAuthenticationTicketSerializer), protected with MachineKey under 4.8's purpose string.
using System.Collections.Specialized;
using System.IO;
using System.Security.Principal;
using System.Web.Configuration;
using System.Web.Hosting;
using System.Xml.Linq;

namespace System.Web.Configuration {
  public enum TicketCompatibilityMode { Framework20 = 0, Framework40 = 1 }
  public enum FormsProtectionEnum { All = 0, None = 1, Encryption = 2, Validation = 3 }
  public enum AuthenticationMode { None = 0, Windows = 1, Passport = 2, Forms = 3 }
}

namespace System.Web.Security {
  public sealed class FormsAuthentication {
    public FormsAuthentication() { }

    const string DefaultCookie = ".ASPXAUTH";
    static readonly object _lock = new();
    static bool _initialized;
    static AuthenticationMode _mode = AuthenticationMode.Windows;
    static string _formsName, _formsCookiePath, _loginUrl, _defaultUrl, _cookieDomain;
    static int _timeout;
    static bool _requireSsl, _slidingExpiration, _enableCrossAppRedirects;
    static HttpCookieMode _cookieMode;
    static TicketCompatibilityMode _ticketMode;
    static SameSiteMode _sameSite;

    internal static AuthenticationMode Mode { get { Initialize(); return _mode; } }

    public static void Initialize() {
      if (_initialized) return;
      lock (_lock) {
        if (_initialized) return;
        XElement auth = null;
        string file = null;
        try {
          var root = HostingEnvironment.ApplicationPhysicalPath;
          if (root != null) {
            file = Path.Combine(root, "Web.config");
            if (!File.Exists(file)) file = Path.Combine(root, "web.config");
            if (File.Exists(file)) auth = XDocument.Load(file, LoadOptions.SetLineInfo).Root?.Element("system.web")?.Element("authentication");
          }
        } catch { }
        var forms = auth?.Element("forms");
        string A(string n) => (string)forms?.Attribute(n);
        bool B(string n, bool d) => A(n) is { } v ? bool.Parse(v) : d;
        if (auth != null && Enum.TryParse<AuthenticationMode>((string)auth.Attribute("mode") ?? "Windows", true, out var m)) _mode = m;
        // 4.8 validated the mode here (AuthenticationSection.ValidateAuthenticationMode): mode="Passport" failed without the
        // Passport SDK, which never exists on .NET 10. Not initialized, so every use fails the same way, as in 4.8.
        if (_mode == AuthenticationMode.Passport) {
          var lineInfo = (Xml.IXmlLineInfo)auth?.Attribute("mode");
          throw new System.Configuration.ConfigurationErrorsException(PassportSR.Passport_not_supported, file, lineInfo?.HasLineInfo() == true ? lineInfo.LineNumber : 0);
        }
        _formsName = A("name") ?? DefaultCookie;
        _requireSsl = B("requireSSL", false);
        _slidingExpiration = B("slidingExpiration", true);
        _timeout = A("timeout") is { } t ? int.Parse(t) : 30;
        _formsCookiePath = A("path") ?? "/";
        _loginUrl = A("loginUrl") ?? "login.aspx";
        _defaultUrl = A("defaultUrl") ?? "default.aspx";
        _cookieMode = A("cookieless") is { } c ? Enum.Parse<HttpCookieMode>(c, true) : HttpCookieMode.UseDeviceProfile;
        _cookieDomain = A("domain");
        _enableCrossAppRedirects = B("enableCrossAppRedirects", false);
        _ticketMode = A("ticketCompatibilityMode") is { } tm ? Enum.Parse<TicketCompatibilityMode>(tm, true) : TicketCompatibilityMode.Framework20;
        _sameSite = A("cookieSameSite") is { } ss ? Enum.Parse<SameSiteMode>(ss, true) : SameSiteMode.Lax;
        _initialized = true;
      }
    }

    // Same purposes 4.8 uses in its 4.5 crypto mode for the forms ticket.
    static readonly string[] _purposes = { "FormsAuthentication.Ticket" };

    public static FormsAuthenticationTicket Decrypt(string encryptedTicket) {
      if (string.IsNullOrEmpty(encryptedTicket) || encryptedTicket.Length > 4096) throw new ArgumentException(nameof(encryptedTicket));
      Initialize();
      byte[] bytes;
      try { bytes = Convert.FromHexString(encryptedTicket); } catch (FormatException) { return null; }
      byte[] clear;
      try { clear = MachineKey.Unprotect(bytes, _purposes); } catch { return null; }
      return clear == null ? null : FormsAuthenticationTicketSerializer.Deserialize(clear, clear.Length);
    }

    public static string Encrypt(FormsAuthenticationTicket ticket) {
      ArgumentNullException.ThrowIfNull(ticket);
      Initialize();
      return Convert.ToHexString(MachineKey.Protect(FormsAuthenticationTicketSerializer.Serialize(ticket), _purposes));
    }

    [Obsolete("The recommended alternative is to use the Membership APIs, such as Membership.CreateUser. For more information, see http://go.microsoft.com/fwlink/?LinkId=252463.")]
    public static string HashPasswordForStoringInConfigFile(string password, string passwordFormat) {
      ArgumentNullException.ThrowIfNull(password); ArgumentNullException.ThrowIfNull(passwordFormat);
      byte[] data = Text.Encoding.UTF8.GetBytes(password);
      byte[] hash = passwordFormat.ToLowerInvariant() switch {
        "sha1" => global::System.Security.Cryptography.SHA1.HashData(data),
        "md5" => global::System.Security.Cryptography.MD5.HashData(data),
        _ => throw new ArgumentException("passwordFormat"),
      };
      return Convert.ToHexString(hash);
    }

    [Obsolete("The recommended alternative is to use the Membership APIs, such as Membership.ValidateUser. For more information, see http://go.microsoft.com/fwlink/?LinkId=252463.")]
    public static bool Authenticate(string name, string password) {
      bool ret = InternalAuthenticate(name, password);
      // As 4.8: a forms authentication audit for <healthMonitoring>.
      if (ret) System.Web.Management.WebBaseEvent.RaiseSystemEvent(null, System.Web.Management.WebEventCodes.AuditFormsAuthenticationSuccess, name);
      else System.Web.Management.WebBaseEvent.RaiseSystemEvent(null, System.Web.Management.WebEventCodes.AuditFormsAuthenticationFailure, name);
      return ret;
    }

    static bool InternalAuthenticate(string name, string password) {
      // <credentials passwordFormat="Clear|SHA1|MD5"><user name="" password=""/></credentials> under <forms>.
      Initialize();
      if (name == null || password == null) return false;
      try {
        var file = Path.Combine(HostingEnvironment.ApplicationPhysicalPath, "Web.config");
        if (!File.Exists(file)) file = Path.Combine(HostingEnvironment.ApplicationPhysicalPath, "web.config");
        var creds = XDocument.Load(file).Root?.Element("system.web")?.Element("authentication")?.Element("forms")?.Element("credentials");
        if (creds == null) return false;
        var format = (string)creds.Attribute("passwordFormat") ?? "SHA1";
        foreach (var u in creds.Elements("user")) {
          if (!string.Equals((string)u.Attribute("name"), name, StringComparison.OrdinalIgnoreCase)) continue;
          var stored = (string)u.Attribute("password") ?? "";
#pragma warning disable CS0618
          var given = format.Equals("Clear", StringComparison.OrdinalIgnoreCase) ? password : HashPasswordForStoringInConfigFile(password, format);
#pragma warning restore CS0618
          return string.Equals(stored, given, format.Equals("Clear", StringComparison.OrdinalIgnoreCase) ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase);
        }
      } catch { }
      return false;
    }

    public static void SignOut() {
      Initialize();
      var context = HttpContext.Current;
      var cookie = new HttpCookie(FormsCookieName, "") {
        HttpOnly = true, Path = _formsCookiePath, Expires = new DateTime(1999, 10, 12), Secure = _requireSsl, SameSite = _sameSite,
      };
      if (_cookieDomain != null) cookie.Domain = _cookieDomain;
      context.Response.Cookies.Remove(FormsCookieName);
      context.Response.Cookies.Add(cookie);
    }

    public static void SetAuthCookie(string userName, bool createPersistentCookie) { Initialize(); SetAuthCookie(userName, createPersistentCookie, FormsCookiePath); }

    public static void SetAuthCookie(string userName, bool createPersistentCookie, string strCookiePath) {
      Initialize();
      var context = HttpContext.Current;
      if (!context.Request.IsSecureConnection && RequireSSL) throw new HttpException(SR.GetString(SR.Connection_not_secure_creating_secure_cookie));
      context.Response.Cookies.Add(GetAuthCookie(userName, createPersistentCookie, strCookiePath));
    }

    public static HttpCookie GetAuthCookie(string userName, bool createPersistentCookie) { Initialize(); return GetAuthCookie(userName, createPersistentCookie, FormsCookiePath); }

    public static HttpCookie GetAuthCookie(string userName, bool createPersistentCookie, string strCookiePath) {
      Initialize();
      userName ??= string.Empty;
      if (string.IsNullOrEmpty(strCookiePath)) strCookiePath = FormsCookiePath;
      var issued = DateTime.UtcNow;
      var ticket = FormsAuthenticationTicket.FromUtc(2, userName, issued, issued.AddMinutes(_timeout), createPersistentCookie, string.Empty, strCookiePath);
      var value = Encrypt(ticket);
      if (string.IsNullOrEmpty(value)) throw new HttpException(SR.GetString(SR.Unable_to_encrypt_cookie_ticket));
      var cookie = new HttpCookie(FormsCookieName, value) { HttpOnly = true, Path = strCookiePath, Secure = _requireSsl, SameSite = _sameSite };
      if (_cookieDomain != null) cookie.Domain = _cookieDomain;
      if (ticket.IsPersistent) cookie.Expires = ticket.Expiration;
      return cookie;
    }

    internal static string GetReturnUrl(bool useDefaultIfAbsent) {
      Initialize();
      var context = HttpContext.Current;
      var returnUrl = context.Request.QueryString[ReturnUrlVar];
      if (returnUrl == null) {
        returnUrl = context.Request.Form[ReturnUrlVar];
        if (!string.IsNullOrEmpty(returnUrl) && !returnUrl.Contains('/') && returnUrl.Contains('%')) returnUrl = HttpUtility.UrlDecode(returnUrl);
      }
      if (!string.IsNullOrEmpty(returnUrl) && !EnableCrossAppRedirects && !IsPathOnSameServer(returnUrl, context.Request.Url)) returnUrl = null;
      if (!string.IsNullOrEmpty(returnUrl) && IsDangerousUrl(returnUrl)) throw new HttpException(SR.GetString(SR.Invalid_redirect_return_url));
      return returnUrl == null && useDefaultIfAbsent ? DefaultUrl : returnUrl;
    }

    // 4.8 UrlPath.IsPathOnSameServer.
    static bool IsPathOnSameServer(string absUriOrLocalPath, Uri currentRequestUri) {
      if (Uri.TryCreate(absUriOrLocalPath, UriKind.Absolute, out var absUri) && !absUri.IsFile && absUri.Scheme != "file")
        return absUri.IsLoopback || string.Equals(currentRequestUri.Host, absUri.Host, StringComparison.OrdinalIgnoreCase);
      return !absUriOrLocalPath.StartsWith("//", StringComparison.Ordinal) && !absUriOrLocalPath.StartsWith("/\\", StringComparison.Ordinal);
    }

    // 4.8 CrossSiteScriptingValidation.IsDangerousUrl.
    static bool IsDangerousUrl(string s) {
      if (string.IsNullOrEmpty(s)) return false;
      s = s.Trim();
      int len = s.Length;
      if (len > 4 && (s[0] | 0x20) == 'h' && (s[1] | 0x20) == 't' && (s[2] | 0x20) == 't' && (s[3] | 0x20) == 'p' && (s[4] == ':' || (len > 5 && (s[4] | 0x20) == 's' && s[5] == ':'))) return false;
      int colon = s.IndexOf(':');
      return colon != -1;
    }

    public static string GetRedirectUrl(string userName, bool createPersistentCookie) => userName == null ? null : GetReturnUrl(true);

    public static void RedirectFromLoginPage(string userName, bool createPersistentCookie) { Initialize(); RedirectFromLoginPage(userName, createPersistentCookie, FormsCookiePath); }

    public static void RedirectFromLoginPage(string userName, bool createPersistentCookie, string strCookiePath) {
      Initialize();
      if (userName == null) return;
      SetAuthCookie(userName, createPersistentCookie, strCookiePath);
      var url = GetReturnUrl(true);
      HttpContext.Current.Response.Redirect(url, false);
    }

    public static FormsAuthenticationTicket RenewTicketIfOld(FormsAuthenticationTicket tOld) {
      if (tOld == null) return null;
      var now = DateTime.UtcNow;
      var age = now - tOld.IssueDateUtc;
      var remaining = tOld.ExpirationUtc - now;
      if (remaining > age) return tOld;
      return FormsAuthenticationTicket.FromUtc(tOld.Version, tOld.Name, now, now + (tOld.ExpirationUtc - tOld.IssueDateUtc), tOld.IsPersistent, tOld.UserData, tOld.CookiePath);
    }

    public static void EnableFormsAuthentication(NameValueCollection configurationData) {
      Initialize();
      configurationData ??= new NameValueCollection();
      _mode = AuthenticationMode.Forms;
      if (!string.IsNullOrEmpty(configurationData["defaultUrl"])) _defaultUrl = configurationData["defaultUrl"];
      if (!string.IsNullOrEmpty(configurationData["loginUrl"])) _loginUrl = configurationData["loginUrl"];
    }

    public static bool IsEnabled => Mode == AuthenticationMode.Forms;
    public static string FormsCookieName { get { Initialize(); return _formsName; } }
    public static string FormsCookiePath { get { Initialize(); return _formsCookiePath; } }
    public static bool RequireSSL { get { Initialize(); return _requireSsl; } }
    public static TimeSpan Timeout { get { Initialize(); return new TimeSpan(0, _timeout, 0); } }
    public static bool SlidingExpiration { get { Initialize(); return _slidingExpiration; } }
    public static HttpCookieMode CookieMode { get { Initialize(); return _cookieMode; } }
    public static string CookieDomain { get { Initialize(); return _cookieDomain; } }
    public static bool EnableCrossAppRedirects { get { Initialize(); return _enableCrossAppRedirects; } }
    public static TicketCompatibilityMode TicketCompatibilityMode { get { Initialize(); return _ticketMode; } }
    public static SameSiteMode CookieSameSite { get { Initialize(); return _sameSite; } }
    // Cookieless forms authentication is not offered; every browser takes cookies.
    public static bool CookiesSupported => true;

    public static string LoginUrl { get { Initialize(); return CompleteUrl(_loginUrl); } }
    public static string DefaultUrl { get { Initialize(); return CompleteUrl(_defaultUrl); } }

    // 4.8 AuthenticationConfig.GetCompleteLoginUrl: "~/x" and "x" resolve against the application path.
    static string CompleteUrl(string url) {
      if (string.IsNullOrEmpty(url)) return url;
      if (url.StartsWith('/') || url.Contains("//", StringComparison.Ordinal)) return url;
      var appPath = HttpRuntime.AppDomainAppVirtualPath ?? "/";
      if (!appPath.EndsWith('/')) appPath += "/";
      if (url.StartsWith("~/", StringComparison.Ordinal)) return appPath + url.Substring(2);
      return appPath + url;
    }

    internal static string ReturnUrlVar => WebConfigurationManager.AppSettings?["aspnet:FormsAuthReturnUrlVar"] is { Length: > 0 } v ? v : "ReturnUrl";

    internal static string GetLoginPage(string extraQueryString) {
      var context = HttpContext.Current;
      var loginUrl = LoginUrl;
      int pos = loginUrl.IndexOf('?');
      if (pos < 0) loginUrl += "?"; else if (pos < loginUrl.Length - 1) loginUrl += "&";
      loginUrl += ReturnUrlVar + "=" + HttpUtility.UrlEncode(context.Request.RawUrl, context.Request.ContentEncoding);
      if (!string.IsNullOrEmpty(extraQueryString)) loginUrl += "&" + extraQueryString;
      return loginUrl;
    }

    public static void RedirectToLoginPage() => RedirectToLoginPage(null);
    public static void RedirectToLoginPage(string extraQueryString) => HttpContext.Current.Response.Redirect(GetLoginPage(extraQueryString), false);
  }

  // 4.8's FormsAuthenticationModule: reads the ticket cookie on AuthenticateRequest, renews it when sliding, and turns a 401 into
  // a redirect to loginUrl?ReturnUrl=... on EndRequest.
  public sealed class FormsAuthenticationModule : IHttpModule {
    public event FormsAuthenticationEventHandler Authenticate;
    public FormsAuthenticationModule() { }
    [Obsolete("This field is obsolete. The FormsAuthenticationModule now uses Response.SuppressFormsAuthenticationRedirect.")]
    public static bool FormsAuthRequired => false;

    // 4.8 keeps an internal flag that turns true once forms authentication is active; routing reads it for UrlAuthFailureHandler.
    internal static bool s_FormsAuthActive;

    public void Init(HttpApplication app) {
      s_FormsAuthActive = true;
      app.AuthenticateRequest += OnEnter;
      app.EndRequest += OnLeave;
    }
    public void Dispose() { }

    const string EnteredKey = "__FormsAuthenticationModule.Entered";

    void OnEnter(object source, EventArgs e) {
      if (!FormsAuthentication.IsEnabled) return;
      var context = ((HttpApplication)source).Context;
      context.Items[EnteredKey] = true;
      // 4.8: the login page itself is always reachable (AuthenticationConfig.AccessingLoginPage sets SkipAuthorization).
      if (AccessingLoginPage(context)) context.SkipAuthorization = true;
      var args = new FormsAuthenticationEventArgs(context);
      Authenticate?.Invoke(this, args);
      if (args.User != null) { context.User = args.User; return; }
      if (context.User != null && context.User.Identity?.IsAuthenticated == true) return;
      var cookie = context.Request.Cookies[FormsAuthentication.FormsCookieName];
      if (cookie == null || string.IsNullOrEmpty(cookie.Value)) return;
      FormsAuthenticationTicket ticket = null;
      try { ticket = FormsAuthentication.Decrypt(cookie.Value); } catch { }
      if (ticket == null || ticket.Expired) {
        context.Request.Cookies.Remove(FormsAuthentication.FormsCookieName);
        // As 4.8: a failure audit for <healthMonitoring>, with the bad or expired ticket as the detail code.
        System.Web.Management.WebBaseEvent.RaiseSystemEvent(null, System.Web.Management.WebEventCodes.AuditFormsAuthenticationFailure,
          ticket == null ? System.Web.Management.WebEventCodes.InvalidTicketFailure : System.Web.Management.WebEventCodes.ExpiredTicketFailure);
        return;
      }
      var current = ticket;
      if (FormsAuthentication.SlidingExpiration) {
        current = FormsAuthentication.RenewTicketIfOld(ticket);
        if (!ReferenceEquals(current, ticket)) {
          var renewed = new HttpCookie(FormsAuthentication.FormsCookieName, FormsAuthentication.Encrypt(current)) {
            HttpOnly = true, Path = current.CookiePath, Secure = FormsAuthentication.RequireSSL, SameSite = FormsAuthentication.CookieSameSite,
          };
          if (current.IsPersistent) renewed.Expires = current.Expiration;
          if (FormsAuthentication.CookieDomain != null) renewed.Domain = FormsAuthentication.CookieDomain;
          context.Response.Cookies.Remove(renewed.Name);
          context.Response.Cookies.Add(renewed);
        }
      }
      context.User = new GenericPrincipal(new FormsIdentity(current), Array.Empty<string>());
    }

    static bool AccessingLoginPage(HttpContext context) {
      var loginUrl = FormsAuthentication.LoginUrl;
      if (string.IsNullOrEmpty(loginUrl)) return false;
      var q = loginUrl.IndexOf('?');
      if (q >= 0) loginUrl = loginUrl.Substring(0, q);
      loginUrl = VirtualPathUtility.ToAbsolute(VirtualPathUtility.IsAppRelative(loginUrl) ? loginUrl : loginUrl.StartsWith('/') ? loginUrl : "~/" + loginUrl);
      return string.Equals(context.Request.Path, loginUrl, StringComparison.OrdinalIgnoreCase);
    }

    void OnLeave(object source, EventArgs e) {
      var context = ((HttpApplication)source).Context;
      if (context.Items[EnteredKey] == null) return;
      if (context.Response.StatusCode != 401 || context.Response.SuppressFormsAuthenticationRedirect) return;
      var raw = context.Request.RawUrl;
      var v = FormsAuthentication.ReturnUrlVar;
      if (raw.Contains("?" + v + "=", StringComparison.Ordinal) || raw.Contains("&" + v + "=", StringComparison.Ordinal)) return;
      var loginUrl = FormsAuthentication.LoginUrl;
      if (string.IsNullOrEmpty(loginUrl)) throw new HttpException(SR.GetString(SR.Auth_Invalid_Login_Url));
      context.Response.Redirect(FormsAuthentication.GetLoginPage(null), false);
    }
  }
}
