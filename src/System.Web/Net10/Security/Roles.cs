// 4.8's role manager: Roles (static facade over the configured RoleProvider), RoleProviderCollection, RolePrincipal and
// RoleManagerModule, ported from reference source. Settings and providers come from <system.web><roleManager>
// (RoleManagerSection.GetAppSection). ETW tracing, hosting permission checks and the PreStartInit-stage gates are left out.
// RolePrincipal's role cookie keeps 4.8's fields (version, issue/expiry, provider, user, cached role list) but is written with a
// small binary writer instead of BinaryFormatter, and protected with MachineKey, so a 4.8 .ASPXROLES cookie is not read here
// (it is ignored and rebuilt from the provider, as 4.8 did with any cookie it could not decode).
#nullable disable
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Configuration;
using System.Configuration.Provider;
using System.IO;
using System.Runtime.Serialization;
using System.Security.Claims;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Configuration;
using System.Web.Util;

namespace System.Web.Security {
  public static class Roles {
    public static RoleProvider Provider {
      get {
        EnsureEnabled();
        if (s_Provider == null) throw new InvalidOperationException(MembershipSR.Def_role_provider_not_found);
        return s_Provider;
      }
    }

    public static RoleProviderCollection Providers { get { EnsureEnabled(); return s_Providers; } }
    public static string CookieName { get { Initialize(); return s_CookieName; } }
    public static bool CacheRolesInCookie { get { Initialize(); return s_CacheRolesInCookie; } }
    public static int CookieTimeout { get { Initialize(); return s_CookieTimeout; } }
    public static string CookiePath { get { Initialize(); return s_CookiePath; } }
    public static bool CookieRequireSSL { get { Initialize(); return s_CookieRequireSSL; } }
    public static bool CookieSlidingExpiration { get { Initialize(); return s_CookieSlidingExpiration; } }
    public static CookieProtection CookieProtectionValue { get { Initialize(); return s_CookieProtection; } }
    public static bool CreatePersistentCookie { get { Initialize(); return s_CreatePersistentCookie; } }
    public static string Domain { get { Initialize(); return s_Domain; } }
    public static int MaxCachedResults { get { Initialize(); return s_MaxCachedResults; } }

    public static bool Enabled {
      get {
        if (!s_Initialized && !s_EnabledSet) {
          s_Enabled = RoleManagerSection.GetAppSection().Enabled;
          s_EnabledSet = true;
        }
        return s_Enabled;
      }
      // 4.8 only allows this from a PreApplicationStart method (BuildManager.ThrowIfPreAppStartNotRunning); not enforced here.
      set {
        s_Enabled = value;
        s_EnabledSet = true;
      }
    }

    public static string ApplicationName {
      get => Provider.ApplicationName;
      set => Provider.ApplicationName = value;
    }

    public static bool IsUserInRole(string username, string roleName) {
      EnsureEnabled();
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      SecUtility.CheckParameter(ref username, true, false, true, 0, "username");
      if (username.Length < 1) return false;
      IPrincipal user = GetCurrentUser();
      if (user is RolePrincipal rp && rp.ProviderName == Provider.Name && string.Equals(username, user.Identity?.Name, StringComparison.OrdinalIgnoreCase))
        return user.IsInRole(roleName);
      return Provider.IsUserInRole(username, roleName);
    }

    public static bool IsUserInRole(string roleName) => IsUserInRole(GetCurrentUserName(), roleName);

    public static string[] GetRolesForUser(string username) {
      EnsureEnabled();
      SecUtility.CheckParameter(ref username, true, false, true, 0, "username");
      if (username.Length < 1) return new string[0];
      IPrincipal user = GetCurrentUser();
      if (user is RolePrincipal rp && rp.ProviderName == Provider.Name && string.Equals(username, user.Identity?.Name, StringComparison.OrdinalIgnoreCase))
        return rp.GetRoles();
      return Provider.GetRolesForUser(username);
    }

    public static string[] GetRolesForUser() => GetRolesForUser(GetCurrentUserName());

    public static string[] GetUsersInRole(string roleName) {
      EnsureEnabled();
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      return Provider.GetUsersInRole(roleName);
    }

    public static void CreateRole(string roleName) {
      EnsureEnabled();
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      Provider.CreateRole(roleName);
    }

