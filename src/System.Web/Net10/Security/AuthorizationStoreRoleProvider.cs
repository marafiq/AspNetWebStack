// 4.8's AuthorizationStoreRoleProvider (System.Web/Security/AuthStoreRoleProvider.cs), ported from reference source.
// The provider is a thin wrapper over Windows Authorization Manager (AzMan): every role operation goes through the
// AzRoles COM objects (Microsoft.Interop.Security.AzRoles, late bound), which do not exist on .NET 10. Initialize,
// the properties and the argument checks are 4.8's; each role operation throws PlatformNotSupportedException where 4.8
// would have opened the authorization store. The AspNetHostingPermission checks are gone (no CAS on .NET 10).
#nullable disable
using System.Collections.Specialized;
using System.Configuration;
using System.Configuration.Provider;
using System.Web.Configuration;
using System.Web.Util;

namespace System.Web.Security {
  public class AuthorizationStoreRoleProvider : RoleProvider {
    public AuthorizationStoreRoleProvider() { }

    public override string ApplicationName {
      get { return _AppName; }
      set {
        if (_AppName != value) {
          if (value.Length > 256) throw new ProviderException(MembershipSR.Provider_application_name_too_long);
          _AppName = value;
          _InitAppDone = false;
        }
      }
    }

    public string ScopeName {
      get { return _ScopeName; }
      set {
        if (_ScopeName != value) {
          _ScopeName = value;
          _InitAppDone = false;
        }
      }
    }

    public int CacheRefreshInterval {
      get { return _CacheRefreshInterval; }
    }

    public override void Initialize(string name, NameValueCollection config) {
      if (string.IsNullOrEmpty(name)) name = "AuthorizationStoreRoleProvider";
      if (config == null) throw new ArgumentNullException("config");
      if (string.IsNullOrEmpty(config["description"])) {
        config.Remove("description");
        config.Add("description", AzManSR.RoleAuthStoreProvider_description);
      }
      base.Initialize(name, config);

      _CacheRefreshInterval = SecUtility.GetIntValue(config, "cacheRefreshInterval", 60, false, 0);

      _ScopeName = config["scopeName"];
      if (_ScopeName != null && _ScopeName.Length == 0) _ScopeName = null;

      _ConnectionString = config["connectionStringName"];
      if (_ConnectionString == null || _ConnectionString.Length < 1)
        throw new ProviderException(MembershipSR.Connection_name_not_specified);
      // 4.8 read <connectionStrings> of the application (RuntimeConfig.GetAppConfig()).
      ConnectionStringSettings connObj = WebConfigurationManager.ConnectionStrings[_ConnectionString];
      if (connObj == null)
        throw new ProviderException(MembershipSR.Format(MembershipSR.Connection_string_not_found, _ConnectionString));
      if (string.IsNullOrEmpty(connObj.ConnectionString))
        throw new ProviderException(MembershipSR.Format(MembershipSR.Connection_string_not_found, _ConnectionString));

      _ConnectionString = connObj.ConnectionString;
      _AppName = config["applicationName"];
      if (string.IsNullOrEmpty(_AppName)) _AppName = SecUtility.GetDefaultAppName();

      if (_AppName.Length > 256) throw new ProviderException(MembershipSR.Provider_application_name_too_long);

      config.Remove("connectionStringName");
      config.Remove("cacheRefreshInterval");
      config.Remove("applicationName");
      config.Remove("scopeName");
      if (config.Count > 0) {
        string attribUnrecognized = config.GetKey(0);
        if (!string.IsNullOrEmpty(attribUnrecognized))
          throw new ProviderException(MembershipSR.Format(MembershipSR.Provider_unrecognized_attribute, attribUnrecognized));
      }
    }

    public override bool IsUserInRole(string username, string roleName) {
      SecUtility.CheckParameter(ref username, true, false, true, 0, "username");
      if (username.Length < 1) return false;
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      throw AzManSR.NotSupported();
    }

    public override string[] GetRolesForUser(string username) {
      SecUtility.CheckParameter(ref username, true, false, true, 0, "username");
      if (username.Length < 1) return new string[0];
      throw AzManSR.NotSupported();
    }

    public override void CreateRole(string roleName) {
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      throw AzManSR.NotSupported();
    }

    public override bool DeleteRole(string roleName, bool throwOnPopulatedRole) {
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      throw AzManSR.NotSupported();
    }

    public override bool RoleExists(string roleName) {
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      throw AzManSR.NotSupported();
    }

    public override void AddUsersToRoles(string[] usernames, string[] roleNames) {
      SecUtility.CheckArrayParameter(ref roleNames, true, true, true, 0, "roleNames");
      SecUtility.CheckArrayParameter(ref usernames, true, true, true, 0, "usernames");
      throw AzManSR.NotSupported();
    }

    public override void RemoveUsersFromRoles(string[] userNames, string[] roleNames) {
      SecUtility.CheckArrayParameter(ref roleNames, true, true, true, 0, "roleNames");
      SecUtility.CheckArrayParameter(ref userNames, true, true, true, 0, "userNames");
      throw AzManSR.NotSupported();
    }

    public override string[] GetUsersInRole(string roleName) {
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      throw AzManSR.NotSupported();
    }

    public override string[] GetAllRoles() {
      throw AzManSR.NotSupported();
    }

    // 4.8 never implemented this one either.
    public override string[] FindUsersInRole(string roleName, string usernameToMatch) {
      throw new NotImplementedException();
    }

    private string _AppName;
    private string _ConnectionString;
    private int _CacheRefreshInterval;
    private string _ScopeName;
    // 4.8 reopened the AzMan application when ApplicationName or ScopeName changed; kept for that shape, nothing reads it.
    private bool _InitAppDone;
  }

  // Messages from the .NET Framework System.Web resources used by AuthorizationStoreRoleProvider.
  internal static class AzManSR {
    internal const string RoleAuthStoreProvider_description = "Authorization store role provider.";
    internal const string Platform_not_supported =
      "AuthorizationStoreRoleProvider needs Windows Authorization Manager (AzMan) through its COM interop assembly " +
      "(Microsoft.Interop.Security.AzRoles), which is not available on .NET 10. Its configuration is read and validated, " +
      "but role operations are not supported. Use another role provider (for example SqlRoleProvider or WindowsTokenRoleProvider).";
    internal static PlatformNotSupportedException NotSupported() => new PlatformNotSupportedException(Platform_not_supported);
  }
}
