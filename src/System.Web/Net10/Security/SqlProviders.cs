// 4.8's SqlMembershipProvider and SqlRoleProvider, with their public API and their Initialize (the settings 4.8 read and the
// checks it made, so configuration errors surface as they did). Talking to the aspnet_* schema needs a SQL Server data provider
// (System.Data.SqlClient / Microsoft.Data.SqlClient), which this System.Web does not depend on; every data method throws
// PlatformNotSupportedException. Use a custom MembershipProvider / RoleProvider (or derive from these) instead.
#nullable disable
using System.Collections.Specialized;
using System.Configuration.Provider;
using System.Text.RegularExpressions;
using System.Web.Configuration;
using System.Web.Util;

namespace System.Web.Security {
  public class SqlMembershipProvider : MembershipProvider {
    internal const string NotSupportedMessage =
      "SqlMembershipProvider needs a SQL Server data provider, which System.Web on .NET 10 does not include. Configure a custom MembershipProvider (for example one over ASP.NET Core Identity or your own user store) in <membership><providers>.";

    bool _EnablePasswordRetrieval;
    bool _EnablePasswordReset;
    bool _RequiresQuestionAndAnswer;
    string _AppName;
    bool _RequiresUniqueEmail;
    int _MaxInvalidPasswordAttempts;
    int _CommandTimeout;
    int _PasswordAttemptWindow;
    int _MinRequiredPasswordLength;
    int _MinRequiredNonalphanumericCharacters;
    string _PasswordStrengthRegularExpression;
    int? _passwordStrengthRegexTimeout;
    MembershipPasswordFormat _PasswordFormat;
    MembershipPasswordCompatibilityMode _LegacyPasswordCompatibilityMode = MembershipPasswordCompatibilityMode.Framework20;
    string _sqlConnectionString;

    public SqlMembershipProvider() { }

