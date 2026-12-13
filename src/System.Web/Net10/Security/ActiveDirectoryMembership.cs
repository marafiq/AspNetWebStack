// 4.8's ActiveDirectoryMembershipProvider, ActiveDirectoryMembershipUser and ActiveDirectoryConnectionProtection
// (System.Web/Security/ADMembershipProvider.cs, ADMembershipUser.cs), ported from reference source.
//
// ActiveDirectoryMembershipUser is ported whole (it has no directory dependency).
//
// ActiveDirectoryMembershipProvider: Initialize keeps 4.8's configuration validation (attribute parsing, defaults, the
// ProviderException texts, the unrecognized-attribute rejection) for everything that can be checked without the directory.
// The directory work itself needs System.DirectoryServices / System.DirectoryServices.Protocols (and on 4.8 the ADSI COM
// path cracker), which this assembly does not reference: every operation that would talk to the directory throws
// PlatformNotSupportedException after the checks 4.8 makes before contacting it. Dropped from Initialize, each marked below:
// the bind to RootDSE (and with it the Secure-protection negotiation, the AD/ADAM detection, the GC-port and container
// checks), the schema checks on attribute mappings (existence on the user class, syntax, single-valued, rangeUpper
// lengths), the domain/forest lookup and the LDAP connection for validation. The CAS demands and the hosting-permission
// check are gone (no CAS on .NET 10).
#nullable disable
using System.Collections;
using System.Collections.Specialized;
using System.Configuration;
using System.Configuration.Provider;
using System.Globalization;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Web.Configuration;
using System.Web.Util;

namespace System.Web.Security {
  public enum ActiveDirectoryConnectionProtection {
    None = 0,
    Ssl = 1,
    SignAndSeal = 2
  }

  public class ActiveDirectoryMembershipProvider : MembershipProvider {
    // keeps track of whether the provider has already been initialized
    private bool initialized = false;

    // configuration parameters common to all membership providers
    private string adConnectionString;
    private bool enablePasswordRetrieval = false;
    private bool enablePasswordReset;
    private bool enableSearchMethods;
    private bool requiresQuestionAndAnswer;
    private string appName;
    private bool requiresUniqueEmail;
    private int maxInvalidPasswordAttempts;
    private int passwordAttemptWindow;
    private int passwordAnswerAttemptLockoutDuration;
    private int minRequiredPasswordLength;
    private int minRequiredNonalphanumericCharacters;
    private string passwordStrengthRegularExpression;
    private MembershipPasswordCompatibilityMode _LegacyPasswordCompatibilityMode = MembershipPasswordCompatibilityMode.Framework20;
    private int? passwordStrengthRegexTimeout;

    // what 4.8 kept in DirectoryInformation and can be read from the connection string and attributes alone
    private string connectionProtection;
    private string serverName;
    private int port = 389;
    private bool portSpecified;
    private string containerDN;
    private int clientSearchTimeout = -1;
    private int serverSearchTimeout = -1;
    private TimeUnit timeoutUnit = TimeUnit.Unknown;

    // custom schema mappings (and their default values)
    private string attributeMapUsername = "userPrincipalName";
    private string attributeMapEmail = "mail";
    private string attributeMapPasswordQuestion = null;
    private string attributeMapPasswordAnswer = null;
    private string attributeMapFailedPasswordAnswerCount = null;
    private string attributeMapFailedPasswordAnswerTime = null;
    private string attributeMapFailedPasswordAnswerLockoutTime = null;

    // maximum lengths for the different string properties (4.8 lowered them to the schema's rangeUpper; not read here)
    private int maxUsernameLength = 256;
    private int maxUsernameLengthForCreation = 64;
    private int maxPasswordLength = 128;
    private int maxCommentLength = 1024;
    private int maxEmailLength = 256;
    private int maxPasswordQuestionLength = 256;
    private int maxPasswordAnswerLength = 128;

    private Hashtable attributesInUse = new Hashtable(StringComparer.OrdinalIgnoreCase);
    private bool usernameIsSAMAccountName = false;
    private bool usernameIsUPN = true;

    // password size for autogenerating password
    private const int PASSWORD_SIZE = 14;

    public ActiveDirectoryMembershipProvider() { }

    public override string ApplicationName {
      get {
        if (!initialized) throw new InvalidOperationException(ADMembershipSR.ADMembership_Provider_not_initialized);
        return appName;
      }
      set { throw new NotSupportedException(ADMembershipSR.ADMembership_Setting_ApplicationName_not_supported); }
    }

    public ActiveDirectoryConnectionProtection CurrentConnectionProtection {
      get {
        if (!initialized) throw new InvalidOperationException(ADMembershipSR.ADMembership_Provider_not_initialized);
        // connectionProtection="None" is a plain simple bind. "Secure" is negotiated by binding to the server (SSL first,
        // then signing and sealing), which needs System.DirectoryServices.
        if (string.Equals(connectionProtection, "None", StringComparison.Ordinal)) return ActiveDirectoryConnectionProtection.None;
        throw ADMembershipSR.NotSupported();
      }
    }

    // AD membership provider does not support password retrieval (regardless of the settings). As a result the provider
    // operates as if the password was effectively hashed.
    public override MembershipPasswordFormat PasswordFormat => MembershipPasswordFormat.Hashed;

