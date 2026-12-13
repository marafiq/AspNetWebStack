// 4.8's WindowsTokenRoleProvider (System.Web/Security/WindowsTokenRoleProvider.cs). 4.8 asked webengine's native
// IsUserInRole / GetGroupsForUser about the user's token; here WindowsPrincipal.IsInRole and the token's groups translated
// to NTAccount names give the same answers. A Windows token exists only on Windows: elsewhere IsUserInRole and
// GetRolesForUser throw PlatformNotSupportedException (Initialize and the management methods behave as in 4.8).
// 4.8's AspNetHostingPermission demand is gone (no CAS).
#nullable disable
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration.Provider;
using System.Globalization;
using System.Security.Principal;
using System.Threading;
using System.Web.Hosting;
using System.Web.Util;

namespace System.Web.Security {
  public class WindowsTokenRoleProvider : RoleProvider {
    private static string _MachineName = null;
    private string _AppName;

    public WindowsTokenRoleProvider() { }

    public override string ApplicationName {
      get { return _AppName; }
      set {
        _AppName = value;
        if (_AppName.Length > 256) throw new ProviderException(WindowsTokenSR.Provider_application_name_too_long);
      }
    }

    public override void Initialize(string name, NameValueCollection config) {
      if (string.IsNullOrEmpty(name)) name = "WindowsTokenProvider";
      if (string.IsNullOrEmpty(config["description"])) {
        config.Remove("description");
        config.Add("description", WindowsTokenSR.RoleWindowsTokenProvider_description);
      }
      base.Initialize(name, config);

      if (config == null) throw new ArgumentNullException("config");
      _AppName = config["applicationName"];
      if (string.IsNullOrEmpty(_AppName)) _AppName = SecUtility.GetDefaultAppName();

      if (_AppName.Length > 256) throw new ProviderException(WindowsTokenSR.Provider_application_name_too_long);

      config.Remove("applicationName");
      if (config.Count > 0) {
        string attribUnrecognized = config.GetKey(0);
        if (!string.IsNullOrEmpty(attribUnrecognized))
          throw new ProviderException(string.Format(CultureInfo.CurrentCulture, WindowsTokenSR.Provider_unrecognized_attribute, attribUnrecognized));
      }
    }

    public bool IsUserInRole(string username, WindowsBuiltInRole role) {
      if (username == null) throw new ArgumentNullException("username");
      username = username.Trim();
      if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException(WindowsTokenSR.Windows_only);
      WindowsIdentity wi = GetCurrentWindowsIdentityAndCheckName(username);
      if (username.Length < 1) return false;

      WindowsPrincipal wp = new WindowsPrincipal(wi);
      return wp.IsInRole(role);
    }

