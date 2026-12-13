// The types .NET Framework 4.x keeps in System.Web.ApplicationServices.dll (4.0.0.0, 31bf3856ad364e35): the membership and role
// provider base classes and their helpers. There is no reference source for that assembly; the public API follows its 4.8 reference
// assembly member for member, and the bodies follow the behavior System.Web relies on. They are defined here, in System.Web, and the
// System.Web.ApplicationServices facade project forwards them here, so net4x code compiled against either assembly binds to them.
#nullable disable
using System.Collections;
using System.Configuration.Provider;
using System.Runtime.Serialization;
using System.Web.Configuration;
using System.Web.Util;

namespace System.Web.Configuration {
  public enum MembershipPasswordCompatibilityMode { Framework20 = 0, Framework40 = 1 }
}

namespace System.Web.Hosting {
  [AttributeUsage(AttributeTargets.Assembly)]
  public sealed class CustomLoaderAttribute : Attribute {
    public CustomLoaderAttribute(Type customLoaderType) { CustomLoaderType = customLoaderType; }
    public Type CustomLoaderType { get; }
  }
}

namespace System.Web.Security {
  public enum MembershipCreateStatus {
    Success, InvalidUserName, InvalidPassword, InvalidQuestion, InvalidAnswer, InvalidEmail, DuplicateUserName, DuplicateEmail,
    UserRejected, InvalidProviderUserKey, DuplicateProviderUserKey, ProviderError,
  }

  public enum MembershipPasswordFormat { Clear = 0, Hashed = 1, Encrypted = 2 }

  public delegate void MembershipValidatePasswordEventHandler(object sender, ValidatePasswordEventArgs e);

  public sealed class ValidatePasswordEventArgs : EventArgs {
    public ValidatePasswordEventArgs(string userName, string password, bool isNewUser) {
      UserName = userName;
      Password = password;
      IsNewUser = isNewUser;
      Cancel = false;
    }
    public string UserName { get; }
    public string Password { get; }
    public bool IsNewUser { get; }
    public bool Cancel { get; set; }
    public Exception FailureInformation { get; set; }
  }

  [Serializable]
  public class MembershipCreateUserException : Exception {
    MembershipCreateStatus _StatusCode = MembershipCreateStatus.ProviderError;

    public MembershipCreateUserException(MembershipCreateStatus statusCode) : base(GetMessageFromStatusCode(statusCode)) { _StatusCode = statusCode; }
    public MembershipCreateUserException(string message) : base(message) { }
    protected MembershipCreateUserException(SerializationInfo info, StreamingContext context) : base(info, context) {
      _StatusCode = (MembershipCreateStatus)info.GetInt32("_StatusCode");
    }
    public MembershipCreateUserException() { }
    public MembershipCreateUserException(string message, Exception innerException) : base(message, innerException) { }

    public MembershipCreateStatus StatusCode => _StatusCode;

    public override void GetObjectData(SerializationInfo info, StreamingContext context) {
      base.GetObjectData(info, context);
      info.AddValue("_StatusCode", _StatusCode);
    }

    internal static string GetMessageFromStatusCode(MembershipCreateStatus statusCode) => statusCode switch {
      MembershipCreateStatus.Success => MembershipSR.Membership_No_Error,
      MembershipCreateStatus.InvalidUserName => MembershipSR.Membership_InvalidUserName,
      MembershipCreateStatus.InvalidPassword => MembershipSR.Membership_InvalidPassword,
      MembershipCreateStatus.InvalidQuestion => MembershipSR.Membership_InvalidQuestion,
      MembershipCreateStatus.InvalidAnswer => MembershipSR.Membership_InvalidAnswer,
      MembershipCreateStatus.InvalidEmail => MembershipSR.Membership_InvalidEmail,
      MembershipCreateStatus.InvalidProviderUserKey => MembershipSR.Membership_InvalidProviderUserKey,
      MembershipCreateStatus.DuplicateUserName => MembershipSR.Membership_DuplicateUserName,
      MembershipCreateStatus.DuplicateEmail => MembershipSR.Membership_DuplicateEmail,
      MembershipCreateStatus.DuplicateProviderUserKey => MembershipSR.Membership_DuplicateProviderUserKey,
      MembershipCreateStatus.UserRejected => MembershipSR.Membership_UserRejected,
      _ => MembershipSR.Provider_Error,
    };
  }

  [Serializable]
  public class MembershipPasswordException : Exception {
    public MembershipPasswordException(string message) : base(message) { }
    protected MembershipPasswordException(SerializationInfo info, StreamingContext context) : base(info, context) { }
    public MembershipPasswordException() { }
    public MembershipPasswordException(string message, Exception innerException) : base(message, innerException) { }
  }

