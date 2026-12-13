// 4.8's Membership (static facade over the configured MembershipProvider), ported from reference source. Providers come from
// <system.web><membership> (MembershipSection.GetAppSection), with 4.8's root web.config defaults underneath. The hosting
// permission checks, the PreStartInit-stage gate, perf counters and the event-log warning for Clear/Encrypted formats are left out.
#nullable disable
using System.Collections;
using System.Configuration;
using System.Configuration.Provider;
using System.Globalization;
using System.Security.Principal;
using System.Threading;
using System.Web.Configuration;
using System.Web.Hosting;
using System.Web.Util;

namespace System.Web.Security {
  public static class Membership {
    public static bool EnablePasswordRetrieval { get { Initialize(); return Provider.EnablePasswordRetrieval; } }
    public static bool EnablePasswordReset { get { Initialize(); return Provider.EnablePasswordReset; } }
    public static bool RequiresQuestionAndAnswer { get { Initialize(); return Provider.RequiresQuestionAndAnswer; } }
    public static int UserIsOnlineTimeWindow { get { Initialize(); return s_UserIsOnlineTimeWindow; } }
    public static MembershipProviderCollection Providers { get { Initialize(); return s_Providers; } }

    public static MembershipProvider Provider {
      get {
        Initialize();
        if (s_Provider == null) throw new InvalidOperationException(MembershipSR.Def_membership_provider_not_found);
        return s_Provider;
      }
    }

    public static string HashAlgorithmType { get { Initialize(); return s_HashAlgorithmType; } }
    internal static bool IsHashAlgorithmFromMembershipConfig { get { Initialize(); return s_HashAlgorithmFromConfig; } }

    public static int MaxInvalidPasswordAttempts { get { Initialize(); return Provider.MaxInvalidPasswordAttempts; } }
    public static int PasswordAttemptWindow { get { Initialize(); return Provider.PasswordAttemptWindow; } }
    public static int MinRequiredPasswordLength { get { Initialize(); return Provider.MinRequiredPasswordLength; } }
    public static int MinRequiredNonAlphanumericCharacters { get { Initialize(); return Provider.MinRequiredNonAlphanumericCharacters; } }
    public static string PasswordStrengthRegularExpression { get { Initialize(); return Provider.PasswordStrengthRegularExpression; } }

    public static string ApplicationName {
      get => Provider.ApplicationName;
      set => Provider.ApplicationName = value;
    }

    public static MembershipUser CreateUser(string username, string password) => CreateUser(username, password, null);

    public static MembershipUser CreateUser(string username, string password, string email) {
      MembershipUser u = CreateUser(username, password, email, null, null, true, out MembershipCreateStatus status);
      if (u == null) throw new MembershipCreateUserException(status);
      return u;
    }

    public static MembershipUser CreateUser(string username, string password, string email, string passwordQuestion, string passwordAnswer, bool isApproved, out MembershipCreateStatus status)
      => CreateUser(username, password, email, passwordQuestion, passwordAnswer, isApproved, null, out status);

    public static MembershipUser CreateUser(string username, string password, string email, string passwordQuestion, string passwordAnswer,
                                            bool isApproved, object providerUserKey, out MembershipCreateStatus status) {
      if (!SecUtility.ValidateParameter(ref username, true, true, true, 0)) { status = MembershipCreateStatus.InvalidUserName; return null; }
      if (!SecUtility.ValidatePasswordParameter(ref password, 0)) { status = MembershipCreateStatus.InvalidPassword; return null; }
      if (!SecUtility.ValidateParameter(ref email, false, false, false, 0)) { status = MembershipCreateStatus.InvalidEmail; return null; }
      if (!SecUtility.ValidateParameter(ref passwordQuestion, false, true, false, 0)) { status = MembershipCreateStatus.InvalidQuestion; return null; }
      if (!SecUtility.ValidateParameter(ref passwordAnswer, false, true, false, 0)) { status = MembershipCreateStatus.InvalidAnswer; return null; }
      return Provider.CreateUser(username, password, email, passwordQuestion, passwordAnswer, isApproved, providerUserKey, out status);
    }

    public static bool ValidateUser(string username, string password) => Provider.ValidateUser(username, password);

    public static MembershipUser GetUser() => GetUser(GetCurrentUserName(), true);
    public static MembershipUser GetUser(bool userIsOnline) => GetUser(GetCurrentUserName(), userIsOnline);
    public static MembershipUser GetUser(string username) => GetUser(username, false);