    public static bool DeleteRole(string roleName, bool throwOnPopulatedRole) {
      EnsureEnabled();
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      bool roleDeleted = Provider.DeleteRole(roleName, throwOnPopulatedRole);
      try {
        if (GetCurrentUser() is RolePrincipal user && user.ProviderName == Provider.Name && user.IsRoleListCached && user.IsInRole(roleName))
          user.SetDirty();
      }
      catch { }
      return roleDeleted;
    }

    public static bool DeleteRole(string roleName) => DeleteRole(roleName, true);

    public static bool RoleExists(string roleName) {
      EnsureEnabled();
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      return Provider.RoleExists(roleName);
    }

    public static void AddUserToRole(string username, string roleName) {
      EnsureEnabled();
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      SecUtility.CheckParameter(ref username, true, true, true, 0, "username");
      Provider.AddUsersToRoles(new[] { username }, new[] { roleName });
      SetDirtyIfCurrent(username);
    }

    public static void AddUserToRoles(string username, string[] roleNames) {
      EnsureEnabled();
      SecUtility.CheckParameter(ref username, true, true, true, 0, "username");
      SecUtility.CheckArrayParameter(ref roleNames, true, true, true, 0, "roleNames");
      Provider.AddUsersToRoles(new[] { username }, roleNames);
      SetDirtyIfCurrent(username);
    }

    public static void AddUsersToRole(string[] usernames, string roleName) {
      EnsureEnabled();
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      SecUtility.CheckArrayParameter(ref usernames, true, true, true, 0, "usernames");
      Provider.AddUsersToRoles(usernames, new[] { roleName });
      SetDirtyIfCurrent(usernames);
    }

    public static void AddUsersToRoles(string[] usernames, string[] roleNames) {
      EnsureEnabled();
      SecUtility.CheckArrayParameter(ref roleNames, true, true, true, 0, "roleNames");
      SecUtility.CheckArrayParameter(ref usernames, true, true, true, 0, "usernames");
      Provider.AddUsersToRoles(usernames, roleNames);
      SetDirtyIfCurrent(usernames);
    }

    public static void RemoveUserFromRole(string username, string roleName) {
      EnsureEnabled();
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      SecUtility.CheckParameter(ref username, true, true, true, 0, "username");
      Provider.RemoveUsersFromRoles(new[] { username }, new[] { roleName });
      SetDirtyIfCurrent(username);
    }

    public static void RemoveUserFromRoles(string username, string[] roleNames) {
      EnsureEnabled();
      SecUtility.CheckParameter(ref username, true, true, true, 0, "username");
      SecUtility.CheckArrayParameter(ref roleNames, true, true, true, 0, "roleNames");
      Provider.RemoveUsersFromRoles(new[] { username }, roleNames);
      SetDirtyIfCurrent(username);
    }

    public static void RemoveUsersFromRole(string[] usernames, string roleName) {
      EnsureEnabled();
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      SecUtility.CheckArrayParameter(ref usernames, true, true, true, 0, "usernames");
      Provider.RemoveUsersFromRoles(usernames, new[] { roleName });
      SetDirtyIfCurrent(usernames);
    }

    public static void RemoveUsersFromRoles(string[] usernames, string[] roleNames) {
      EnsureEnabled();
      SecUtility.CheckArrayParameter(ref roleNames, true, true, true, 0, "roleNames");
      SecUtility.CheckArrayParameter(ref usernames, true, true, true, 0, "usernames");
      Provider.RemoveUsersFromRoles(usernames, roleNames);
      SetDirtyIfCurrent(usernames);
    }

    static void SetDirtyIfCurrent(params string[] usernames) {
      try {
        if (GetCurrentUser() is RolePrincipal user && user.ProviderName == Provider.Name && user.IsRoleListCached)
          foreach (string username in usernames)
            if (string.Equals(user.Identity?.Name, username, StringComparison.OrdinalIgnoreCase)) {
              user.SetDirty();
              break;
            }
      }
      catch { }
    }

    public static string[] GetAllRoles() {
      EnsureEnabled();
      return Provider.GetAllRoles();
    }