    public override bool IsUserInRole(string username, string roleName) {
      if (username == null) throw new ArgumentNullException("username");
      username = username.Trim();
      if (roleName == null) throw new ArgumentNullException("roleName");
      roleName = roleName.Trim();
      if (username.Length < 1) return false;
      if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException(WindowsTokenSR.Windows_only);
      WindowsIdentity wi = GetCurrentWindowsIdentityAndCheckName(username);
      try {
        var wp = new WindowsPrincipal(wi);
        if (wp.IsInRole(roleName)) return true;
        // webengine also matched a local group named without the machine name.
        if (roleName.IndexOf('\\') < 0) {
          foreach (string role in GetRolesForUser(username))
            if (string.Equals(role, roleName, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
      }
      catch (SystemException e) {
        throw new ProviderException(string.Format(CultureInfo.CurrentCulture, WindowsTokenSR.API_failed_due_to_error, e.Message));
      }
    }

    public override string[] GetRolesForUser(string username) {
      if (username == null) throw new ArgumentNullException("username");
      username = username.Trim();
      if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException(WindowsTokenSR.Windows_only);
      WindowsIdentity wi = GetCurrentWindowsIdentityAndCheckName(username);
      if (username.Length < 1) return new string[0];

      var roles = new List<string>();
      try {
        if (wi.Groups != null) {
          foreach (IdentityReference group in wi.Groups) {
            try {
              if (group.Translate(typeof(NTAccount)) is NTAccount account) roles.Add(account.Value);
            }
            catch (IdentityNotMappedException) { } // webengine skipped groups without a name too
          }
        }
      }
      catch (SystemException e) {
        throw new ProviderException(string.Format(CultureInfo.CurrentCulture, WindowsTokenSR.API_failed_due_to_error, e.Message));
      }
      return AddLocalGroupsWithoutDomainNames(roles.ToArray());
    }

    private static string[] AddLocalGroupsWithoutDomainNames(string[] roles) {
      string computerName = GetMachineName();
      int len = computerName.Length;

      for (int iter = 0; iter < roles.Length; iter++) {
        roles[iter] = roles[iter].Trim();
        if (roles[iter].ToLower(CultureInfo.InvariantCulture).StartsWith(computerName, StringComparison.Ordinal)) // Is it a local group?
          roles[iter] = roles[iter].Substring(len);
      }
      return roles;
    }

    public override void CreateRole(string roleName) => throw new ProviderException(WindowsTokenSR.Windows_Token_API_not_supported);

    public override bool DeleteRole(string roleName, bool throwOnPopulatedRole) => throw new ProviderException(WindowsTokenSR.Windows_Token_API_not_supported);

    public override bool RoleExists(string roleName) => throw new ProviderException(WindowsTokenSR.Windows_Token_API_not_supported);

    public override void AddUsersToRoles(string[] usernames, string[] roleNames) => throw new ProviderException(WindowsTokenSR.Windows_Token_API_not_supported);

    public override void RemoveUsersFromRoles(string[] usernames, string[] roleNames) => throw new ProviderException(WindowsTokenSR.Windows_Token_API_not_supported);

    public override string[] GetUsersInRole(string roleName) => throw new ProviderException(WindowsTokenSR.Windows_Token_API_not_supported);

    public override string[] GetAllRoles() => throw new ProviderException(WindowsTokenSR.Windows_Token_API_not_supported);

    public override string[] FindUsersInRole(string roleName, string usernameToMatch) => throw new ProviderException(WindowsTokenSR.Windows_Token_API_not_supported);

    private static string GetMachineName() {
      if (_MachineName == null) _MachineName = (Environment.MachineName + "\\").ToLower(CultureInfo.InvariantCulture);
      return _MachineName;
    }

    private static WindowsIdentity GetCurrentWindowsIdentityAndCheckName(string userName) {
      IPrincipal user = HostingEnvironment.IsHosted ? HttpContext.Current?.User : Thread.CurrentPrincipal;
      if (user == null || !(user.Identity is WindowsIdentity))
        throw new ProviderException(WindowsTokenSR.API_supported_for_current_user_only);
      if (!string.Equals(userName, user.Identity.Name, StringComparison.OrdinalIgnoreCase))
        throw new ProviderException(WindowsTokenSR.API_supported_for_current_user_only);
      return (WindowsIdentity)user.Identity;
    }
  }

  // Messages from the .NET Framework System.Web resources (reference source System.Web.txt).
  internal static class WindowsTokenSR {
    internal const string RoleWindowsTokenProvider_description = "Windows token role provider.";
    internal const string Provider_application_name_too_long = "The application name is too long.";
    internal const string Provider_unrecognized_attribute = "Attribute not recognized '{0}'";
    internal const string API_supported_for_current_user_only = "Method is only supported if the user name parameter matches the user name in the current Windows Identity.";
    internal const string API_failed_due_to_error = "API failed due to error '{0}'";
    internal const string Windows_Token_API_not_supported = "The configured Role Provider (WindowsTokenRoleProvider) relies upon Windows authentication to determine the groups that the user is allowed to be a member of. ASP.NET Role Manager cannot be used to manage Windows users and groups. Please use the SQLRoleProvider if you would like to support custom user/role assignment.";
    // Not a 4.8 message: .NET 10 only.
    internal const string Windows_only = "WindowsTokenRoleProvider needs a Windows token and is only supported on Windows.";
  }
}