    public static MembershipUser GetUser(string username, bool userIsOnline) {
      SecUtility.CheckParameter(ref username, true, false, true, 0, "username");
      return Provider.GetUser(username, userIsOnline);
    }

    public static MembershipUser GetUser(object providerUserKey) => GetUser(providerUserKey, false);

    public static MembershipUser GetUser(object providerUserKey, bool userIsOnline) {
      ArgumentNullException.ThrowIfNull(providerUserKey);
      return Provider.GetUser(providerUserKey, userIsOnline);
    }

    public static string GetUserNameByEmail(string emailToMatch) {
      SecUtility.CheckParameter(ref emailToMatch, false, false, false, 0, "emailToMatch");
      return Provider.GetUserNameByEmail(emailToMatch);
    }

    public static bool DeleteUser(string username) {
      SecUtility.CheckParameter(ref username, true, true, true, 0, "username");
      return Provider.DeleteUser(username, true);
    }

    public static bool DeleteUser(string username, bool deleteAllRelatedData) {
      SecUtility.CheckParameter(ref username, true, true, true, 0, "username");
      return Provider.DeleteUser(username, deleteAllRelatedData);
    }

    public static void UpdateUser(MembershipUser user) {
      ArgumentNullException.ThrowIfNull(user);
      user.Update();
    }

    public static MembershipUserCollection GetAllUsers() => GetAllUsers(0, int.MaxValue, out _);

    public static MembershipUserCollection GetAllUsers(int pageIndex, int pageSize, out int totalRecords) {
      if (pageIndex < 0) throw new ArgumentException(MembershipSR.PageIndex_bad, nameof(pageIndex));
      if (pageSize < 1) throw new ArgumentException(MembershipSR.PageSize_bad, nameof(pageSize));
      return Provider.GetAllUsers(pageIndex, pageSize, out totalRecords);
    }

    public static int GetNumberOfUsersOnline() => Provider.GetNumberOfUsersOnline();

    static readonly char[] punctuations = "!@#$%^&*()_-+=[{]};:>|./?".ToCharArray();