    public override bool EnablePasswordRetrieval {
      get { CheckInitialized(); return enablePasswordRetrieval; }
    }

    public override bool EnablePasswordReset {
      get { CheckInitialized(); return enablePasswordReset; }
    }

    public bool EnableSearchMethods {
      get { CheckInitialized(); return enableSearchMethods; }
    }

    public override bool RequiresQuestionAndAnswer {
      get { CheckInitialized(); return requiresQuestionAndAnswer; }
    }

    public override bool RequiresUniqueEmail {
      get { CheckInitialized(); return requiresUniqueEmail; }
    }

    public override int MaxInvalidPasswordAttempts {
      get { CheckInitialized(); return maxInvalidPasswordAttempts; }
    }

    public override int PasswordAttemptWindow {
      get { CheckInitialized(); return passwordAttemptWindow; }
    }

    public int PasswordAnswerAttemptLockoutDuration {
      get { CheckInitialized(); return passwordAnswerAttemptLockoutDuration; }
    }

    public override int MinRequiredPasswordLength {
      get { CheckInitialized(); return minRequiredPasswordLength; }
    }

    public override int MinRequiredNonAlphanumericCharacters {
      get { CheckInitialized(); return minRequiredNonalphanumericCharacters; }
    }

    public override string PasswordStrengthRegularExpression {
      get { CheckInitialized(); return passwordStrengthRegularExpression; }
    }

    private void CheckInitialized() {
      if (!initialized) throw new InvalidOperationException(ADMembershipSR.ADMembership_Provider_not_initialized);
    }