    public static void DeleteCookie() {
      EnsureEnabled();
      if (string.IsNullOrEmpty(CookieName)) return;
      HttpContext context = HttpContext.Current;
      if (context == null) return;
      var cookie = new HttpCookie(CookieName, string.Empty) {
        HttpOnly = true, Path = CookiePath, Expires = new DateTime(1999, 10, 12), Secure = CookieRequireSSL,
      };
      if (Domain != null) cookie.Domain = Domain;
      context.Response.Cookies.Remove(CookieName);
      context.Response.Cookies.Add(cookie);
    }

    public static string[] FindUsersInRole(string roleName, string usernameToMatch) {
      EnsureEnabled();
      SecUtility.CheckParameter(ref roleName, true, true, true, 0, "roleName");
      SecUtility.CheckParameter(ref usernameToMatch, true, true, false, 0, "usernameToMatch");
      return Provider.FindUsersInRole(roleName, usernameToMatch);
    }

    static void EnsureEnabled() {
      Initialize();
      if (!s_Enabled) throw new ProviderException(MembershipSR.Roles_feature_not_enabled);
    }

    static void Initialize() {
      if (s_Initialized) {
        if (s_InitializeException != null) throw s_InitializeException;
        if (s_InitializedDefaultProvider) return;
      }
      lock (s_lock) {
        if (s_Initialized) {
          if (s_InitializeException != null) throw s_InitializeException;
          if (s_InitializedDefaultProvider) return;
        }
        try {
          RoleManagerSection settings = RoleManagerSection.GetAppSection();
          if (!s_EnabledSet) s_Enabled = settings.Enabled;
          s_CookieName = settings.CookieName;
          s_CacheRolesInCookie = settings.CacheRolesInCookie;
          s_CookieTimeout = (int)settings.CookieTimeout.TotalMinutes;
          s_CookiePath = settings.CookiePath;
          s_CookieRequireSSL = settings.CookieRequireSSL;
          s_CookieSlidingExpiration = settings.CookieSlidingExpiration;
          s_CookieProtection = settings.CookieProtection;
          s_Domain = settings.Domain;
          s_CreatePersistentCookie = settings.CreatePersistentCookie;
          s_MaxCachedResults = settings.MaxCachedResults;
          if (s_Enabled) { // Instantiate providers only if the feature is enabled
            if (s_MaxCachedResults < 0) throw new ProviderException(MembershipSR.Format(MembershipSR.Value_must_be_non_negative_integer, "maxCachedResults"));
            if (!s_Initialized) {
              s_Providers = new RoleProviderCollection();
              ProvidersHelper.InstantiateProviders(settings.Providers, s_Providers, typeof(RoleProvider));
            }
            // As on 4.8, chosen only after PreApplicationStart code has run, which may add or remove providers.
            if (!s_InitializedDefaultProvider && System.Web.Net10.FrameworkShims.CanInitializeDefaultProvider) {
              s_Providers.SetReadOnly();
              if (settings.DefaultProvider == null) {
                s_InitializeException = new ProviderException(MembershipSR.Def_role_provider_not_specified);
              }
              else {
                try { s_Provider = s_Providers[settings.DefaultProvider]; } catch { }
              }
              if (s_Provider == null) {
                var pi = settings.ElementInformation.Properties["defaultProvider"];
                s_InitializeException = new ConfigurationErrorsException(MembershipSR.Def_role_provider_not_found, pi?.Source ?? settings.SourceFile, pi?.LineNumber ?? 0);
              }
              s_InitializedDefaultProvider = true;
            }
          }
        }
        catch (Exception e) {
          s_InitializeException = e;
        }
        s_Initialized = true;
      }
      if (s_InitializeException != null) throw s_InitializeException;
    }

    static RoleProvider s_Provider;
    static bool s_Enabled;
    static string s_CookieName;
    static bool s_CacheRolesInCookie;
    static int s_CookieTimeout;
    static string s_CookiePath;
    static bool s_CookieRequireSSL;
    static bool s_CookieSlidingExpiration;
    static CookieProtection s_CookieProtection;
    static string s_Domain;
    static bool s_Initialized;
    static bool s_InitializedDefaultProvider;
    static bool s_EnabledSet;
    static RoleProviderCollection s_Providers;
    static Exception s_InitializeException;
    static bool s_CreatePersistentCookie;
    static readonly object s_lock = new();
    static int s_MaxCachedResults = 25;