    public static string GeneratePassword(int length, int numberOfNonAlphanumericCharacters) {
      if (length < 1 || length > 128) throw new ArgumentException(MembershipSR.Membership_password_length_incorrect);
      if (numberOfNonAlphanumericCharacters > length || numberOfNonAlphanumericCharacters < 0)
        throw new ArgumentException(MembershipSR.Format(MembershipSR.Membership_min_required_non_alphanumeric_characters_incorrect, "numberOfNonAlphanumericCharacters"));

      string password;
      do {
        var buf = new byte[length];
        var cBuf = new char[length];
        int count = 0;
        global::System.Security.Cryptography.RandomNumberGenerator.Fill(buf);
        for (int iter = 0; iter < length; iter++) {
          int i = buf[iter] % 87;
          if (i < 10) cBuf[iter] = (char)('0' + i);
          else if (i < 36) cBuf[iter] = (char)('A' + i - 10);
          else if (i < 62) cBuf[iter] = (char)('a' + i - 36);
          else { cBuf[iter] = punctuations[i - 62]; count++; }
        }
        if (count < numberOfNonAlphanumericCharacters) {
          for (int j = 0; j < numberOfNonAlphanumericCharacters - count; j++) {
            int k;
            do { k = global::System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, length); } while (!char.IsLetterOrDigit(cBuf[k]));
            cBuf[k] = punctuations[global::System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, punctuations.Length)];
          }
        }
        password = new string(cBuf);
      } while (IsDangerousString(password));
      return password;
    }

    // 4.8 CrossSiteScriptingValidation.IsDangerousString: '<' followed by a letter, '!', '/' or '?', or "&#".
    static bool IsDangerousString(string s) {
      for (int i = 0; i < s.Length - 1; i++) {
        char c = s[i], n = s[i + 1];
        if (c == '<' && (char.IsAsciiLetter(n) || n == '!' || n == '/' || n == '?')) return true;
        if (c == '&' && n == '#') return true;
      }
      return false;
    }

    static void Initialize() {
      if (s_Initialized && s_InitializedDefaultProvider) return;
      if (s_InitializeException != null) throw s_InitializeException;
      lock (s_lock) {
        if (s_Initialized && s_InitializedDefaultProvider) return;
        if (s_InitializeException != null) throw s_InitializeException;
        bool initSettings = !s_Initialized;
        // As on 4.8, the default provider is chosen (and the collection made read-only) only after PreApplicationStart code has run,
        // so PreApplicationStart methods (WebMatrix's WebSecurity) can add and remove providers.
        bool initDefault = !s_InitializedDefaultProvider && System.Web.Net10.FrameworkShims.CanInitializeDefaultProvider;
        if (!initSettings && !initDefault) return;
        try {
          var settings = MembershipSection.GetAppSection();
          if (initSettings) InitializeSettings(settings);
          if (initDefault) InitializeDefaultProvider(settings);
        }
        catch (Exception e) {
          s_InitializeException = e;
          throw;
        }
        if (initSettings) s_Initialized = true;
        if (initDefault) s_InitializedDefaultProvider = true;
      }
    }

    static void InitializeSettings(MembershipSection settings) {
      s_HashAlgorithmType = settings.HashAlgorithmType;
      s_HashAlgorithmFromConfig = !string.IsNullOrEmpty(s_HashAlgorithmType);
      // 4.8 falls back to <machineKey validation>, whose default (HMACSHA256) gives "HMACSHA256"; SHA1 for AES/3DES.
      if (!s_HashAlgorithmFromConfig) s_HashAlgorithmType = "HMACSHA256";
      s_Providers = new MembershipProviderCollection();
      ProvidersHelper.InstantiateProviders(settings.Providers, s_Providers, typeof(MembershipProvider));
      s_UserIsOnlineTimeWindow = (int)settings.UserIsOnlineTimeWindow.TotalMinutes;
    }

    static void InitializeDefaultProvider(MembershipSection settings) {
      s_Providers.SetReadOnly();
      if (settings.DefaultProvider == null || s_Providers.Count < 1)
        throw new ProviderException(MembershipSR.Def_membership_provider_not_specified);
      s_Provider = s_Providers[settings.DefaultProvider];
      if (s_Provider == null) {
        var pi = settings.ElementInformation.Properties["defaultProvider"];
        throw new ConfigurationErrorsException(MembershipSR.Def_membership_provider_not_found, pi?.Source ?? settings.SourceFile, pi?.LineNumber ?? 0);
      }
    }

    public static MembershipUserCollection FindUsersByName(string usernameToMatch, int pageIndex, int pageSize, out int totalRecords) {
      SecUtility.CheckParameter(ref usernameToMatch, true, true, false, 0, "usernameToMatch");
      if (pageIndex < 0) throw new ArgumentException(MembershipSR.PageIndex_bad, nameof(pageIndex));
      if (pageSize < 1) throw new ArgumentException(MembershipSR.PageSize_bad, nameof(pageSize));
      return Provider.FindUsersByName(usernameToMatch, pageIndex, pageSize, out totalRecords);
    }

    public static MembershipUserCollection FindUsersByName(string usernameToMatch) {
      SecUtility.CheckParameter(ref usernameToMatch, true, true, false, 0, "usernameToMatch");
      return Provider.FindUsersByName(usernameToMatch, 0, int.MaxValue, out _);
    }

    public static MembershipUserCollection FindUsersByEmail(string emailToMatch, int pageIndex, int pageSize, out int totalRecords) {
      SecUtility.CheckParameter(ref emailToMatch, false, false, false, 0, "emailToMatch");
      if (pageIndex < 0) throw new ArgumentException(MembershipSR.PageIndex_bad, nameof(pageIndex));
      if (pageSize < 1) throw new ArgumentException(MembershipSR.PageSize_bad, nameof(pageSize));
      return Provider.FindUsersByEmail(emailToMatch, pageIndex, pageSize, out totalRecords);
    }

    public static MembershipUserCollection FindUsersByEmail(string emailToMatch) {
      SecUtility.CheckParameter(ref emailToMatch, false, false, false, 0, "emailToMatch");
      return FindUsersByEmail(emailToMatch, 0, int.MaxValue, out _);
    }

    static string GetCurrentUserName() {
      var cur = HttpContext.Current;
      if (cur != null) return cur.User?.Identity?.Name;
      IPrincipal user = Thread.CurrentPrincipal;
      return user?.Identity == null ? string.Empty : user.Identity.Name;
    }

    public static event MembershipValidatePasswordEventHandler ValidatingPassword {
      add => Provider.ValidatingPassword += value;
      remove => Provider.ValidatingPassword -= value;
    }

    static MembershipProviderCollection s_Providers;
    static MembershipProvider s_Provider;
    static int s_UserIsOnlineTimeWindow = 15;
    static readonly object s_lock = new();
    static bool s_Initialized;
    static bool s_InitializedDefaultProvider;
    static Exception s_InitializeException;
    static string s_HashAlgorithmType;
    static bool s_HashAlgorithmFromConfig;

    // Lets a host or a test start over after changing the configuration (4.8 restarted the application domain instead).
    internal static void Reset() {
      lock (s_lock) {
        s_Initialized = false; s_InitializedDefaultProvider = false; s_InitializeException = null; s_Provider = null; s_Providers = null;
      }
    }
  }

  // Messages from the .NET Framework System.Web / System.Web.ApplicationServices resources.
  internal static class MembershipSR {
    internal static string Format(string format, params object[] args) => string.Format(CultureInfo.CurrentCulture, format, args);

    internal const string Def_membership_provider_not_found = "Default Membership Provider could not be found.";
    internal const string Def_membership_provider_not_specified = "Default Membership Provider must be specified.";
    internal const string PageIndex_bad = "The pageIndex must be greater than or equal to zero.";
    internal const string PageSize_bad = "The pageSize must be greater than zero.";
    internal const string Membership_password_length_incorrect = "Password length specified must be between 1 and 128 characters.";
    internal const string Membership_min_required_non_alphanumeric_characters_incorrect = "The value specified in parameter '{0}' should be in the range from zero to the value specified in the password length parameter.";
    internal const string Provider_must_implement_type = "Provider must implement the class '{0}'.";
    internal const string Provider_no_type_name = "Type name must be specified for this provider.";
    internal const string Def_role_provider_not_found = "Default Role Provider could not be found.";
    internal const string Def_role_provider_not_specified = "Default Role Provider must be specified.";
    internal const string Roles_feature_not_enabled = "The Role Manager feature has not been enabled.";
    internal const string Role_provider_name_invalid = "The role provider name specified is invalid.";
    internal const string Role_Principal_not_fully_constructed = "This RolePrincipal object is not fully constructed.";
    internal const string Parameter_can_not_be_empty = "The parameter '{0}' must not be empty.";
    internal const string Parameter_too_long = "The parameter '{0}' is too long: it must not exceed {1} chars in length.";
    internal const string Parameter_can_not_contain_comma = "The parameter '{0}' must not contain commas.";
    internal const string Parameter_array_empty = "The array parameter '{0}' should not be empty.";
    internal const string Parameter_duplicate_array_element = "The array '{0}' should not contain duplicate values.";
    internal const string Value_must_be_boolean = "The value must be boolean (true or false) for property '{0}'.";
    internal const string Value_must_be_non_negative_integer = "The value must be a non-negative 32-bit integer for property '{0}'.";
    internal const string Value_must_be_positive_integer = "The value must be a positive 32-bit integer for property '{0}'.";
    internal const string Value_too_big = "The value '{0}' cannot be greater than '{1}'.";
    internal const string Anonymous_ClearAnonymousIdentifierNotSupported = "ClearAnonymousIdentifier is not supported when the feature is disabled or the user is anonymous.";
    internal const string Anonymous_id_too_long = "The Anonymous Id specified is too long. It can be at most 128 chars long.";
    internal const string Anonymous_id_too_long_2 = "The Anonymous Id specified is too long. It can be at most 512 chars long after encoding.";
    internal const string MembershipPasswordAttribute_InvalidRegularExpression = "The MembershipPasswordAttribute was initialized with an invalid regular expression for password strength.";
    internal const string MembershipPasswordAttribute_InvalidPasswordLength = "The '{0}' field is an invalid password. Password must have {1} or more characters.";
    internal const string MembershipPasswordAttribute_InvalidPasswordNonAlphanumericCharacters = "The '{0}' field is an invalid password. Password must have {1} or more non-alphanumeric characters.";
    internal const string MembershipPasswordAttribute_InvalidPasswordStrength = "The '{0}' field does not meet the complexity requirements for a valid password.";
    internal const string LocalizableString_LocalizationFailed = "Cannot retrieve property '{0}' because localization failed.  Type '{1}' is not public or does not contain a public static string property with the name '{2}'.";
    internal const string Membership_No_Error = "No Error.";
    internal const string Membership_InvalidUserName = "The username supplied is invalid.";
    internal const string Membership_InvalidPassword = "The password supplied is invalid.  Passwords must conform to the password strength requirements configured for the default provider.";
    internal const string Membership_InvalidQuestion = "The password-question supplied is invalid.  Note that the current provider configuration requires a valid password question and answer.  As a result, a CreateUser overload that accepts question and answer parameters must also be used.";
    internal const string Membership_InvalidAnswer = "The password-answer supplied is invalid.";
    internal const string Membership_InvalidEmail = "The E-mail supplied is invalid.";
    internal const string Membership_DuplicateUserName = "The username is already in use.";
    internal const string Membership_DuplicateEmail = "The E-mail address is already in use.";
    internal const string Membership_UserRejected = "The User was rejected.";
    internal const string Membership_InvalidProviderUserKey = "The provider user key supplied is invalid.  It must be of type System.Guid.";
    internal const string Membership_DuplicateProviderUserKey = "The provider user key is already in use.";
    internal const string Membership_provider_name_invalid = "The membership provider name specified is invalid.";
    internal const string Membership_password_decrypt_failed = "Unable to decrypt the password: it was not encrypted by this application's machine key.";
    internal const string Provider_Error = "The Provider encountered an unknown error.";
    internal const string MembershipSqlProvider_description = "SQL membership provider.";
    internal const string RoleSqlProvider_description = "SQL role provider.";
    internal const string MinRequiredNonalphanumericCharacters_can_not_be_more_than_MinRequiredPasswordLength = "The minRequiredNonalphanumericCharacters cannot be greater than minRequiredPasswordLength.";
    internal const string Provider_bad_password_format = "Password format specified is invalid.";
    internal const string Provider_can_not_retrieve_hashed_password = "Configured settings are invalid: Hashed passwords cannot be retrieved. Either set the password format to different type, or set enablePasswordRetrieval to false.";
    internal const string Connection_name_not_specified = "The attribute 'connectionStringName' is missing or empty.";
    internal const string Connection_string_not_found = "The connection name '{0}' was not found in the applications configuration or the connection string is empty.";
    internal const string Provider_unrecognized_attribute = "Attribute not recognized '{0}'";
    internal const string Provider_application_name_too_long = "The application name is too long.";
    internal const string Config_provider_must_exist = "The provider '{0}' specified for the defaultProvider does not exist in the providers collection.";
  }
}