    public override void Initialize(string name, NameValueCollection config) {
      // 4.8 checked AspNetHostingPermission (Low) here; there is no CAS on .NET 10.
      if (initialized) return;

      if (config == null) throw new ArgumentNullException("config");

      if (string.IsNullOrEmpty(name)) name = "AspNetActiveDirectoryMembershipProvider";

      if (string.IsNullOrEmpty(config["description"])) {
        config.Remove("description");
        config.Add("description", ADMembershipSR.ADMembership_Description);
      }

      base.Initialize(name, config);

      appName = config["applicationName"];
      if (string.IsNullOrEmpty(appName)) appName = SecUtility.GetDefaultAppName();
      if (appName.Length > 256) throw new ProviderException(MembershipSR.Provider_application_name_too_long);

      string temp = config["connectionStringName"];
      if (string.IsNullOrEmpty(temp)) throw new ProviderException(MembershipSR.Connection_name_not_specified);

      adConnectionString = GetConnectionString(temp);
      if (string.IsNullOrEmpty(adConnectionString))
        throw new ProviderException(MembershipSR.Format(MembershipSR.Connection_string_not_found, temp));

      // Get the provider specific configuration settings

      // connectionProtection
      string connProtection = config["connectionProtection"];
      if (connProtection == null)
        connProtection = "Secure";
      else {
        if ((string.Compare(connProtection, "Secure", StringComparison.Ordinal) != 0) &&
            (string.Compare(connProtection, "None", StringComparison.Ordinal) != 0))
          throw new ProviderException(MembershipSR.Format(ADMembershipSR.ADMembership_InvalidConnectionProtection, connProtection));
      }

      // credentials: username and password if specified must not be empty, moreover if one is specified the other must
      // be specified as well
      string username = config["connectionUsername"];
      if (username != null && username.Length == 0)
        throw new ProviderException(ADMembershipSR.ADMembership_Connection_username_must_not_be_empty);

      string password = config["connectionPassword"];
      if (password != null && password.Length == 0)
        throw new ProviderException(ADMembershipSR.ADMembership_Connection_password_must_not_be_empty);

      if ((username != null && password == null) || (password != null && username == null))
        throw new ProviderException(ADMembershipSR.ADMembership_Username_and_password_reqd);

      // 4.8 built a NetworkCredential here for the directory connection; the credentials are not kept.
      bool isDefaultCredential = username == null;

      clientSearchTimeout = SecUtility.GetIntValue(config, "clientSearchTimeout", -1, false, 0);
      serverSearchTimeout = SecUtility.GetIntValue(config, "serverSearchTimeout", -1, false, 0);
      timeoutUnit = GetTimeoutUnit(config, "timeoutUnit", TimeUnit.Minutes);
      passwordStrengthRegexTimeout = SecUtility.GetNullableIntValue(config, "passwordStrengthRegexTimeout");

      enableSearchMethods = SecUtility.GetBooleanValue(config, "enableSearchMethods", false);
      requiresUniqueEmail = SecUtility.GetBooleanValue(config, "requiresUniqueEmail", false);
      enablePasswordReset = SecUtility.GetBooleanValue(config, "enablePasswordReset", false);
      requiresQuestionAndAnswer = SecUtility.GetBooleanValue(config, "requiresQuestionAndAnswer", false);
      minRequiredPasswordLength = SecUtility.GetIntValue(config, "minRequiredPasswordLength", 7, false, 128);
      minRequiredNonalphanumericCharacters = SecUtility.GetIntValue(config, "minRequiredNonalphanumericCharacters", 1, true, 128);

      passwordStrengthRegularExpression = config["passwordStrengthRegularExpression"];
      if (passwordStrengthRegularExpression != null) {
        passwordStrengthRegularExpression = passwordStrengthRegularExpression.Trim();
        if (passwordStrengthRegularExpression.Length != 0) {
          try {
            Regex regex = new Regex(passwordStrengthRegularExpression);
          }
          catch (ArgumentException e) {
            throw new ProviderException(e.Message, e);
          }
        }
      }
      else {
        passwordStrengthRegularExpression = string.Empty;
      }
      if (minRequiredNonalphanumericCharacters > minRequiredPasswordLength)
        throw new HttpException(MembershipSR.MinRequiredNonalphanumericCharacters_can_not_be_more_than_MinRequiredPasswordLength);

      // 4.8 created DirectoryInformation here (under the application's impersonation context). Its checks that need only the
      // connection string are kept; everything that binds to the server is dropped (see the file header).
      ParseADsPath(adConnectionString);
      connectionProtection = connProtection;
      if (string.Compare(connProtection, "None", StringComparison.Ordinal) == 0) {
        // a simple bind with default credentials becomes anonymous, so 4.8 refused it
        if (isDefaultCredential) throw new NotSupportedException(ADMembershipSR.ADMembership_Default_Creds_not_supported);
      }

      // initialize the in use attributes list (4.8 added useraccountcontrol for AD and msds-useraccountdisabled for ADAM;
      // the directory type is not known here, so both are in use)
      attributesInUse.Add("objectclass", null);
      attributesInUse.Add("objectsid", null);
      attributesInUse.Add("comment", null);
      attributesInUse.Add("whencreated", null);
      attributesInUse.Add("pwdlastset", null);
      attributesInUse.Add("msds-user-account-control-computed", null);
      attributesInUse.Add("lockouttime", null);
      attributesInUse.Add("useraccountcontrol", null);
      attributesInUse.Add("msds-useraccountdisabled", null);

      // get the username/email schema mappings (4.8 also lowered the maximum lengths to the schema's rangeUpper)
      string attrMapping = GetAttributeMapping(config, "attributeMapUsername");
      if (attrMapping != null) attributeMapUsername = attrMapping;
      attributesInUse.Add(attributeMapUsername, null);
      if (string.Equals(attributeMapUsername, "sAMAccountName", StringComparison.OrdinalIgnoreCase)) {
        usernameIsSAMAccountName = true;
        usernameIsUPN = false;
      }

      attrMapping = GetAttributeMapping(config, "attributeMapEmail");
      if (attrMapping != null) attributeMapEmail = attrMapping;
      attributesInUse.Add(attributeMapEmail, null);

      // enablePasswordReset and requiresQuestionAndAnswer should match
      if (enablePasswordReset) {
        // AD membership provider does not support password reset without question and answer
        if (!requiresQuestionAndAnswer)
          throw new ProviderException(ADMembershipSR.ADMembership_PasswordReset_without_question_not_supported);

        // Other password reset related attributes
        maxInvalidPasswordAttempts = SecUtility.GetIntValue(config, "maxInvalidPasswordAttempts", 5, false, 0);
        passwordAttemptWindow = SecUtility.GetIntValue(config, "passwordAttemptWindow", 10, false, 0);
        passwordAnswerAttemptLockoutDuration = SecUtility.GetIntValue(config, "passwordAnswerAttemptLockoutDuration", 30, false, 0);

        // some more schema mappings that must be specified for Password Reset
        attributeMapFailedPasswordAnswerCount = GetAttributeMapping(config, "attributeMapFailedPasswordAnswerCount");
        if (attributeMapFailedPasswordAnswerCount != null) attributesInUse.Add(attributeMapFailedPasswordAnswerCount, null);

        attributeMapFailedPasswordAnswerTime = GetAttributeMapping(config, "attributeMapFailedPasswordAnswerTime");
        if (attributeMapFailedPasswordAnswerTime != null) attributesInUse.Add(attributeMapFailedPasswordAnswerTime, null);

        attributeMapFailedPasswordAnswerLockoutTime = GetAttributeMapping(config, "attributeMapFailedPasswordAnswerLockoutTime");
        if (attributeMapFailedPasswordAnswerLockoutTime != null) attributesInUse.Add(attributeMapFailedPasswordAnswerLockoutTime, null);

        if (attributeMapFailedPasswordAnswerCount == null || attributeMapFailedPasswordAnswerTime == null ||
            attributeMapFailedPasswordAnswerLockoutTime == null)
          throw new ProviderException(ADMembershipSR.ADMembership_BadPasswordAnswerMappings_not_specified);
      }

      // Password Q&A mappings
      attributeMapPasswordQuestion = GetAttributeMapping(config, "attributeMapPasswordQuestion");
      if (attributeMapPasswordQuestion != null) attributesInUse.Add(attributeMapPasswordQuestion, null);

      attributeMapPasswordAnswer = GetAttributeMapping(config, "attributeMapPasswordAnswer");
      if (attributeMapPasswordAnswer != null) attributesInUse.Add(attributeMapPasswordAnswer, null);

      if (requiresQuestionAndAnswer) {
        // We also need to check that the password question and answer attributes are mapped
        if (attributeMapPasswordQuestion == null || attributeMapPasswordAnswer == null)
          throw new ProviderException(ADMembershipSR.ADMembership_PasswordQuestionAnswerMapping_not_specified);
      }

      // 4.8 chose the LDAP auth type for validation here, selected a single server when password reset is enabled, looked
      // up the domain and forest names and opened the LDAP connection used by ValidateUser: all need the directory.

      temp = config["passwordCompatMode"];
      if (!string.IsNullOrEmpty(temp))
        _LegacyPasswordCompatibilityMode = (MembershipPasswordCompatibilityMode)Enum.Parse(typeof(MembershipPasswordCompatibilityMode), temp);

      config.Remove("name");
      config.Remove("applicationName");
      config.Remove("connectionStringName");
      config.Remove("requiresUniqueEmail");
      config.Remove("enablePasswordReset");
      config.Remove("requiresQuestionAndAnswer");
      config.Remove("attributeMapPasswordQuestion");
      config.Remove("attributeMapPasswordAnswer");
      config.Remove("attributeMapUsername");
      config.Remove("attributeMapEmail");
      config.Remove("connectionProtection");
      config.Remove("connectionUsername");
      config.Remove("connectionPassword");
      config.Remove("clientSearchTimeout");
      config.Remove("serverSearchTimeout");
      config.Remove("timeoutUnit");
      config.Remove("enableSearchMethods");
      config.Remove("maxInvalidPasswordAttempts");
      config.Remove("passwordAttemptWindow");
      config.Remove("passwordAnswerAttemptLockoutDuration");
      config.Remove("attributeMapFailedPasswordAnswerCount");
      config.Remove("attributeMapFailedPasswordAnswerTime");
      config.Remove("attributeMapFailedPasswordAnswerLockoutTime");
      config.Remove("minRequiredPasswordLength");
      config.Remove("minRequiredNonalphanumericCharacters");
      config.Remove("passwordStrengthRegularExpression");
      config.Remove("passwordCompatMode");
      config.Remove("passwordStrengthRegexTimeout");

      if (config.Count > 0) {
        string attribUnrecognized = config.GetKey(0);
        if (!string.IsNullOrEmpty(attribUnrecognized))
          throw new ProviderException(MembershipSR.Format(MembershipSR.Provider_unrecognized_attribute, attribUnrecognized));
      }

      initialized = true;
    }