    // Lets a host or a test start over after changing the configuration (4.8 restarted the application domain instead).
    internal static void Reset() {
      lock (s_lock) {
        s_Initialized = false; s_InitializedDefaultProvider = false; s_InitializeException = null; s_Provider = null; s_Providers = null; s_EnabledSet = false;
      }
    }

    static string GetCurrentUserName() {
      IPrincipal user = GetCurrentUser();
      return user?.Identity == null ? string.Empty : user.Identity.Name ?? string.Empty;
    }

    static IPrincipal GetCurrentUser() {
      HttpContext cur = HttpContext.Current;
      if (cur != null) return cur.User;
      return Thread.CurrentPrincipal;
    }
  }

  public sealed class RoleProviderCollection : ProviderCollection {
    public RoleProviderCollection() { }

    public override void Add(ProviderBase provider) {
      ArgumentNullException.ThrowIfNull(provider);
      if (provider is not RoleProvider)
        throw new ArgumentException(MembershipSR.Format(MembershipSR.Provider_must_implement_type, typeof(RoleProvider).ToString()), nameof(provider));
      base.Add(provider);
    }

    public new RoleProvider this[string name] => (RoleProvider)base[name];

    public void CopyTo(RoleProvider[] array, int index) => base.CopyTo(array, index);
  }

  [Serializable]
  public class RolePrincipal : ClaimsPrincipal, ISerializable {
    const string TicketPurpose = "RolePrincipal.Ticket";
    const byte TicketFormat = 1;

    public RolePrincipal(IIdentity identity, string encryptedTicket) {
      ArgumentNullException.ThrowIfNull(identity);
      ArgumentNullException.ThrowIfNull(encryptedTicket);
      _Identity = identity;
      _ProviderName = Roles.Provider.Name;
      if (identity.IsAuthenticated) InitFromEncryptedTicket(encryptedTicket);
      else Init();
    }

    public RolePrincipal(IIdentity identity) {
      ArgumentNullException.ThrowIfNull(identity);
      _Identity = identity;
      Init();
    }

    public RolePrincipal(string providerName, IIdentity identity) {
      ArgumentNullException.ThrowIfNull(identity);
      if (providerName == null) throw new ArgumentException(MembershipSR.Role_provider_name_invalid, nameof(providerName));
      _ProviderName = providerName;
      if (Roles.Providers[providerName] == null) throw new ArgumentException(MembershipSR.Role_provider_name_invalid, nameof(providerName));
      _Identity = identity;
      Init();
    }

    public RolePrincipal(string providerName, IIdentity identity, string encryptedTicket) {
      ArgumentNullException.ThrowIfNull(identity);
      ArgumentNullException.ThrowIfNull(encryptedTicket);
      if (providerName == null) throw new ArgumentException(MembershipSR.Role_provider_name_invalid, nameof(providerName));
      _ProviderName = providerName;
      if (Roles.Providers[_ProviderName] == null) throw new ArgumentException(MembershipSR.Role_provider_name_invalid, nameof(providerName));
      _Identity = identity;
      if (identity.IsAuthenticated) InitFromEncryptedTicket(encryptedTicket);
      else Init();
    }

    void InitFromEncryptedTicket(string encryptedTicket) {
      if (!string.IsNullOrEmpty(encryptedTicket)) {
        byte[] bTicket = null;
        try { bTicket = CookieProtectionHelper.Decode(Roles.CookieProtectionValue, encryptedTicket, TicketPurpose); } catch { }
        if (bTicket != null && TryReadTicket(bTicket, out var t)
            && string.Equals(t.Username, _Identity.Name, StringComparison.OrdinalIgnoreCase)
            && string.Equals(t.ProviderName, _ProviderName, StringComparison.OrdinalIgnoreCase)
            && DateTime.UtcNow <= t.ExpireDate) {
          _Version = t.Version;
          _ExpireDate = t.ExpireDate;
          _IssueDate = t.IssueDate;
          _IsRoleListCached = t.IsRoleListCached;
          _CachedListChanged = false;
          _Username = t.Username;
          _Roles = new HybridDictionary(true);
          foreach (var role in t.Roles) if (_Roles[role] == null) _Roles.Add(role, string.Empty);
          // As in 4.8, a principal restored from the cookie gets no role-claims identity, so IsInRole for a role not in the
          // cached list does not go back to the provider.
          RenewIfOld();
          return;
        }
      }
      Init();
      _CachedListChanged = true;
    }