namespace System.Web.Util {
  // 4.8's SecUtility (System.Web/Util/SecUtil.cs), without the SQL schema check.
  internal static class SecUtility {
    internal static string GetDefaultAppName() {
      try {
        string appName = HostingEnvironment.ApplicationVirtualPath;
        if (string.IsNullOrEmpty(appName)) {
          appName = Diagnostics.Process.GetCurrentProcess().MainModule?.ModuleName;
          int indexOfDot = appName?.IndexOf('.') ?? -1;
          if (indexOfDot != -1) appName = appName.Remove(indexOfDot);
        }
        return string.IsNullOrEmpty(appName) ? "/" : appName;
      }
      catch {
        return "/";
      }
    }

    internal static bool ValidatePasswordParameter(ref string param, int maxSize) {
      if (param == null) return false;
      if (param.Length < 1) return false;
      if (maxSize > 0 && param.Length > maxSize) return false;
      return true;
    }

    internal static bool ValidateParameter(ref string param, bool checkForNull, bool checkIfEmpty, bool checkForCommas, int maxSize) {
      if (param == null) return !checkForNull;
      param = param.Trim();
      if ((checkIfEmpty && param.Length < 1) || (maxSize > 0 && param.Length > maxSize) || (checkForCommas && param.Contains(','))) return false;
      return true;
    }