    public override MembershipUser CreateUser(string username, string password, string email, string passwordQuestion, string passwordAnswer,
                                              bool isApproved, object providerUserKey, out MembershipCreateStatus status) {
      status = (MembershipCreateStatus)0;
      CheckInitialized();

      if (providerUserKey != null)
        throw new NotSupportedException(ADMembershipSR.ADMembership_Setting_UserId_not_supported);
      if ((passwordQuestion != null) && (attributeMapPasswordQuestion == null))
        throw new NotSupportedException(ADMembershipSR.ADMembership_PasswordQ_not_supported);
      if ((passwordAnswer != null) && (attributeMapPasswordAnswer == null))
        throw new NotSupportedException(ADMembershipSR.ADMembership_PasswordA_not_supported);

      if (!SecUtility.ValidateParameter(ref username, true, true, true, maxUsernameLengthForCreation)) {
        status = MembershipCreateStatus.InvalidUserName;
        return null;
      }
      // if username is mapped to UPN, it should not contain '\'
      if (usernameIsUPN && (username.IndexOf('\\') != -1)) {
        status = MembershipCreateStatus.InvalidUserName;
        return null;
      }
      if (!ValidatePassword(password, maxPasswordLength)) {
        status = MembershipCreateStatus.InvalidPassword;
        return null;
      }
      if (!SecUtility.ValidateParameter(ref email, RequiresUniqueEmail, true, false, maxEmailLength)) {
        status = MembershipCreateStatus.InvalidEmail;
        return null;
      }
      if (!SecUtility.ValidateParameter(ref passwordQuestion, RequiresQuestionAndAnswer, true, false, maxPasswordQuestionLength)) {
        status = MembershipCreateStatus.InvalidQuestion;
        return null;
      }
      if (!SecUtility.ValidateParameter(ref passwordAnswer, RequiresQuestionAndAnswer, true, false, maxPasswordAnswerLength)) {
        status = MembershipCreateStatus.InvalidAnswer;
        return null;
      }
      // 4.8 went on to check the password strength, the container and the uniqueness of the name and e-mail in the
      // directory, then created the user object: all directory work.
      throw ADMembershipSR.NotSupported();
    }

    public override bool ChangePasswordQuestionAndAnswer(string username, string password, string newPasswordQuestion, string newPasswordAnswer) {
      CheckInitialized();
      // if there are no mappings for password question and answer, we should throw a NotSupportedException
      if ((newPasswordQuestion != null) && (attributeMapPasswordQuestion == null))
        throw new NotSupportedException(ADMembershipSR.ADMembership_PasswordQ_not_supported);
      if ((newPasswordAnswer != null) && (attributeMapPasswordAnswer == null))
        throw new NotSupportedException(ADMembershipSR.ADMembership_PasswordA_not_supported);
      CheckUserName(ref username, maxUsernameLength, "username");
      CheckPassword(password, maxPasswordLength, "password");
      SecUtility.CheckParameter(ref newPasswordQuestion, RequiresQuestionAndAnswer, true, false, maxPasswordQuestionLength, "newPasswordQuestion");
      CheckPasswordAnswer(ref newPasswordAnswer, RequiresQuestionAndAnswer, maxPasswordAnswerLength, "newPasswordAnswer");
      throw ADMembershipSR.NotSupported();
    }