    public override void Initialize(string name, NameValueCollection config) {
      ArgumentNullException.ThrowIfNull(config);
      if (string.IsNullOrEmpty(name)) name = "SqlMembershipProvider";
      if (string.IsNullOrEmpty(config["description"])) {
        config.Remove("description");
        config.Add("description", MembershipSR.MembershipSqlProvider_description);
      }
      base.Initialize(name, config);

      _EnablePasswordRetrieval = SecUtility.GetBooleanValue(config, "enablePasswordRetrieval", false);
      _EnablePasswordReset = SecUtility.GetBooleanValue(config, "enablePasswordReset", true);
      _RequiresQuestionAndAnswer = SecUtility.GetBooleanValue(config, "requiresQuestionAndAnswer", true);
      _RequiresUniqueEmail = SecUtility.GetBooleanValue(config, "requiresUniqueEmail", true);
      _MaxInvalidPasswordAttempts = SecUtility.GetIntValue(config, "maxInvalidPasswordAttempts", 5, false, 0);
      _PasswordAttemptWindow = SecUtility.GetIntValue(config, "passwordAttemptWindow", 10, false, 0);
      _MinRequiredPasswordLength = SecUtility.GetIntValue(config, "minRequiredPasswordLength", 7, false, 128);
      _MinRequiredNonalphanumericCharacters = SecUtility.GetIntValue(config, "minRequiredNonalphanumericCharacters", 1, true, 128);
      _passwordStrengthRegexTimeout = SecUtility.GetNullableIntValue(config, "passwordStrengthRegexTimeout");

      _PasswordStrengthRegularExpression = config["passwordStrengthRegularExpression"];
      if (_PasswordStrengthRegularExpression != null) {
        _PasswordStrengthRegularExpression = _PasswordStrengthRegularExpression.Trim();
        if (_PasswordStrengthRegularExpression.Length != 0) {
          try { _ = new Regex(_PasswordStrengthRegularExpression); }
          catch (ArgumentException e) { throw new ProviderException(e.Message, e); }
        }
      }
      else {
        _PasswordStrengthRegularExpression = string.Empty;
      }
      if (_MinRequiredNonalphanumericCharacters > _MinRequiredPasswordLength)
        throw new HttpException(MembershipSR.MinRequiredNonalphanumericCharacters_can_not_be_more_than_MinRequiredPasswordLength);

      _CommandTimeout = SecUtility.GetIntValue(config, "commandTimeout", 30, true, 0);
      _AppName = config["applicationName"];
      if (string.IsNullOrEmpty(_AppName)) _AppName = SecUtility.GetDefaultAppName();
      if (_AppName.Length > 256) throw new ProviderException(MembershipSR.Provider_application_name_too_long);

      _PasswordFormat = (config["passwordFormat"] ?? "Hashed") switch {
        "Clear" => MembershipPasswordFormat.Clear,
        "Encrypted" => MembershipPasswordFormat.Encrypted,
        "Hashed" => MembershipPasswordFormat.Hashed,
        _ => throw new ProviderException(MembershipSR.Provider_bad_password_format),
      };
      if (PasswordFormat == MembershipPasswordFormat.Hashed && EnablePasswordRetrieval)
        throw new ProviderException(MembershipSR.Provider_can_not_retrieve_hashed_password);

      _sqlConnectionString = SecUtility.GetConnectionString(config);

      string temp = config["passwordCompatMode"];
      if (!string.IsNullOrEmpty(temp)) _LegacyPasswordCompatibilityMode = Enum.Parse<MembershipPasswordCompatibilityMode>(temp);

      foreach (var k in new[] { "connectionStringName", "connectionString", "enablePasswordRetrieval", "enablePasswordReset", "requiresQuestionAndAnswer",
                                "applicationName", "requiresUniqueEmail", "maxInvalidPasswordAttempts", "passwordAttemptWindow", "commandTimeout",
                                "passwordFormat", "name", "minRequiredPasswordLength", "minRequiredNonalphanumericCharacters",
                                "passwordStrengthRegularExpression", "passwordCompatMode", "passwordStrengthRegexTimeout" })
        config.Remove(k);
      if (config.Count > 0) {
        string attribUnrecognized = config.GetKey(0);
        if (!string.IsNullOrEmpty(attribUnrecognized)) throw new ProviderException(MembershipSR.Format(MembershipSR.Provider_unrecognized_attribute, attribUnrecognized));
      }
    }

    public override bool EnablePasswordRetrieval => _EnablePasswordRetrieval;
    public override bool EnablePasswordReset => _EnablePasswordReset;
    public override bool RequiresQuestionAndAnswer => _RequiresQuestionAndAnswer;
    public override bool RequiresUniqueEmail => _RequiresUniqueEmail;
    public override MembershipPasswordFormat PasswordFormat => _PasswordFormat;
    public override int MaxInvalidPasswordAttempts => _MaxInvalidPasswordAttempts;
    public override int PasswordAttemptWindow => _PasswordAttemptWindow;
    public override int MinRequiredPasswordLength => _MinRequiredPasswordLength;
    public override int MinRequiredNonAlphanumericCharacters => _MinRequiredNonalphanumericCharacters;
    public override string PasswordStrengthRegularExpression => _PasswordStrengthRegularExpression;

    public override string ApplicationName {
      get => _AppName;
      set {
        if (string.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(value));
        if (value.Length > 256) throw new ProviderException(MembershipSR.Provider_application_name_too_long);
        _AppName = value;
      }
    }

    static Exception NotSupported() => new PlatformNotSupportedException(NotSupportedMessage);

