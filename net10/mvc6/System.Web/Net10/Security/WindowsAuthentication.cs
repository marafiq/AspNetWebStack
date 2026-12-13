// 4.8's WindowsAuthenticationModule, WindowsAuthenticationEventArgs / Handler (Security/WindowsAuthenticationModule.cs,
// WindowsAuthenticationEventArgs.cs, WindowsAuthenticationEventHandler.cs) and FileAuthorizationModule (Security/FileAuthorizationModule.cs).
//
// WindowsAuthenticationModule: on IIS (integrated pipeline) the native module authenticated the request and the managed module
// turned the Windows user into Context.User, raising Authenticate (global.asax WindowsAuthentication_OnAuthenticate). Here the
// server authenticates: when ASP.NET Core authentication (for example the Negotiate handler, which this host does not reference,
// or IIS in-process hosting) has already put a Windows user on the request, the module, with <authentication mode="Windows">,
// raises Authenticate and sets Context.User as 4.8 did:
//  - a WindowsIdentity (Windows only): e.Identity is that identity, and Context.User becomes e.User or a WindowsPrincipal over it;
//  - an authenticated ClaimsIdentity whose AuthenticationType is Negotiate, NTLM or Kerberos (Negotiate on Linux/macOS, which has
//    no WindowsIdentity): e.Identity is null (WindowsIdentity cannot be created there), and Context.User becomes e.User or the
//    principal the server authenticated;
//  - no authenticated user: on Windows, e.Identity is the anonymous WindowsIdentity and Context.User becomes 4.8's anonymous
//    WindowsPrincipal; elsewhere the event is not raised (there is no anonymous WindowsIdentity) and DefaultAuthenticationModule
//    gives the request its empty principal, as it did for any request without a user.
// 4.8's classic-pipeline path (LOGON_USER / AUTH_TYPE server variables and the worker request's token) has no equivalent.
//
// FileAuthorizationModule: with <authentication mode="Windows"> and a WindowsIdentity user, the request's physical file is checked
// against its NTFS ACL (read access for GET/POST/HEAD/OPTIONS, read and write otherwise) and the request ends with 401.3 when
// denied. 4.8 asked Windows (AccessCheck on the user token); here the file's access rules are evaluated for the user's and its
// groups' SIDs (explicit and inherited rules, a deny for any needed right wins). This only happens on Windows: elsewhere there
// are no ACLs or Windows users, and the module allows every request, as 4.8 did for any user that wasn't a Windows user.
// 4.8's caching of results per path and the audit web events are left out.
#nullable disable
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Claims;
using System.Security.Principal;
using System.Web.Configuration;

namespace System.Web.Security {
  public sealed class WindowsAuthenticationEventArgs : EventArgs {
    IPrincipal _User;
    readonly HttpContext _Context;
    readonly WindowsIdentity _Identity;

    public IPrincipal User {
      get => _User;
      set => _User = value;
    }

    public HttpContext Context => _Context;

    public WindowsIdentity Identity => _Identity;

    public WindowsAuthenticationEventArgs(WindowsIdentity identity, HttpContext context) {
      _Identity = identity;
      _Context = context;
    }
  }

  public delegate void WindowsAuthenticationEventHandler(object sender, WindowsAuthenticationEventArgs e);

  public sealed class WindowsAuthenticationModule : IHttpModule {
    WindowsAuthenticationEventHandler _eventHandler;

    // The anonymous identity and principal are static for reuse (Windows only).
    static WindowsIdentity s_anonymousIdentity;
    static WindowsPrincipal s_anonymousPrincipal;

    public WindowsAuthenticationModule() { }

    public event WindowsAuthenticationEventHandler Authenticate {
      add { _eventHandler += value; }
      remove { _eventHandler -= value; }
    }

    public void Dispose() { }

    public void Init(HttpApplication app) => app.AuthenticateRequest += OnEnter;

    [SupportedOSPlatform("windows")]
    static WindowsIdentity AnonymousIdentity => s_anonymousIdentity ??= WindowsIdentity.GetAnonymous();

    [SupportedOSPlatform("windows")]
    internal static WindowsPrincipal AnonymousPrincipal => s_anonymousPrincipal ??= new WindowsPrincipal(AnonymousIdentity);