    // ADMembership Provider does not support password retrieval
    public override string GetPassword(string username, string passwordAnswer) {
      throw new NotSupportedException(ADMembershipSR.ADMembership_PasswordRetrieval_not_supported_AD);
    }

    public override bool ChangePassword(string username, string oldPassword, string newPassword) {
      CheckInitialized();
      CheckUserName(ref username, maxUsernameLength, "username");
      CheckPassword(oldPassword, maxPasswordLength, "oldPassword");
      CheckPassword(newPassword, maxPasswordLength, "newPassword");
      throw ADMembershipSR.NotSupported();
    }

    public override string ResetPassword(string username, string passwordAnswer) {
      CheckInitialized();
      if (!EnablePasswordReset) throw new NotSupportedException(ADMembershipSR.Not_configured_to_support_password_resets);
      CheckUserName(ref username, maxUsernameLength, "username");
      CheckPasswordAnswer(ref passwordAnswer, RequiresQuestionAndAnswer, maxPasswordAnswerLength, "passwordAnswer");
      throw ADMembershipSR.NotSupported();
    }

    public override bool UnlockUser(string username) {
      CheckInitialized();
      CheckUserName(ref username, maxUsernameLength, "username");
      throw ADMembershipSR.NotSupported();
    }

    public override void UpdateUser(MembershipUser user) {
      bool emailModified = true;
      bool commentModified = true;

      CheckInitialized();
      if (user == null) throw new ArgumentNullException("user");

      if (user is ActiveDirectoryMembershipUser adUser) {
        // check which fields have really been modified
        emailModified = adUser.emailModified;
        commentModified = adUser.commentModified;
      }

      string temp = user.UserName;
      CheckUserName(ref temp, maxUsernameLength, "UserName");

      string email = user.Email;
      if (emailModified)
        SecUtility.CheckParameter(ref email, RequiresUniqueEmail, RequiresUniqueEmail, false, maxEmailLength, "Email");

      if (commentModified && user.Comment != null) {
        if (user.Comment.Length == 0)
          throw new ArgumentException(MembershipSR.Format(MembershipSR.Parameter_can_not_be_empty, "Comment"), "Comment");
        if (maxCommentLength > 0 && user.Comment.Length > maxCommentLength)
          throw new ArgumentException(MembershipSR.Format(MembershipSR.Parameter_too_long, "Comment", maxCommentLength.ToString(CultureInfo.InvariantCulture)), "Comment");
      }
      throw ADMembershipSR.NotSupported();
    }

    // 4.8 also raised the membership audit web events and perf counters around the directory bind; nothing is validated here.
    public override bool ValidateUser(string username, string password) {
      CheckInitialized();
      if (!SecUtility.ValidateParameter(ref username, true, true, true, maxUsernameLength)) return false;
      // if username is mapped to UPN, it should not contain '\'
      if (usernameIsUPN && (username.IndexOf('\\') != -1)) return false;
      if (!ValidatePassword(password, maxPasswordLength)) return false;
      throw ADMembershipSR.NotSupported();
    }

    public override MembershipUser GetUser(object providerUserKey, bool userIsOnline) {
      CheckInitialized();
      if (providerUserKey == null) throw new ArgumentNullException("providerUserKey");
      if (!(providerUserKey is SecurityIdentifier))
        throw new ArgumentException(ADMembershipSR.ADMembership_InvalidProviderUserKey, "providerUserKey");
      throw ADMembershipSR.NotSupported();
    }

    public override MembershipUser GetUser(string username, bool userIsOnline) {
      CheckInitialized();
      CheckUserName(ref username, maxUsernameLength, "username");
      throw ADMembershipSR.NotSupported();
    }

    public override string GetUserNameByEmail(string email) {
      CheckInitialized();
      SecUtility.CheckParameter(ref email, false, true, false, maxEmailLength, "email");
      throw ADMembershipSR.NotSupported();
    }

    public override bool DeleteUser(string username, bool deleteAllRelatedData) {
      CheckInitialized();
      CheckUserName(ref username, maxUsernameLength, "username");
      throw ADMembershipSR.NotSupported();
    }

    public virtual string GeneratePassword() {
      return Membership.GeneratePassword(
        MinRequiredPasswordLength < PASSWORD_SIZE ? PASSWORD_SIZE : MinRequiredPasswordLength,
        MinRequiredNonAlphanumericCharacters);
    }

    public override MembershipUserCollection GetAllUsers(int pageIndex, int pageSize, out int totalRecords) {
      return FindUsersByName("*", pageIndex, pageSize, out totalRecords);
    }

    // ADMembershipProvider does not support the notion of online users
    public override int GetNumberOfUsersOnline() {
      throw new NotSupportedException(ADMembershipSR.ADMembership_OnlineUsers_not_supported);
    }

    public override MembershipUserCollection FindUsersByName(string usernameToMatch, int pageIndex, int pageSize, out int totalRecords) {
      CheckInitialized();
      if (!EnableSearchMethods) throw new NotSupportedException(ADMembershipSR.ADMembership_Provider_SearchMethods_not_supported);
      SecUtility.CheckParameter(ref usernameToMatch, true, true, true, maxUsernameLength, "usernameToMatch");
      CheckPaging(pageIndex, pageSize);
      throw ADMembershipSR.NotSupported();
    }