    void Init() {
      _Version = 1;
      _IssueDate = DateTime.UtcNow;
      _ExpireDate = DateTime.UtcNow.AddMinutes(Roles.CookieTimeout);
      _IsRoleListCached = false;
      _CachedListChanged = false;
      _ProviderName ??= Roles.Provider.Name;
      _Roles ??= new HybridDictionary(true);
      if (_Identity != null) _Username = _Identity.Name;
      AddIdentityAttachingRoles(_Identity);
    }

    // 4.8 attaches the provider's roles to a copy of the identity as role claims, computed when first read.
    void AddIdentityAttachingRoles(IIdentity identity) {
      if (identity == null) return;
      base.AddIdentity(new RoleClaimsIdentity(identity, this));
    }

    sealed class RoleClaimsIdentity : ClaimsIdentity {
      readonly RolePrincipal _principal;
      public RoleClaimsIdentity(IIdentity identity, RolePrincipal principal) : base(identity) { _principal = principal; }
      RoleClaimsIdentity(RoleClaimsIdentity other) : base(other) { _principal = other._principal; }
      public override ClaimsIdentity Clone() => new RoleClaimsIdentity(this);
      public override IEnumerable<Claim> Claims {
        get {
          foreach (var c in base.Claims) yield return c;
          if (_principal._Identity == null || !_principal._Identity.IsAuthenticated) yield break;
          foreach (string role in _principal.GetRoles())
            yield return new Claim(RoleClaimType, role, ClaimValueTypes.String, _principal.ProviderName, _principal.ProviderName, this);
        }
      }
    }

    public int Version => _Version;
    public DateTime ExpireDate => _ExpireDate.ToLocalTime();
    public DateTime IssueDate => _IssueDate.ToLocalTime();
    public bool Expired => _ExpireDate < DateTime.UtcNow;
    public string CookiePath => Roles.CookiePath;
    public override IIdentity Identity => _Identity;
    public bool IsRoleListCached => _IsRoleListCached;
    public bool CachedListChanged => _CachedListChanged;
    public string ProviderName => _ProviderName;

    public string ToEncryptedTicket() {
      if (!Roles.Enabled) return null;
      if (_Identity != null && !_Identity.IsAuthenticated) return null;
      if (_Identity == null && string.IsNullOrEmpty(_Username)) return null;
      if (_Roles.Count > Roles.MaxCachedResults) return null;
      return CookieProtectionHelper.Encode(Roles.CookieProtectionValue, WriteTicket(), TicketPurpose);
    }

    byte[] WriteTicket() {
      using var ms = new MemoryStream();
      using (var w = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true)) {
        w.Write(TicketFormat);
        w.Write(_Version);
        w.Write(_ExpireDate.ToBinary());
        w.Write(_IssueDate.ToBinary());
        w.Write(_ProviderName ?? string.Empty);
        w.Write((_Identity == null ? _Username : _Identity.Name) ?? string.Empty);
        w.Write(_IsRoleListCached);
        w.Write(_Roles.Count);
        foreach (string role in _Roles.Keys) w.Write(role);
      }
      return ms.ToArray();
    }

    record struct Ticket(int Version, DateTime ExpireDate, DateTime IssueDate, string ProviderName, string Username, bool IsRoleListCached, string[] Roles);

    static bool TryReadTicket(byte[] data, out Ticket ticket) {
      ticket = default;
      try {
        using var r = new BinaryReader(new MemoryStream(data), Encoding.UTF8);
        if (r.ReadByte() != TicketFormat) return false;
        int version = r.ReadInt32();
        var expire = DateTime.FromBinary(r.ReadInt64());
        var issue = DateTime.FromBinary(r.ReadInt64());
        var provider = r.ReadString();
        var user = r.ReadString();
        bool cached = r.ReadBoolean();
        int count = r.ReadInt32();
        if (count < 0 || count > 10000) return false;
        var roles = new string[count];
        for (int i = 0; i < count; i++) roles[i] = r.ReadString();
        ticket = new Ticket(version, expire, issue, provider, user, cached, roles);
        return true;
      }
      catch (EndOfStreamException) { return false; }
      catch (IOException) { return false; }
    }

