// 4.8's AnonymousIdentificationModule, ported from reference source: on PostAuthenticateRequest it reads the anonymous-id cookie
// (<anonymousIdentification cookieName=".ASPXANONYMOUS">), or for an anonymous user raises Creating and makes a new id (a GUID by
// default), sets Request.AnonymousID and issues or renews the cookie. The cookie payload keeps 4.8's layout (expiry as file time,
// id length, UTF-8 id) and is protected with MachineKey. Cookieless ids in the URL are not offered: every browser takes cookies,
// so cookieless="UseUri" and the device-profile modes use the cookie too.
#nullable disable
using System.Globalization;
using System.Text;
using System.Web.Configuration;

namespace System.Web.Security {
  public delegate void AnonymousIdentificationEventHandler(object sender, AnonymousIdentificationEventArgs e);

  public sealed class AnonymousIdentificationEventArgs : EventArgs {
    public AnonymousIdentificationEventArgs(HttpContext context) { Context = context; }
    public string AnonymousID { get; set; }
    public HttpContext Context { get; }
  }

  public sealed class AnonymousIdentificationModule : IHttpModule {
    const int MAX_ENCODED_COOKIE_STRING = 512;
    const int MAX_ID_LENGTH = 128;
    const string TicketPurpose = "AnonymousIdentificationModule.Ticket";

    public AnonymousIdentificationModule() { }

    AnonymousIdentificationEventHandler _CreateNewIdEventHandler;

    public event AnonymousIdentificationEventHandler Creating {
      add => _CreateNewIdEventHandler += value;
      remove => _CreateNewIdEventHandler -= value;
    }

    public static void ClearAnonymousIdentifier() {
      if (!s_Initialized) Initialize();
      HttpContext context = HttpContext.Current;
      if (context == null) return;
      if (!s_Enabled || !IsAuthenticated(context)) throw new NotSupportedException(MembershipSR.Anonymous_ClearAnonymousIdentifierNotSupported);
      var cookie = new HttpCookie(s_CookieName, string.Empty) { HttpOnly = true, Path = s_CookiePath, Secure = s_RequireSSL, Expires = new DateTime(1999, 10, 12) };
      if (s_Domain != null) cookie.Domain = s_Domain;
      context.Response.Cookies.Remove(s_CookieName);
      context.Response.Cookies.Add(cookie);
    }

    public void Dispose() { }

    public void Init(HttpApplication app) {
      if (!s_Initialized) Initialize();
      if (s_Enabled) app.PostAuthenticateRequest += OnEnter;
    }

    // 4.8's Request.IsAuthenticated is context.User?.Identity.IsAuthenticated; read the System.Web user, which the
    // authentication modules set.
    static bool IsAuthenticated(HttpContext context) => context.User?.Identity?.IsAuthenticated == true;

    void OnEnter(object source, EventArgs eventArgs) {
      if (!s_Initialized) Initialize();
      if (!s_Enabled) return;

      var app = (HttpApplication)source;
      HttpContext context = app.Context;
      HttpCookie cookie;
      bool createCookie = false;
      string encValue = null;
      bool isAuthenticated = IsAuthenticated(context);

      // Secure cookie over a non-SSL connection: clear it and stop.
      if (s_RequireSSL && !context.Request.IsSecureConnection) {
        cookie = context.Request.Cookies[s_CookieName];
        if (cookie != null) {
          cookie = new HttpCookie(s_CookieName, string.Empty) { HttpOnly = true, Path = s_CookiePath, Secure = s_RequireSSL, Expires = new DateTime(1999, 10, 12) };
          if (s_Domain != null) cookie.Domain = s_Domain;
          context.Response.Cookies.Add(cookie);
        }
        return;
      }

      cookie = context.Request.Cookies[s_CookieName];
      if (cookie != null) {
        encValue = cookie.Value;
        cookie.Path = s_CookiePath;
        if (s_Domain != null) cookie.Domain = s_Domain;
      }

      AnonymousIdData decodedValue = GetDecodedValue(encValue);
      if (decodedValue != null && decodedValue.AnonymousId != null) context.Request.AnonymousID = decodedValue.AnonymousId;
      if (isAuthenticated) return;

      if (context.Request.AnonymousID == null) {
        if (_CreateNewIdEventHandler != null) {
          var e = new AnonymousIdentificationEventArgs(context);
          _CreateNewIdEventHandler(this, e);
          context.Request.AnonymousID = e.AnonymousID;
        }
        if (string.IsNullOrEmpty(context.Request.AnonymousID)) context.Request.AnonymousID = Guid.NewGuid().ToString("D", CultureInfo.InvariantCulture);
        else if (context.Request.AnonymousID.Length > MAX_ID_LENGTH) throw new HttpException(MembershipSR.Anonymous_id_too_long);
        createCookie = true;
      }

      DateTime dtNow = DateTime.UtcNow;
      if (!createCookie && s_SlidingExpiration) {
        if (decodedValue == null || decodedValue.ExpireDate < dtNow) {
          createCookie = true;
        }
        else {
          double secondsLeft = (decodedValue.ExpireDate - dtNow).TotalSeconds;
          if (secondsLeft < (double)((s_CookieTimeout * 60) / 2)) createCookie = true;
        }
      }

      if (createCookie) {
        DateTime dtExpireTime = dtNow.AddMinutes(s_CookieTimeout);
        encValue = GetEncodedValue(new AnonymousIdData(context.Request.AnonymousID, dtExpireTime));
        if (encValue.Length > MAX_ENCODED_COOKIE_STRING) throw new HttpException(MembershipSR.Anonymous_id_too_long_2);
        cookie = new HttpCookie(s_CookieName, encValue) { HttpOnly = true, Expires = dtExpireTime, Path = s_CookiePath, Secure = s_RequireSSL };
        if (s_Domain != null) cookie.Domain = s_Domain;
        context.Response.Cookies.Add(cookie);
      }
    }