    public override MembershipUser CreateUser(string username, string password, string email, string passwordQuestion, string passwordAnswer, bool isApproved, object providerUserKey, out MembershipCreateStatus status) => throw NotSupported();
    public override bool ChangePasswordQuestionAndAnswer(string username, string password, string newPasswordQuestion, string newPasswordAnswer) => throw NotSupported();
    public override string GetPassword(string username, string passwordAnswer) => throw NotSupported();
    public override bool ChangePassword(string username, string oldPassword, string newPassword) => throw NotSupported();
    public override string ResetPassword(string username, string passwordAnswer) => throw NotSupported();
    public override void UpdateUser(MembershipUser user) => throw NotSupported();
    public override bool ValidateUser(string username, string password) => throw NotSupported();
    public override bool UnlockUser(string username) => throw NotSupported();
    public override MembershipUser GetUser(object providerUserKey, bool userIsOnline) => throw NotSupported();
    public override MembershipUser GetUser(string username, bool userIsOnline) => throw NotSupported();
    public override string GetUserNameByEmail(string email) => throw NotSupported();
    public override bool DeleteUser(string username, bool deleteAllRelatedData) => throw NotSupported();
    public override MembershipUserCollection GetAllUsers(int pageIndex, int pageSize, out int totalRecords) => throw NotSupported();
    public override int GetNumberOfUsersOnline() => throw NotSupported();
    public override MembershipUserCollection FindUsersByName(string usernameToMatch, int pageIndex, int pageSize, out int totalRecords) => throw NotSupported();
    public override MembershipUserCollection FindUsersByEmail(string emailToMatch, int pageIndex, int pageSize, out int totalRecords) => throw NotSupported();

    public virtual string GeneratePassword() =>
      Membership.GeneratePassword(MinRequiredPasswordLength < 14 ? 14 : MinRequiredPasswordLength, MinRequiredNonAlphanumericCharacters);
  }

  public class SqlRoleProvider : RoleProvider {
    internal const string NotSupportedMessage =
      "SqlRoleProvider needs a SQL Server data provider, which System.Web on .NET 10 does not include. Configure a custom RoleProvider in <roleManager><providers>.";

    string _AppName;
    int _CommandTimeout;
    string _sqlConnectionString;

    public SqlRoleProvider() { }

    public override void Initialize(string name, NameValueCollection config) {
      ArgumentNullException.ThrowIfNull(config);
      if (string.IsNullOrEmpty(name)) name = "SqlRoleProvider";
      if (string.IsNullOrEmpty(config["description"])) {
        config.Remove("description");
        config.Add("description", MembershipSR.RoleSqlProvider_description);
      }
      base.Initialize(name, config);

      _CommandTimeout = SecUtility.GetIntValue(config, "commandTimeout", 30, true, 0);
      _sqlConnectionString = SecUtility.GetConnectionString(config);
      _AppName = config["applicationName"];
      if (string.IsNullOrEmpty(_AppName)) _AppName = SecUtility.GetDefaultAppName();
      if (_AppName.Length > 256) throw new ProviderException(MembershipSR.Provider_application_name_too_long);

      config.Remove("connectionString");
      config.Remove("connectionStringName");
      config.Remove("applicationName");
      config.Remove("commandTimeout");
      if (config.Count > 0) {
        string attribUnrecognized = config.GetKey(0);
        if (!string.IsNullOrEmpty(attribUnrecognized)) throw new ProviderException(MembershipSR.Format(MembershipSR.Provider_unrecognized_attribute, attribUnrecognized));
      }
    }

    public override string ApplicationName {
      get => _AppName;
      set {
        _AppName = value;
        if (_AppName.Length > 256) throw new ProviderException(MembershipSR.Provider_application_name_too_long);
      }
    }

    static Exception NotSupported() => new PlatformNotSupportedException(NotSupportedMessage);

    public override bool IsUserInRole(string username, string roleName) => throw NotSupported();
    public override string[] GetRolesForUser(string username) => throw NotSupported();
    public override void CreateRole(string roleName) => throw NotSupported();
    public override bool DeleteRole(string roleName, bool throwOnPopulatedRole) => throw NotSupported();
    public override bool RoleExists(string roleName) => throw NotSupported();
    public override void AddUsersToRoles(string[] usernames, string[] roleNames) => throw NotSupported();
    public override void RemoveUsersFromRoles(string[] usernames, string[] roleNames) => throw NotSupported();
    public override string[] GetUsersInRole(string roleName) => throw NotSupported();
    public override string[] GetAllRoles() => throw NotSupported();
    public override string[] FindUsersInRole(string roleName, string usernameToMatch) => throw NotSupported();
  }
}