  public abstract class MembershipProvider : ProviderBase {
    // Purposes for EncryptPassword/DecryptPassword. 4.8 encrypted with the <machineKey> decryption key; here the bytes are
    // protected with MachineKey (ASP.NET Core data protection), so passwords encrypted by 4.8 do not decrypt here.
    const string PasswordPurpose = "System.Web.Security.MembershipProvider.Password";

    MembershipValidatePasswordEventHandler _EventHandler;

    protected MembershipProvider() { }

    public abstract bool EnablePasswordRetrieval { get; }
    public abstract bool EnablePasswordReset { get; }
    public abstract bool RequiresQuestionAndAnswer { get; }
    public abstract string ApplicationName { get; set; }
    public abstract int MaxInvalidPasswordAttempts { get; }
    public abstract int PasswordAttemptWindow { get; }
    public abstract bool RequiresUniqueEmail { get; }
    public abstract MembershipPasswordFormat PasswordFormat { get; }
    public abstract int MinRequiredPasswordLength { get; }
    public abstract int MinRequiredNonAlphanumericCharacters { get; }
    public abstract string PasswordStrengthRegularExpression { get; }

    public abstract MembershipUser CreateUser(string username, string password, string email, string passwordQuestion, string passwordAnswer, bool isApproved, object providerUserKey, out MembershipCreateStatus status);
    public abstract bool ChangePasswordQuestionAndAnswer(string username, string password, string newPasswordQuestion, string newPasswordAnswer);
    public abstract string GetPassword(string username, string answer);
    public abstract bool ChangePassword(string username, string oldPassword, string newPassword);
    public abstract string ResetPassword(string username, string answer);
    public abstract void UpdateUser(MembershipUser user);
    public abstract bool ValidateUser(string username, string password);
    public abstract bool UnlockUser(string userName);
    public abstract MembershipUser GetUser(object providerUserKey, bool userIsOnline);
    public abstract MembershipUser GetUser(string username, bool userIsOnline);
    public abstract string GetUserNameByEmail(string email);
    public abstract bool DeleteUser(string username, bool deleteAllRelatedData);
    public abstract MembershipUserCollection GetAllUsers(int pageIndex, int pageSize, out int totalRecords);
    public abstract int GetNumberOfUsersOnline();
    public abstract MembershipUserCollection FindUsersByName(string usernameToMatch, int pageIndex, int pageSize, out int totalRecords);
    public abstract MembershipUserCollection FindUsersByEmail(string emailToMatch, int pageIndex, int pageSize, out int totalRecords);

    public event MembershipValidatePasswordEventHandler ValidatingPassword {
      add => _EventHandler += value;
      remove => _EventHandler -= value;
    }

    protected virtual byte[] EncryptPassword(byte[] password) => EncryptPassword(password, MembershipPasswordCompatibilityMode.Framework20);

    protected virtual byte[] EncryptPassword(byte[] password, MembershipPasswordCompatibilityMode legacyPasswordCompatibilityMode) {
      ArgumentNullException.ThrowIfNull(password);
      return MachineKey.Protect(password, PasswordPurpose, legacyPasswordCompatibilityMode.ToString());
    }

    protected virtual byte[] DecryptPassword(byte[] encodedPassword) {
      ArgumentNullException.ThrowIfNull(encodedPassword);
      foreach (var mode in new[] { MembershipPasswordCompatibilityMode.Framework20, MembershipPasswordCompatibilityMode.Framework40 }) {
        try { return MachineKey.Unprotect(encodedPassword, PasswordPurpose, mode.ToString()); }
        catch (Exception e) when (e is global::System.Security.Cryptography.CryptographicException) { }
      }
      throw new ProviderException(MembershipSR.Membership_password_decrypt_failed);
    }

    protected virtual void OnValidatingPassword(ValidatePasswordEventArgs e) => _EventHandler?.Invoke(this, e);
  }

  public sealed class MembershipProviderCollection : ProviderCollection {
    public MembershipProviderCollection() { }

    public override void Add(ProviderBase provider) {
      ArgumentNullException.ThrowIfNull(provider);
      if (provider is not MembershipProvider)
        throw new ArgumentException(MembershipSR.Format(MembershipSR.Provider_must_implement_type, typeof(MembershipProvider).ToString()), nameof(provider));
      base.Add(provider);
    }

    public new MembershipProvider this[string name] => (MembershipProvider)base[name];