    public static bool Enabled {
      get {
        if (!s_Initialized) Initialize();
        return s_Enabled;
      }
    }

    static bool s_Initialized;
    static bool s_Enabled;
    static string s_CookieName = ".ASPXANONYMOUS";
    static string s_CookiePath = "/";
    static int s_CookieTimeout = 100000;
    static bool s_RequireSSL;
    static string s_Domain;
    static bool s_SlidingExpiration = true;
    static readonly object s_InitLock = new();
    static CookieProtection s_Protection = CookieProtection.None;

    static void Initialize() {
      if (s_Initialized) return;
      lock (s_InitLock) {
        if (s_Initialized) return;
        AnonymousIdentificationSection settings = AnonymousIdentificationSection.GetAppSection();
        s_Enabled = settings.Enabled;
        s_CookieName = settings.CookieName;
        s_CookiePath = settings.CookiePath;
        s_CookieTimeout = (int)Math.Min(settings.CookieTimeout.TotalMinutes, int.MaxValue);
        s_RequireSSL = settings.CookieRequireSSL;
        s_SlidingExpiration = settings.CookieSlidingExpiration;
        s_Protection = settings.CookieProtection;
        s_Domain = settings.Domain;
        if (s_CookieTimeout < 1) s_CookieTimeout = 1;
        if (s_CookieTimeout > 60 * 24 * 365 * 2) s_CookieTimeout = 60 * 24 * 365 * 2; // 2 years
        s_Initialized = true;
      }
    }

    // Lets a host or a test start over after changing the configuration.
    internal static void Reset() { lock (s_InitLock) s_Initialized = false; }

    static string GetEncodedValue(AnonymousIdData data) {
      if (data == null) return null;
      byte[] bufId = Encoding.UTF8.GetBytes(data.AnonymousId);
      byte[] bufIdLen = BitConverter.GetBytes(bufId.Length);
      byte[] bufDate = BitConverter.GetBytes(data.ExpireDate.ToFileTimeUtc());
      byte[] buffer = new byte[12 + bufId.Length];
      Buffer.BlockCopy(bufDate, 0, buffer, 0, 8);
      Buffer.BlockCopy(bufIdLen, 0, buffer, 8, 4);
      Buffer.BlockCopy(bufId, 0, buffer, 12, bufId.Length);
      return CookieProtectionHelper.Encode(s_Protection, buffer, TicketPurpose);
    }

    static AnonymousIdData GetDecodedValue(string data) {
      if (data == null || data.Length < 1 || data.Length > MAX_ENCODED_COOKIE_STRING) return null;
      try {
        byte[] bBlob = CookieProtectionHelper.Decode(s_Protection, data, TicketPurpose);
        if (bBlob == null || bBlob.Length < 13) return null;
        DateTime expireDate = DateTime.FromFileTimeUtc(BitConverter.ToInt64(bBlob, 0));
        if (expireDate < DateTime.UtcNow) return null;
        int len = BitConverter.ToInt32(bBlob, 8);
        if (len < 0 || len > bBlob.Length - 12) return null;
        string id = Encoding.UTF8.GetString(bBlob, 12, len);
        if (id.Length > MAX_ID_LENGTH) return null;
        return new AnonymousIdData(id, expireDate);
      }
      catch { }
      return null;
    }

    sealed class AnonymousIdData {
      internal AnonymousIdData(string id, DateTime dt) {
        ExpireDate = dt;
        AnonymousId = dt > DateTime.UtcNow ? id : null; // Ignore expired data
      }
      internal readonly string AnonymousId;
      internal readonly DateTime ExpireDate;
    }
  }
}