    internal static void CheckPasswordParameter(ref string param, int maxSize, string paramName) {
      if (param == null) throw new ArgumentNullException(paramName);
      if (param.Length < 1) throw new ArgumentException(Security.MembershipSR.Format(Security.MembershipSR.Parameter_can_not_be_empty, paramName), paramName);
      if (maxSize > 0 && param.Length > maxSize)
        throw new ArgumentException(Security.MembershipSR.Format(Security.MembershipSR.Parameter_too_long, paramName, maxSize.ToString(CultureInfo.InvariantCulture)), paramName);
    }

    internal static void CheckParameter(ref string param, bool checkForNull, bool checkIfEmpty, bool checkForCommas, int maxSize, string paramName) {
      if (param == null) {
        if (checkForNull) throw new ArgumentNullException(paramName);
        return;
      }
      param = param.Trim();
      if (checkIfEmpty && param.Length < 1) throw new ArgumentException(Security.MembershipSR.Format(Security.MembershipSR.Parameter_can_not_be_empty, paramName), paramName);
      if (maxSize > 0 && param.Length > maxSize)
        throw new ArgumentException(Security.MembershipSR.Format(Security.MembershipSR.Parameter_too_long, paramName, maxSize.ToString(CultureInfo.InvariantCulture)), paramName);
      if (checkForCommas && param.Contains(',')) throw new ArgumentException(Security.MembershipSR.Format(Security.MembershipSR.Parameter_can_not_contain_comma, paramName), paramName);
    }