    public void CopyTo(MembershipProvider[] array, int index) => base.CopyTo(array, index);
  }

  [Serializable]
  public sealed class MembershipUserCollection : ICollection {
    readonly Hashtable _Indices = new(10, StringComparer.CurrentCultureIgnoreCase);
    readonly ArrayList _Values = new();
    bool _ReadOnly;

    public MembershipUserCollection() { }

    public void Add(MembershipUser user) {
      ArgumentNullException.ThrowIfNull(user);
      if (_ReadOnly) throw new NotSupportedException();
      int pos = _Values.Add(user);
      try {
        _Indices.Add(user.UserName, pos);
      }
      catch {
        _Values.RemoveAt(pos);
        throw;
      }
    }

    public void Remove(string name) {
      if (_ReadOnly) throw new NotSupportedException();
      object pos = _Indices[name];
      if (pos == null || pos is not int) return;
      int curPos = (int)pos;
      if (curPos >= _Values.Count) return;
      _Values.RemoveAt(curPos);
      _Indices.Remove(name);
      var keys = new ArrayList();
      foreach (DictionaryEntry de in _Indices)
        if ((int)de.Value > curPos) keys.Add(de.Key);
      foreach (string key in keys) _Indices[key] = ((int)_Indices[key]) - 1;
    }

    public MembershipUser this[string name] {
      get {
        object pos = _Indices[name];
        if (pos == null || pos is not int) return null;
        int ipos = (int)pos;
        if (ipos >= _Values.Count) return null;
        return (MembershipUser)_Values[ipos];
      }
    }

    public IEnumerator GetEnumerator() => _Values.GetEnumerator();

    public void SetReadOnly() { if (_ReadOnly) return; _ReadOnly = true; }

    public void Clear() { _Values.Clear(); _Indices.Clear(); }

    public int Count => _Values.Count;
    public bool IsSynchronized => false;
    public object SyncRoot => this;

    void ICollection.CopyTo(Array array, int index) => _Values.CopyTo(array, index);

    public void CopyTo(MembershipUser[] array, int index) => _Values.CopyTo(array, index);
  }

  [Serializable]
  public class MembershipUser {
    string _UserName;
    object _ProviderUserKey;
    string _Email;
    string _PasswordQuestion;
    string _Comment;
    bool _IsApproved;
    bool _IsLockedOut;
    DateTime _LastLockoutDate;
    DateTime _CreationDate;
    DateTime _LastLoginDate;
    DateTime _LastActivityDate;
    DateTime _LastPasswordChangedDate;
    string _ProviderName;

    public MembershipUser(string providerName, string name, object providerUserKey, string email, string passwordQuestion, string comment,
                          bool isApproved, bool isLockedOut, DateTime creationDate, DateTime lastLoginDate, DateTime lastActivityDate,
                          DateTime lastPasswordChangedDate, DateTime lastLockoutDate) {
      if (providerName == null || Membership.Providers[providerName] == null)
        throw new ArgumentException(MembershipSR.Membership_provider_name_invalid, nameof(providerName));
      name = name?.Trim();
      email = email?.Trim();
      passwordQuestion = passwordQuestion?.Trim();
      _ProviderName = providerName;
      _UserName = name;
      _ProviderUserKey = providerUserKey;
      _Email = email;
      _PasswordQuestion = passwordQuestion;
      _Comment = comment;
      _IsApproved = isApproved;
      _IsLockedOut = isLockedOut;
      // Dates are kept as UTC and handed out as local time, as 4.8 did.
      _CreationDate = creationDate.ToUniversalTime();
      _LastLoginDate = lastLoginDate.ToUniversalTime();
      _LastActivityDate = lastActivityDate.ToUniversalTime();
      _LastPasswordChangedDate = lastPasswordChangedDate.ToUniversalTime();
      _LastLockoutDate = lastLockoutDate.ToUniversalTime();
    }

    protected MembershipUser() { }

    public virtual string UserName => _UserName;
    public virtual object ProviderUserKey => _ProviderUserKey;
    public virtual string Email { get => _Email; set => _Email = value; }
    public virtual string PasswordQuestion => _PasswordQuestion;
    public virtual string Comment { get => _Comment; set => _Comment = value; }
    public virtual bool IsApproved { get => _IsApproved; set => _IsApproved = value; }
    public virtual bool IsLockedOut => _IsLockedOut;
    public virtual DateTime LastLockoutDate => _LastLockoutDate.ToLocalTime();
    public virtual DateTime CreationDate => _CreationDate.ToLocalTime();
    public virtual DateTime LastLoginDate { get => _LastLoginDate.ToLocalTime(); set => _LastLoginDate = value.ToUniversalTime(); }
    public virtual DateTime LastActivityDate { get => _LastActivityDate.ToLocalTime(); set => _LastActivityDate = value.ToUniversalTime(); }
    public virtual DateTime LastPasswordChangedDate => _LastPasswordChangedDate.ToLocalTime();
    public virtual string ProviderName => _ProviderName;