    void RenewIfOld() {
      if (!Roles.CookieSlidingExpiration) return;
      DateTime dtN = DateTime.UtcNow;
      TimeSpan t1 = dtN - _IssueDate;
      TimeSpan t2 = _ExpireDate - dtN;
      if (t2 > t1) return;
      _ExpireDate = dtN + (_ExpireDate - _IssueDate);
      _IssueDate = dtN;
      _CachedListChanged = true;
    }

    public string[] GetRoles() {
      if (_Identity == null) throw new ProviderException(MembershipSR.Role_Principal_not_fully_constructed);
      if (!_Identity.IsAuthenticated) return new string[0];
      string[] roles;
      if (!_IsRoleListCached || !_GetRolesCalled) {
        _Roles.Clear();
        roles = Roles.Providers[_ProviderName].GetRolesForUser(Identity.Name);
        foreach (string role in roles)
          if (_Roles[role] == null) _Roles.Add(role, string.Empty);
        _IsRoleListCached = true;
        _CachedListChanged = true;
        _GetRolesCalled = true;
        return roles;
      }
      roles = new string[_Roles.Count];
      int index = 0;
      foreach (string role in _Roles.Keys) roles[index++] = role;
      return roles;
    }

    public override bool IsInRole(string role) {
      if (_Identity == null) throw new ProviderException(MembershipSR.Role_Principal_not_fully_constructed);
      if (!_Identity.IsAuthenticated || role == null) return false;
      role = role.Trim();
      if (!IsRoleListCached) {
        _Roles.Clear();
        string[] roles = Roles.Providers[_ProviderName].GetRolesForUser(Identity.Name);
        foreach (string roleTemp in roles)
          if (_Roles[roleTemp] == null) _Roles.Add(roleTemp, string.Empty);
        _IsRoleListCached = true;
        _CachedListChanged = true;
      }
      if (_Roles[role] != null) return true;
      return base.IsInRole(role);
    }

    public void SetDirty() {
      _IsRoleListCached = false;
      _CachedListChanged = true;
    }

    // Runtime serialization keeps 4.8's member names. ClaimsPrincipal's own serialization is not supported on .NET 10, so
    // only RolePrincipal's fields are written (4.8's role-cookie mode did the same).
    protected RolePrincipal(SerializationInfo info, StreamingContext context) {
      _Version = info.GetInt32("_Version");
      _ExpireDate = info.GetDateTime("_ExpireDate");
      _IssueDate = info.GetDateTime("_IssueDate");
      try { _Identity = info.GetValue("_Identity", typeof(IIdentity)) as IIdentity; } catch { }
      _ProviderName = info.GetString("_ProviderName");
      _Username = info.GetString("_Username");
      _IsRoleListCached = info.GetBoolean("_IsRoleListCached");
      _Roles = new HybridDictionary(true);
      string allRoles = info.GetString("_AllRoles");
      if (!string.IsNullOrEmpty(allRoles))
        foreach (string role in allRoles.Split(','))
          if (_Roles[role] == null) _Roles.Add(role, string.Empty);
      AddIdentityAttachingRoles(_Identity ?? new GenericIdentity(_Username ?? string.Empty));
    }

    void ISerializable.GetObjectData(SerializationInfo info, StreamingContext context) => GetObjectData(info, context);

    protected override void GetObjectData(SerializationInfo info, StreamingContext context) {
      info.AddValue("_Version", _Version);
      info.AddValue("_ExpireDate", _ExpireDate);
      info.AddValue("_IssueDate", _IssueDate);
      try { info.AddValue("_Identity", _Identity); } catch { }
      info.AddValue("_ProviderName", _ProviderName);
      info.AddValue("_Username", _Identity == null ? _Username : _Identity.Name);
      info.AddValue("_IsRoleListCached", _IsRoleListCached);
      info.AddValue("_AllRoles", _Roles.Count > 0 ? string.Join(",", EnumerateRoleKeys()) : string.Empty);
    }

    IEnumerable<string> EnumerateRoleKeys() { foreach (string r in _Roles.Keys) yield return r; }

