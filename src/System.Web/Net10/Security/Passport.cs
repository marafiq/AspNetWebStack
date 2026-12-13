// 4.8's Passport authentication types (System.Web/Security/Passport*.cs), ported from reference source for their public API.
// Microsoft retired the Passport service (superseded by Live ID, then Microsoft accounts); 4.8 itself needed the native
// Passport SDK (PassportManager, through webengine's Passport* exports) and failed without it. On .NET 10:
// - PassportIdentity is an unauthenticated identity (Name "", IsAuthenticated false, AuthenticationType "Passport"); every
//   member that called the Passport SDK throws PlatformNotSupportedException. 4.8's constructor read the request's
//   Passport tickets through the SDK and threw when it was not installed; here it does not throw, so that the identity
//   can still be wrapped (PassportPrincipal) and disposed.
// - PassportPrincipal is 4.8's GenericPrincipal subclass, unchanged.
// - PassportAuthenticationModule is not registered (4.8's root web.config registered it as "PassportAuthentication"; it acts
//   only under <authentication mode="Passport">). <authentication mode="Passport"> itself is a configuration error on
//   .NET 10 (FormsAuthentication.Initialize, as 4.8's AuthenticationSection.ValidateAuthenticationMode did), so a module
//   added by hand fails with that error under mode="Passport" and does nothing under any other mode.
#nullable disable
using System.Security.Principal;
using System.Web.Configuration;

namespace System.Web.Security {
  [Obsolete("This type is obsolete. The Passport authentication product is no longer supported and has been superseded by Live ID.")]
  public sealed class PassportPrincipal : GenericPrincipal {
    public PassportPrincipal(PassportIdentity identity, string[] roles) : base(identity, roles) { }
  }

  [Obsolete("This type is obsolete. The Passport authentication product is no longer supported and has been superseded by Live ID.")]
  public sealed class PassportAuthenticationEventArgs : EventArgs {
    private IPrincipal _User;
    private HttpContext _Context;
    private PassportIdentity _Identity;

    // 4.8 demanded SecurityPermission(ControlPrincipal) on the setter; there is no CAS on .NET 10.
    public IPrincipal User {
      get { return _User; }
      set { _User = value; }
    }

    public HttpContext Context { get { return _Context; } }

    public PassportIdentity Identity { get { return _Identity; } }

    public PassportAuthenticationEventArgs(PassportIdentity identity, HttpContext context) {
      _Identity = identity;
      _Context = context;
    }
  }

  [Obsolete("This type is obsolete. The Passport authentication product is no longer supported and has been superseded by Live ID.")]
  public delegate void PassportAuthenticationEventHandler(object sender, PassportAuthenticationEventArgs e);

  [Obsolete("This type is obsolete. The Passport authentication product is no longer supported and has been superseded by Live ID.")]
  public sealed class PassportAuthenticationModule : IHttpModule {
    private PassportAuthenticationEventHandler _eventHandler;

    public PassportAuthenticationModule() { }

    // This is a global.asax event that must be named PassportAuthenticate_OnAuthenticate event. It is never raised on
    // .NET 10: it fired only under <authentication mode="Passport">, which is a configuration error here.
    public event PassportAuthenticationEventHandler Authenticate {
      add { _eventHandler += value; }
      remove { _eventHandler -= value; }
    }

    public void Dispose() { }

    public void Init(HttpApplication app) {
      app.AuthenticateRequest += new EventHandler(this.OnEnter);
      // 4.8 also hooked EndRequest to turn a 401 into the Passport sign-in page or a redirect to <passport redirectUrl>;
      // that ran only under mode="Passport" and needed the SDK's LogoTag2.
    }

    private void OnEnter(object source, EventArgs eventArgs) {
      // FormsAuthentication.Mode reads <authentication mode> and throws the configuration error for mode="Passport"
      // (4.8: AuthenticationConfig.Mode, through AuthenticationSection.ValidateAuthenticationMode). For any other mode
      // 4.8's module did nothing, and neither does this one. 4.8's Passport path (a PassportIdentity from the request's
      // tickets, the Authenticate event, a PassportPrincipal by default, the login-page authorization skip) is dropped.
      if (FormsAuthentication.Mode != AuthenticationMode.Passport) return;
      throw new PlatformNotSupportedException(PassportSR.Passport_not_supported);
    }
  }