    public override MembershipUserCollection FindUsersByEmail(string emailToMatch, int pageIndex, int pageSize, out int totalRecords) {
      CheckInitialized();
      if (!EnableSearchMethods) throw new NotSupportedException(ADMembershipSR.ADMembership_Provider_SearchMethods_not_supported);
      SecUtility.CheckParameter(ref emailToMatch, false, true, false, maxEmailLength, "emailToMatch");
      CheckPaging(pageIndex, pageSize);
      throw ADMembershipSR.NotSupported();
    }

    private static void CheckPaging(int pageIndex, int pageSize) {
      if (pageIndex < 0) throw new ArgumentException(MembershipSR.PageIndex_bad, "pageIndex");
      if (pageSize < 1) throw new ArgumentException(MembershipSR.PageSize_bad, "pageSize");
      long upperBound = (long)pageIndex * pageSize + pageSize - 1;
      if (upperBound > int.MaxValue) throw new ArgumentException(ADMembershipSR.PageIndex_PageSize_bad, "pageIndex and pageSize");
    }

    private void CheckUserName(ref string username, int maxSize, string paramName) {
      SecUtility.CheckParameter(ref username, true, true, true, maxSize, paramName);
      // if username is mapped to UPN, it should not contain '\'
      if (usernameIsUPN && (username.IndexOf('\\') != -1))
        throw new ArgumentException(ADMembershipSR.ADMembership_UPN_contains_backslash, paramName);
    }

    private static void CheckPasswordAnswer(ref string passwordAnswer, bool checkForNull, int maxSize, string paramName) {
      if (passwordAnswer == null) {
        if (checkForNull) throw new ArgumentNullException(paramName);
        return;
      }
      passwordAnswer = passwordAnswer.Trim();
      if (passwordAnswer.Length < 1)
        throw new ArgumentException(MembershipSR.Format(MembershipSR.Parameter_can_not_be_empty, paramName), paramName);
      if (maxSize > 0 && passwordAnswer.Length > maxSize)
        throw new ArgumentException(MembershipSR.Format(ADMembershipSR.ADMembership_Parameter_too_long, paramName), paramName);
    }

    private static bool ValidatePassword(string password, int maxSize) {
      if (password == null) return false;
      if (password.Trim().Length < 1) return false;
      if (maxSize > 0 && password.Length > maxSize) return false;
      return true;
    }

    private static void CheckPassword(string password, int maxSize, string paramName) {
      if (password == null) throw new ArgumentNullException(paramName);
      if (password.Trim().Length < 1)
        throw new ArgumentException(MembershipSR.Format(MembershipSR.Parameter_can_not_be_empty, paramName), paramName);
      if (maxSize > 0 && password.Length > maxSize)
        throw new ArgumentException(MembershipSR.Format(MembershipSR.Parameter_too_long, paramName, maxSize.ToString(CultureInfo.InvariantCulture)), paramName);
    }

    // 4.8 read <connectionStrings> of the application (RuntimeConfig.GetAppConfig()).
    private static string GetConnectionString(string connectionStringName) {
      if (string.IsNullOrEmpty(connectionStringName)) return null;
      ConnectionStringSettings connObj = WebConfigurationManager.ConnectionStrings[connectionStringName];
      // No connection string by the specified name
      if (connObj == null) throw new ProviderException(MembershipSR.Format(MembershipSR.Connection_string_not_found, connectionStringName));
      return connObj.ConnectionString;
    }

    // SecUtility.GetTimeoutUnit: an unparsable value silently means the default.
    private static TimeUnit GetTimeoutUnit(NameValueCollection config, string valueName, TimeUnit defaultValue) {
      string sValue = config[valueName];
      if (sValue == null || !Enum.TryParse(sValue, out TimeUnit unit)) return defaultValue;
      return unit;
    }

    private string GetAttributeMapping(NameValueCollection config, string valueName) {
      string sValue = config[valueName];
      if (sValue == null) return null;
      sValue = sValue.Trim();
      if (sValue.Length == 0)
        throw new ProviderException(MembershipSR.Format(ADMembershipSR.ADMembership_Schema_mappings_must_not_be_empty, valueName));
      return GetValidatedSchemaMapping(valueName, sValue);
    }

    private string GetValidatedSchemaMapping(string valueName, string attributeName) {
      if (string.Compare(valueName, "attributeMapUsername", StringComparison.Ordinal) == 0) {
        // username can only be mapped to "sAMAccountName", "userPrincipalName" (4.8 allowed only "userPrincipalName" when
        // the directory turned out to be ADAM; the directory type is not known here)
        if ((!string.Equals(attributeName, "sAMAccountName", StringComparison.OrdinalIgnoreCase))
            && (!string.Equals(attributeName, "userPrincipalName", StringComparison.OrdinalIgnoreCase)))
          throw new ProviderException(ADMembershipSR.ADMembership_Username_mapping_invalid);
      }
      else {
        // ensure that we are not already using this attribute
        if (attributesInUse.Contains(attributeName))
          throw new ProviderException(MembershipSR.Format(ADMembershipSR.ADMembership_mapping_not_unique, valueName, attributeName));
        // 4.8 then checked in the schema that the attribute exists on the user class, has the expected syntax and is
        // single valued: dropped (needs the directory).
      }
      return attributeName;
    }