    int _Version;
    DateTime _ExpireDate;
    DateTime _IssueDate;
    IIdentity _Identity;
    string _ProviderName;
    string _Username;
    bool _IsRoleListCached;
    bool _CachedListChanged;
    [NonSerialized] HybridDictionary _Roles;
    [NonSerialized] bool _GetRolesCalled;
  }

  public delegate void RoleManagerEventHandler(object sender, RoleManagerEventArgs e);

  public sealed class RoleManagerEventArgs : EventArgs {
    public RoleManagerEventArgs(HttpContext context) { Context = context; }
    public bool RolesPopulated { get; set; }
    public HttpContext Context { get; }
  }

  // 4.8's RoleManagerModule: on PostAuthenticateRequest wraps context.User in a RolePrincipal (from the role cookie when
  // cacheRolesInCookie is on), after giving GetRoles handlers the chance to set the principal; on EndRequest writes the cookie back.
  public sealed class RoleManagerModule : IHttpModule {
    const int MAX_COOKIE_LENGTH = 4096;
    RoleManagerEventHandler _eventHandler;

    public RoleManagerModule() { }

    public event RoleManagerEventHandler GetRoles {
      add => _eventHandler += value;
      remove => _eventHandler -= value;
    }

    public void Dispose() { }

    public void Init(HttpApplication app) {
      if (Roles.Enabled) {
        app.PostAuthenticateRequest += OnEnter;
        app.EndRequest += OnLeave;
      }
    }

    void OnEnter(object source, EventArgs eventArgs) {
      if (!Roles.Enabled) return;
      var app = (HttpApplication)source;
      HttpContext context = app.Context;
      if (_eventHandler != null) {
        var e = new RoleManagerEventArgs(context);
        _eventHandler(this, e);
        if (e.RolesPopulated) return;
      }
      // 4.8's DefaultAuthenticationModule guarantees a principal; ASP.NET Core gives an anonymous one, but be safe.
      if (context.User?.Identity == null) context.User = new GenericPrincipal(new GenericIdentity(string.Empty), new string[0]);

      if (Roles.CacheRolesInCookie) {
        if (context.User.Identity.IsAuthenticated && (!Roles.CookieRequireSSL || context.Request.IsSecureConnection)) {
          try {
            HttpCookie cookie = context.Request.Cookies[Roles.CookieName];
            if (cookie != null) {
              string cookieValue = cookie.Value;
              if (cookieValue != null && cookieValue.Length > MAX_COOKIE_LENGTH) {
                Roles.DeleteCookie();
              }
              else {
                if (!string.IsNullOrEmpty(Roles.CookiePath) && Roles.CookiePath != "/") cookie.Path = Roles.CookiePath;
                cookie.Domain = Roles.Domain;
                context.User = new RolePrincipal(context.User.Identity, cookieValue ?? string.Empty);
              }
            }
          }
          catch { }
        }
        else if (context.Request.Cookies[Roles.CookieName] != null) {
          Roles.DeleteCookie();
        }
      }

      if (context.User is not RolePrincipal) context.User = new RolePrincipal(context.User.Identity);
      Thread.CurrentPrincipal = context.User;
    }

    void OnLeave(object source, EventArgs eventArgs) {
      var app = (HttpApplication)source;
      HttpContext context = app.Context;
      if (!Roles.Enabled || !Roles.CacheRolesInCookie || context.Response.HeadersWritten) return;
      if (context.User is not RolePrincipal rp || !rp.Identity.IsAuthenticated) return;
      if (Roles.CookieRequireSSL && !context.Request.IsSecureConnection) {
        if (context.Request.Cookies[Roles.CookieName] != null) Roles.DeleteCookie();
        return;
      }
      if (rp.CachedListChanged) {
        string s = rp.ToEncryptedTicket();
        if (string.IsNullOrEmpty(s) || s.Length > MAX_COOKIE_LENGTH) {
          Roles.DeleteCookie();
        }
        else {
          var cookie = new HttpCookie(Roles.CookieName, s) { HttpOnly = true, Path = Roles.CookiePath, Secure = Roles.CookieRequireSSL };
          if (Roles.Domain != null) cookie.Domain = Roles.Domain;
          if (Roles.CreatePersistentCookie) cookie.Expires = rp.ExpireDate;
          context.Response.Cookies.Add(cookie);
        }
      }
    }
  }
}