    // Custom handlers may create their own IPrincipal from the WindowsIdentity.
    void OnAuthenticate(WindowsAuthenticationEventArgs e, IPrincipal serverUser) {
      _eventHandler?.Invoke(this, e);

      if (DefaultAuthenticationModule.HasNoUser(e.Context)) {
        if (e.User != null)
          e.Context.User = e.User;
        else if (OperatingSystem.IsWindows() && e.Identity != null && e.Identity == s_anonymousIdentity)
          e.Context.User = AnonymousPrincipal;
        else if (OperatingSystem.IsWindows() && e.Identity != null)
          e.Context.User = new WindowsPrincipal(e.Identity);
        else
          e.Context.User = serverUser;
      }
    }

    void OnEnter(object source, EventArgs eventArgs) {
      if (!IsEnabled) return;

      HttpApplication app = (HttpApplication)source;
      HttpContext context = app.Context;
      IPrincipal user = context.User;
      WindowsIdentity identity = null;
      bool windowsUser = false;

      if (user?.Identity is WindowsIdentity wi) {
        identity = wi;
        windowsUser = true;
      }
      else if (user?.Identity is ClaimsIdentity ci && ci.IsAuthenticated && IsWindowsAuthenticationType(ci.AuthenticationType)) {
        windowsUser = true;
      }
      else if (OperatingSystem.IsWindows() && (user?.Identity == null || !user.Identity.IsAuthenticated)) {
        identity = AnonymousIdentity;
        user = null;
        windowsUser = true;
      }

      if (!windowsUser) return;

      // Clear Context.User for backward compatibility: it is set in OnAuthenticate.
      context.User = null;
      OnAuthenticate(new WindowsAuthenticationEventArgs(identity, context), user);
    }

    static bool IsWindowsAuthenticationType(string authenticationType) =>
      string.Equals(authenticationType, "Negotiate", StringComparison.OrdinalIgnoreCase)
      || string.Equals(authenticationType, "NTLM", StringComparison.OrdinalIgnoreCase)
      || string.Equals(authenticationType, "Kerberos", StringComparison.OrdinalIgnoreCase);

    // 4.8 cached this per app domain; FormsAuthentication.Mode is itself read once from config.
    internal static bool IsEnabled => FormsAuthentication.Mode == AuthenticationMode.Windows;
  }

  public sealed class FileAuthorizationModule : IHttpModule {
    public FileAuthorizationModule() { }

    public static bool CheckFileAccessForUser(string virtualPath, IntPtr token, string verb) {
      if (virtualPath == null) throw new ArgumentNullException(nameof(virtualPath));
      if (token == IntPtr.Zero) throw new ArgumentNullException(nameof(token));
      if (verb == null) throw new ArgumentNullException(nameof(verb));

      string absolute = VirtualPathUtility.IsAppRelative(virtualPath) ? VirtualPathUtility.ToAbsolute(virtualPath) : virtualPath;
      string appPath = VirtualPathUtility.AppendTrailingSlash(HttpRuntime.AppDomainAppVirtualPath ?? "/");
      if (!VirtualPathUtility.IsAbsolute(absolute)
          || !(VirtualPathUtility.AppendTrailingSlash(absolute).StartsWith(appPath, StringComparison.OrdinalIgnoreCase)))
        throw new ArgumentException(FileAuthSR.Virtual_path_outside_application_not_supported, nameof(virtualPath));

      // No ACLs off Windows: access is allowed.
      if (!OperatingSystem.IsWindows()) return true;

      int iAccess = (verb == "GET" || verb == "POST" || verb == "HEAD" || verb == "OPTIONS") ? 1 : 3;
      using var identity = new WindowsIdentity(token);
      return IsAccessAllowed(System.Web.Hosting.HostingEnvironment.MapPath(absolute), identity, iAccess);
    }

    public void Init(HttpApplication app) => app.AuthorizeRequest += OnEnter;

    public void Dispose() { }

    void OnEnter(object source, EventArgs eventArgs) {
      HttpApplication app = (HttpApplication)source;
      HttpContext context = app.Context;

      if (!IsUserAllowedToFile(context, null)) {
        context.Response.StatusCode = 401;
        context.Response.SubStatusCode = 3;
        WriteErrorMessage(context);
        app.CompleteRequest();
      }
    }

    internal static bool IsWindowsIdentity(HttpContext context) => context.User?.Identity is WindowsIdentity;