  [Obsolete("This type is obsolete. The Passport authentication product is no longer supported and has been superseded by Live ID.")]
  public sealed class PassportIdentity : IIdentity, IDisposable {
    private string _Name;
    private bool _Authenticated;

    // 4.8 created the Passport SDK's ticket object from the request (MSPAuth/MSPProf cookies, t/p query string or the raw
    // request) and wrote the SDK's response headers. There is no SDK: the identity is unauthenticated.
    public PassportIdentity() {
      _Authenticated = false;
      _Name = string.Empty;
    }

    // 4.8 released the SDK's ticket object here; there is none.
    ~PassportIdentity() { }

    // The name of the identity: the Passport user's PUID. Empty for the unauthenticated identity.
    public string Name { get { return _Name; } }

    public string AuthenticationType { get { return "Passport"; } }

    public bool IsAuthenticated { get { return _Authenticated; } }

    public string this[string strProfileName] { get { throw PassportSR.NotSupported(); } }

    public bool GetIsAuthenticated(int iTimeWindow, bool bForceLogin, bool bCheckSecure) => throw PassportSR.NotSupported();

    public bool GetIsAuthenticated(int iTimeWindow, int iForceLogin, int iCheckSecure) => throw PassportSR.NotSupported();

    public object GetProfileObject(string strProfileName) => throw PassportSR.NotSupported();

    public int Error { get { throw PassportSR.NotSupported(); } }

    public bool GetFromNetworkServer { get { throw PassportSR.NotSupported(); } }

    public string GetDomainFromMemberName(string strMemberName) => throw PassportSR.NotSupported();

    public bool HasProfile(string strProfile) => throw PassportSR.NotSupported();

    public bool HasFlag(int iFlagMask) => throw PassportSR.NotSupported();

    public bool HaveConsent(bool bNeedFullConsent, bool bNeedBirthdate) => throw PassportSR.NotSupported();

    public object GetOption(string strOpt) => throw PassportSR.NotSupported();

    public void SetOption(string strOpt, object vOpt) => throw PassportSR.NotSupported();

    public string LogoutURL() => throw PassportSR.NotSupported();

    public string LogoutURL(string szReturnURL, string szCOBrandArgs, int iLangID, string strDomain, int iUseSecureAuth) => throw PassportSR.NotSupported();

    public bool HasSavedPassword { get { throw PassportSR.NotSupported(); } }

    public bool HasTicket { get { throw PassportSR.NotSupported(); } }

    public int TicketAge { get { throw PassportSR.NotSupported(); } }

    public int TimeSinceSignIn { get { throw PassportSR.NotSupported(); } }

    public string LogoTag() => throw PassportSR.NotSupported();

    public string LogoTag(string strReturnUrl) => throw PassportSR.NotSupported();

    public string LogoTag2() => throw PassportSR.NotSupported();

    public string LogoTag2(string strReturnUrl) => throw PassportSR.NotSupported();

    public string LogoTag(string strReturnUrl, int iTimeWindow, bool fForceLogin, string strCoBrandedArgs, int iLangID, bool fSecure,
                          string strNameSpace, int iKPP, bool bUseSecureAuth) => throw PassportSR.NotSupported();

    public string LogoTag(string strReturnUrl, int iTimeWindow, int iForceLogin, string strCoBrandedArgs, int iLangID, int iSecure,
                          string strNameSpace, int iKPP, int iUseSecureAuth) => throw PassportSR.NotSupported();

    public string LogoTag2(string strReturnUrl, int iTimeWindow, bool fForceLogin, string strCoBrandedArgs, int iLangID, bool fSecure,
                           string strNameSpace, int iKPP, bool bUseSecureAuth) => throw PassportSR.NotSupported();

    public string LogoTag2(string strReturnUrl, int iTimeWindow, int iForceLogin, string strCoBrandedArgs, int iLangID, int iSecure,
                           string strNameSpace, int iKPP, int iUseSecureAuth) => throw PassportSR.NotSupported();

    public string AuthUrl() => throw PassportSR.NotSupported();

    public string AuthUrl(string strReturnUrl) => throw PassportSR.NotSupported();