    public virtual bool IsOnline {
      get {
        var ts = new TimeSpan(0, Membership.UserIsOnlineTimeWindow, 0);
        var dt = DateTime.UtcNow.Subtract(ts);
        return LastActivityDate.ToUniversalTime() > dt;
      }
    }

    public override string ToString() => UserName;

    MembershipProvider Provider => Membership.Providers[ProviderName];

    internal virtual void Update() {
      Provider.UpdateUser(this);
      UpdateSelf();
    }

    public virtual string GetPassword() => GetPassword(null);

    public virtual string GetPassword(string passwordAnswer) => Provider.GetPassword(UserName, passwordAnswer);

    public virtual bool ChangePassword(string oldPassword, string newPassword) {
      SecUtility.CheckPasswordParameter(ref oldPassword, 0, nameof(oldPassword));
      SecUtility.CheckPasswordParameter(ref newPassword, 0, nameof(newPassword));
      if (!Provider.ChangePassword(UserName, oldPassword, newPassword)) return false;
      UpdateSelf();
      return true;
    }

    public virtual bool ChangePasswordQuestionAndAnswer(string password, string newPasswordQuestion, string newPasswordAnswer) {
      SecUtility.CheckPasswordParameter(ref password, 0, nameof(password));
      SecUtility.CheckParameter(ref newPasswordQuestion, false, true, false, 0, nameof(newPasswordQuestion));
      SecUtility.CheckParameter(ref newPasswordAnswer, false, true, false, 0, nameof(newPasswordAnswer));
      if (!Provider.ChangePasswordQuestionAndAnswer(UserName, password, newPasswordQuestion, newPasswordAnswer)) return false;
      UpdateSelf();
      return true;
    }

    public virtual string ResetPassword(string passwordAnswer) {
      string pass = Provider.ResetPassword(UserName, passwordAnswer);
      if (!string.IsNullOrEmpty(pass)) UpdateSelf();
      return pass;
    }

    public virtual string ResetPassword() => ResetPassword(null);

    public virtual bool UnlockUser() {
      if (Provider.UnlockUser(UserName)) {
        UpdateSelf();
        return !IsLockedOut;
      }
      return false;
    }

    void UpdateSelf() {
      MembershipUser mu = Provider.GetUser(UserName, false);
      if (mu == null) return;
      try { _LastPasswordChangedDate = mu.LastPasswordChangedDate.ToUniversalTime(); } catch (NotSupportedException) { }
      try { LastActivityDate = mu.LastActivityDate; } catch (NotSupportedException) { }
      try { LastLoginDate = mu.LastLoginDate; } catch (NotSupportedException) { }
      try { _CreationDate = mu.CreationDate.ToUniversalTime(); } catch (NotSupportedException) { }
      try { _LastLockoutDate = mu.LastLockoutDate.ToUniversalTime(); } catch (NotSupportedException) { }
      try { _IsLockedOut = mu.IsLockedOut; } catch (NotSupportedException) { }
      try { IsApproved = mu.IsApproved; } catch (NotSupportedException) { }
      try { Comment = mu.Comment; } catch (NotSupportedException) { }
      try { _PasswordQuestion = mu.PasswordQuestion; } catch (NotSupportedException) { }
      try { Email = mu.Email; } catch (NotSupportedException) { }
      try { _ProviderUserKey = mu.ProviderUserKey; } catch (NotSupportedException) { }
    }
  }

  public abstract class RoleProvider : ProviderBase {
    protected RoleProvider() { }
    public abstract string ApplicationName { get; set; }
    public abstract bool IsUserInRole(string username, string roleName);
    public abstract string[] GetRolesForUser(string username);
    public abstract void CreateRole(string roleName);
    public abstract bool DeleteRole(string roleName, bool throwOnPopulatedRole);
    public abstract bool RoleExists(string roleName);
    public abstract void AddUsersToRoles(string[] usernames, string[] roleNames);
    public abstract void RemoveUsersFromRoles(string[] usernames, string[] roleNames);
    public abstract string[] GetUsersInRole(string roleName);
    public abstract string[] GetAllRoles();
    public abstract string[] FindUsersInRole(string roleName, string usernameToMatch);
  }
}