    // The part of 4.8's DirectoryInformation constructor that reads the connection string: it must be an LDAP ADsPath that
    // names a server (4.8 parsed it with the ADSI Pathname COM object; this is a plain parse of LDAP://server[:port][/DN]).
    private void ParseADsPath(string adspath) {
      // Provider must be LDAP
      if (!adspath.StartsWith("LDAP", StringComparison.Ordinal))
        throw new ProviderException(ADMembershipSR.ADMembership_OnlyLdap_supported);
      if (!adspath.StartsWith("LDAP://", StringComparison.Ordinal)) {
        // "LDAP:" alone names no server
        if (adspath == "LDAP:") throw new ProviderException(ADMembershipSR.ADMembership_ServerlessADsPath_not_supported);
        throw new ProviderException(ADMembershipSR.ADMembership_invalid_path);
      }
      string rest = adspath.Substring("LDAP://".Length);
      int slash = rest.IndexOf('/');
      string server = slash < 0 ? rest : rest.Substring(0, slash);
      // LDAP://DC=contoso,DC=com is a serverless path: its first component is a distinguished name
      if (server.Length == 0 || server.IndexOf('=') >= 0)
        throw new ProviderException(ADMembershipSR.ADMembership_ServerlessADsPath_not_supported);
      containerDN = slash < 0 ? null : rest.Substring(slash + 1);
      serverName = server;
      // Parse out the port number if specified
      int index = serverName.IndexOf(':');
      if (index != -1) {
        string tempStr = serverName;
        serverName = tempStr.Substring(0, index);
        port = int.Parse(tempStr.Substring(index + 1), NumberFormatInfo.InvariantInfo);
        portSpecified = true;
      }
    }
  }

  [Serializable]
  public class ActiveDirectoryMembershipUser : MembershipUser {
    internal bool emailModified = true;
    internal bool commentModified = true;
    internal bool isApprovedModified = true;

    // private variables needed for the providerUserKey (We need to store the provider user key here rather than the base
    // class to be able to do custom serialization)
    private byte[] sidBinaryForm = null;
    [NonSerialized]
    private SecurityIdentifier sid = null;

    public override DateTime LastLoginDate {
      get { throw new NotSupportedException(MembershipSR.Format(ADMembershipSR.ADMembership_UserProperty_not_supported, "LastLoginDate")); }
      set { throw new NotSupportedException(MembershipSR.Format(ADMembershipSR.ADMembership_UserProperty_not_supported, "LastLoginDate")); }
    }

    public override DateTime LastActivityDate {
      get { throw new NotSupportedException(MembershipSR.Format(ADMembershipSR.ADMembership_UserProperty_not_supported, "LastActivityDate")); }
      set { throw new NotSupportedException(MembershipSR.Format(ADMembershipSR.ADMembership_UserProperty_not_supported, "LastActivityDate")); }
    }

    public override string Email {
      get { return base.Email; }
      set {
        base.Email = value;
        emailModified = true;
      }
    }

    public override string Comment {
      get { return base.Comment; }
      set {
        base.Comment = value;
        commentModified = true;
      }
    }

    public override bool IsApproved {
      get { return base.IsApproved; }
      set {
        base.IsApproved = value;
        isApprovedModified = true;
      }
    }

    public override object ProviderUserKey {
      get {
        if (sid is null && sidBinaryForm != null)
          sid = new SecurityIdentifier(sidBinaryForm, 0);
        return sid;
      }
    }

    public ActiveDirectoryMembershipUser(string providerName, string name, object providerUserKey, string email, string passwordQuestion,
                                         string comment, bool isApproved, bool isLockedOut, DateTime creationDate, DateTime lastLoginDate,
                                         DateTime lastActivityDate, DateTime lastPasswordChangedDate, DateTime lastLockoutDate)
      : base(providerName, name, null, email, passwordQuestion, comment, isApproved, isLockedOut, creationDate, lastLoginDate,
             lastActivityDate, lastPasswordChangedDate, lastLockoutDate) {
      if ((providerUserKey != null) && !(providerUserKey is SecurityIdentifier))
        throw new ArgumentException(ADMembershipSR.ADMembership_InvalidProviderUserKey, "providerUserKey");

      sid = (SecurityIdentifier)providerUserKey;
      // (pattern tests: SecurityIdentifier's == and != operators throw PlatformNotSupportedException off Windows)
      if (sid is not null) {
        // store the sid in binary form for serialization
        sidBinaryForm = new byte[sid.BinaryLength];
        sid.GetBinaryForm(sidBinaryForm, 0);
      }
    }