    public string AuthUrl2() => throw PassportSR.NotSupported();

    public string AuthUrl2(string strReturnUrl) => throw PassportSR.NotSupported();

    public string AuthUrl(string strReturnUrl, int iTimeWindow, bool fForceLogin, string strCoBrandedArgs, int iLangID, string strNameSpace,
                          int iKPP, bool bUseSecureAuth) => throw PassportSR.NotSupported();

    public string AuthUrl2(string strReturnUrl, int iTimeWindow, bool fForceLogin, string strCoBrandedArgs, int iLangID, string strNameSpace,
                           int iKPP, bool bUseSecureAuth) => throw PassportSR.NotSupported();

    public string AuthUrl(string strReturnUrl, int iTimeWindow, int iForceLogin, string strCoBrandedArgs, int iLangID, string strNameSpace,
                          int iKPP, int iUseSecureAuth) => throw PassportSR.NotSupported();

    public string AuthUrl2(string strReturnUrl, int iTimeWindow, int iForceLogin, string strCoBrandedArgs, int iLangID, string strNameSpace,
                           int iKPP, int iUseSecureAuth) => throw PassportSR.NotSupported();

    public int LoginUser(string szRetURL, int iTimeWindow, bool fForceLogin, string szCOBrandArgs, int iLangID, string strNameSpace,
                         int iKPP, bool fUseSecureAuth, object oExtraParams) => throw PassportSR.NotSupported();

    public int LoginUser(string szRetURL, int iTimeWindow, int fForceLogin, string szCOBrandArgs, int iLangID, string strNameSpace,
                         int iKPP, int iUseSecureAuth, object oExtraParams) => throw PassportSR.NotSupported();

    public int LoginUser() => throw PassportSR.NotSupported();

    public int LoginUser(string strReturnUrl) => throw PassportSR.NotSupported();

    public string GetLoginChallenge() => throw PassportSR.NotSupported();

    public string GetLoginChallenge(string strReturnUrl) => throw PassportSR.NotSupported();

    public string GetLoginChallenge(string szRetURL, int iTimeWindow, int fForceLogin, string szCOBrandArgs, int iLangID, string strNameSpace,
                                    int iKPP, int iUseSecureAuth, object oExtraParams) => throw PassportSR.NotSupported();

    public string GetDomainAttribute(string strAttribute, int iLCID, string strDomain) => throw PassportSR.NotSupported();

    public object Ticket(string strAttribute) => throw PassportSR.NotSupported();

    public object GetCurrentConfig(string strAttribute) => throw PassportSR.NotSupported();

    public string HexPUID { get { throw PassportSR.NotSupported(); } }

    // 4.8 released the SDK's ticket object; there is none.
    void IDisposable.Dispose() {
      GC.SuppressFinalize(this);
    }

    // 4.8 cleared the Passport cookies (with the SDK's domains and paths) and wrote the sign-out GIF.
    public static void SignOut(string strSignOutDotGifFileName) => throw PassportSR.NotSupported();

    public static string Encrypt(string strData) => throw PassportSR.NotSupported();

    public static string Decrypt(string strData) => throw PassportSR.NotSupported();

    public static string Compress(string strData) => throw PassportSR.NotSupported();

    public static string Decompress(string strData) => throw PassportSR.NotSupported();

    public static int CryptPutHost(string strHost) => throw PassportSR.NotSupported();

    public static int CryptPutSite(string strSite) => throw PassportSR.NotSupported();

    public static bool CryptIsValid() => throw PassportSR.NotSupported();
  }

  internal static class PassportSR {
    internal const string Passport_not_supported =
      "Passport authentication (<authentication mode=\"Passport\">) is not supported on .NET 10: Microsoft retired the Passport service, " +
      "and the Passport SDK (PassportManager) it needs does not exist here. Set <authentication mode> to \"Forms\", \"Windows\" or \"None\".";
    internal const string Platform_not_supported =
      "Passport is not supported on .NET 10: Microsoft retired the Passport service, and the Passport SDK (PassportManager) that " +
      "PassportIdentity calls does not exist here.";
    internal static PlatformNotSupportedException NotSupported() => new PlatformNotSupportedException(Platform_not_supported);
  }
}