    internal static void CheckArrayParameter(ref string[] param, bool checkForNull, bool checkIfEmpty, bool checkForCommas, int maxSize, string paramName) {
      if (param == null) throw new ArgumentNullException(paramName);
      if (param.Length < 1) throw new ArgumentException(Security.MembershipSR.Format(Security.MembershipSR.Parameter_array_empty, paramName), paramName);
      var values = new Hashtable(param.Length);
      for (int i = param.Length - 1; i >= 0; i--) {
        CheckParameter(ref param[i], checkForNull, checkIfEmpty, checkForCommas, maxSize, paramName + "[ " + i.ToString(CultureInfo.InvariantCulture) + " ]");
        if (values.Contains(param[i])) throw new ArgumentException(Security.MembershipSR.Format(Security.MembershipSR.Parameter_duplicate_array_element, paramName), paramName);
        values.Add(param[i], param[i]);
      }
    }

    internal static bool GetBooleanValue(Collections.Specialized.NameValueCollection config, string valueName, bool defaultValue) {
      string sValue = config[valueName];
      if (sValue == null) return defaultValue;
      if (bool.TryParse(sValue, out bool result)) return result;
      throw new ProviderException(Security.MembershipSR.Format(Security.MembershipSR.Value_must_be_boolean, valueName));
    }

    internal static int GetIntValue(Collections.Specialized.NameValueCollection config, string valueName, int defaultValue, bool zeroAllowed, int maxValueAllowed) {
      string sValue = config[valueName];
      if (sValue == null) return defaultValue;
      if (!int.TryParse(sValue, out int iValue)) {
        if (zeroAllowed) throw new ProviderException(Security.MembershipSR.Format(Security.MembershipSR.Value_must_be_non_negative_integer, valueName));
        throw new ProviderException(Security.MembershipSR.Format(Security.MembershipSR.Value_must_be_positive_integer, valueName));
      }
      if (zeroAllowed && iValue < 0) throw new ProviderException(Security.MembershipSR.Format(Security.MembershipSR.Value_must_be_non_negative_integer, valueName));
      if (!zeroAllowed && iValue <= 0) throw new ProviderException(Security.MembershipSR.Format(Security.MembershipSR.Value_must_be_positive_integer, valueName));
      if (maxValueAllowed > 0 && iValue > maxValueAllowed)
        throw new ProviderException(Security.MembershipSR.Format(Security.MembershipSR.Value_too_big, valueName, maxValueAllowed.ToString(CultureInfo.InvariantCulture)));
      return iValue;
    }

    internal static int? GetNullableIntValue(Collections.Specialized.NameValueCollection config, string valueName) {
      string sValue = config[valueName];
      return sValue == null || !int.TryParse(sValue, out int iValue) ? null : iValue;
    }

    // 4.8 resolves connectionStringName through <connectionStrings>; LocalSqlServer is the one 4.8's machine.config declares.
    internal const string LocalSqlServer = "LocalSqlServer";
    internal const string LocalSqlServerConnectionString = @"data source=.\SQLEXPRESS;Integrated Security=SSPI;AttachDBFilename=|DataDirectory|aspnetdb.mdf;User Instance=true";

    internal static string GetConnectionString(Collections.Specialized.NameValueCollection config) {
      string connectionString = config["connectionString"];
      if (!string.IsNullOrEmpty(connectionString)) return connectionString;
      string connectionStringName = config["connectionStringName"];
      if (string.IsNullOrEmpty(connectionStringName)) throw new ProviderException(Security.MembershipSR.Connection_name_not_specified);
      ConnectionStringSettings cs = null;
      try { cs = WebConfigurationManager.ConnectionStrings[connectionStringName]; } catch (ConfigurationException) { }
      connectionString = cs?.ConnectionString;
      if (string.IsNullOrEmpty(connectionString) && connectionStringName == LocalSqlServer) connectionString = LocalSqlServerConnectionString;
      if (string.IsNullOrEmpty(connectionString)) throw new ProviderException(Security.MembershipSR.Format(Security.MembershipSR.Connection_string_not_found, connectionStringName));
      return connectionString;
    }
  }
}