    static bool IsUserAllowedToFile(HttpContext context, string fileName) {
      // Not Windows authentication, or not a Windows user: allow access.
      if (!WindowsAuthenticationModule.IsEnabled || !OperatingSystem.IsWindows() || !IsWindowsIdentity(context)) return true;

      fileName ??= context.Request.PhysicalPath;
      string method = context.Request.HttpMethod;
      int iAccess = (method == "GET" || method == "POST" || method == "HEAD" || method == "OPTIONS") ? 1 : 3;
      return IsAccessAllowed(fileName, (WindowsIdentity)context.User.Identity, iAccess);
    }

    // 4.8's FileSecurityDescriptorWrapper.IsAccessAllowed: iAccess 1 is read, 3 is read and write. A file or folder that doesn't
    // exist (an MVC route) has no security descriptor, and access is allowed.
    [SupportedOSPlatform("windows")]
    static bool IsAccessAllowed(string fileName, WindowsIdentity identity, int iAccess) {
      if (string.IsNullOrEmpty(fileName)) return true;

      FileSystemSecurity security;
      try {
        if (File.Exists(fileName)) security = new FileInfo(fileName).GetAccessControl(AccessControlSections.Access);
        else if (Directory.Exists(fileName)) security = new DirectoryInfo(fileName).GetAccessControl(AccessControlSections.Access);
        else return true;
      }
      catch (UnauthorizedAccessException) { return false; }
      catch (IOException) { return true; }

      FileSystemRights needed = FileSystemRights.ReadData;
      if (iAccess == 3) needed |= FileSystemRights.WriteData;

      var sids = new System.Collections.Generic.HashSet<SecurityIdentifier>();
      if (identity.User != null) sids.Add(identity.User);
      if (identity.Groups != null)
        foreach (var g in identity.Groups.OfType<SecurityIdentifier>()) sids.Add(g);
      if (identity.IsAnonymous) sids.Add(new SecurityIdentifier(WellKnownSidType.AnonymousSid, null));

      FileSystemRights allowed = 0, denied = 0;
      foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier))) {
        if (rule.IdentityReference is not SecurityIdentifier sid || !sids.Contains(sid)) continue;
        if (rule.AccessControlType == AccessControlType.Deny) denied |= rule.FileSystemRights;
        else allowed |= rule.FileSystemRights;
      }
      return (needed & denied) == 0 && (allowed & needed) == needed;
    }

    // 4.8's FileAccessFailedErrorFormatter.
    static void WriteErrorMessage(HttpContext context) {
      string app = HttpRuntime.AppDomainAppVirtualPath ?? "/";
      context.Response.Write(
        "<html>\r\n    <head>\r\n        <title>" + FileAuthSR.Assess_Denied_Title + "</title>\r\n    </head>\r\n    <body bgcolor=\"white\">\r\n" +
        "            <span><H1>Server Error in '" + HttpUtility.HtmlEncode(app) + "' Application.<hr width=100% size=1 color=silver></H1>\r\n" +
        "            <h2> <i>" + FileAuthSR.Assess_Denied_Title + "</i> </h2></span>\r\n" +
        "            <b> Description: </b>" + FileAuthSR.Assess_Denied_Description3 + "\r\n" +
        "            <br><br>\r\n            <b> " + FileAuthSR.Assess_Denied_Section_Title3 + ": </b>" + FileAuthSR.Assess_Denied_Misc_Content3_2 + "<br><br>\r\n" +
        "    </body>\r\n</html>\r\n");
    }
  }

  // Messages from the .NET Framework System.Web resources (reference source System.Web.txt) used by Windows authentication.
  internal static class FileAuthSR {
    internal const string Virtual_path_outside_application_not_supported = "Virtual path outside of the current application is not supported.";
    internal const string Assess_Denied_Title = "Access is denied.";
    internal const string Assess_Denied_Description3 = "An error occurred while accessing the resources required to serve this request. You might not have permission to view the requested resources.";
    internal const string Assess_Denied_Section_Title3 = "Error message 401.3";
    // 4.8 named the file only when the app had path discovery permission; the text without the path is used.
    internal const string Assess_Denied_Misc_Content3_2 = "You do not have permission to view this directory or page using the credentials you supplied (access denied due to Access Control Lists). Ask the Web server's administrator to give you access.";
  }
}