    internal ActiveDirectoryMembershipUser(string providerName, string name, byte[] sidBinaryForm, object providerUserKey, string email,
                                           string passwordQuestion, string comment, bool isApproved, bool isLockedOut, DateTime creationDate,
                                           DateTime lastLoginDate, DateTime lastActivityDate, DateTime lastPasswordChangedDate,
                                           DateTime lastLockoutDate, bool valuesAreUpdated)
      : base(providerName, name, null, email, passwordQuestion, comment, isApproved, isLockedOut, creationDate, lastLoginDate,
             lastActivityDate, lastPasswordChangedDate, lastLockoutDate) {
      if (valuesAreUpdated) {
        emailModified = false;
        commentModified = false;
        isApprovedModified = false;
      }
      System.Diagnostics.Debug.Assert(sidBinaryForm != null);
      this.sidBinaryForm = sidBinaryForm;
      System.Diagnostics.Debug.Assert((providerUserKey != null) && (providerUserKey is SecurityIdentifier));
      sid = (SecurityIdentifier)providerUserKey;
    }

    protected ActiveDirectoryMembershipUser() { } // Default CTor: Callable by derived class only.
  }

  // Messages from the .NET Framework System.Web resources used by the Active Directory membership classes.
  internal static class ADMembershipSR {
    internal const string Platform_not_supported =
      "The Active Directory membership provider needs System.DirectoryServices to talk to the directory, which is not available on .NET 10 here. " +
      "Its configuration is read and validated, but operations that query or change the directory are not supported. " +
      "Use another membership provider, or ASP.NET Core Identity / Windows (Negotiate) authentication.";
    internal static PlatformNotSupportedException NotSupported() => new PlatformNotSupportedException(Platform_not_supported);

    internal const string ADMembership_Description = "Active Directory membership provider.";
    internal const string ADMembership_InvalidConnectionProtection = "The specified connection protection type, '{0}', is invalid.";
    internal const string ADMembership_Connection_username_must_not_be_empty = "Connection-username must not be empty.";
    internal const string ADMembership_Connection_password_must_not_be_empty = "Connection-password must not be empty.";
    internal const string ADMembership_Schema_mappings_must_not_be_empty = "Schema mapping for property '{0}' must not be empty.";
    internal const string ADMembership_Username_and_password_reqd = "If either of the properties connection-username or connection-password is specified, the other must also be specified.";
    internal const string ADMembership_PasswordReset_without_question_not_supported = "The Active Directory membership provider does not support password reset without password question and answer.";
    internal const string ADMembership_PasswordQuestionAnswerMapping_not_specified = "Attribute schema mappings for password-question and password-answer must be specified to enable password question and answer functionality.";
    internal const string ADMembership_Provider_not_initialized = "The Active Directory Membership Provider has not been initialized.";
    internal const string ADMembership_PasswordQ_not_supported = "Schema mapping for password question has not been specified.";
    internal const string ADMembership_PasswordA_not_supported = "Schema mapping for password answer has not been specified.";
    internal const string ADMembership_PasswordRetrieval_not_supported_AD = "The Active Directory membership provider does not support password retrieval.";
    internal const string ADMembership_Username_mapping_invalid = "The property 'attributeMapUsername' must be mapped to 'sAMAccountName' or 'userPrincipalName'.";
    internal const string ADMembership_OnlyLdap_supported = "Only LDAP connection strings are supported against Active Directory and ADAM.";
    internal const string ADMembership_ServerlessADsPath_not_supported = "Serverless LDAP connection strings are not supported by the Active Directory membership provider.";
    internal const string ADMembership_OnlineUsers_not_supported = "This Active Directory membership provider does not support the notion of online users.";
    internal const string ADMembership_UserProperty_not_supported = "The property '{0}' is not supported by the Active Directory membership provider.";
    internal const string ADMembership_Provider_SearchMethods_not_supported = "The Active Directory membership provider has not been configured to support search methods.";
    internal const string ADMembership_Setting_UserId_not_supported = "The Active Directory membership provider does not support setting of the providerUserKey attribute.";
    internal const string ADMembership_Default_Creds_not_supported = "Default credentials are not supported when the connection protection is set to None.";
    internal const string ADMembership_BadPasswordAnswerMappings_not_specified = "Attribute schema mappings for bad password answer tracking must be specified to enable password reset functionality.";
    internal const string ADMembership_mapping_not_unique = "Property '{0}' cannot be mapped to schema attribute '{1}' as the attribute is already in use.";
    internal const string ADMembership_InvalidProviderUserKey = "The provider user key supplied is invalid. It must be of type System.Security.Principal.SecurityIdentifier.";
    internal const string ADMembership_invalid_path = "The specified connection string does not represent a valid LDAP adspath.";
    internal const string ADMembership_Setting_ApplicationName_not_supported = "The Active Directory membership provider does not support setting of the ApplicationName property.";
    internal const string ADMembership_UPN_contains_backslash = "Usernames must not contain '\\' when mapped to 'userPrincipalName'.";
    internal const string Not_configured_to_support_password_resets = "This provider is not configured to allow password resets. To enable password reset, set enablePasswordReset to \"true\" in the configuration file.";
    internal const string ADMembership_Parameter_too_long = "The parameter '{0}' is too long.";
    internal const string PageIndex_PageSize_bad = "The combination of pageIndex and pageSize cannot exceed the maximum value of System.Int32.";
  }
}

namespace System.Web.Util {
  // 4.8's System.Web.Util.TimeUnit (Util/DateTimeUtil.cs).
  internal enum TimeUnit {
    Unknown = 0,
    Days,
    Hours,
    Minutes,
    Seconds,
    Milliseconds
  }
}
