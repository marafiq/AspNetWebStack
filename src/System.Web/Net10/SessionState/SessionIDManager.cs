// 4.8's ISessionIDManager and SessionIDManager (reference source State/SessionIDManager.cs): the session ID cookie (name from
// <sessionState cookieName>, default ASP.NET_SessionId, Path=/, HttpOnly, SameSite from cookieSameSite) and 4.8's 24-character
// IDs (120 random bits in a 32-character alphabet), so IDs and cookies from a 4.8 site are accepted unchanged.
// Cookieless session state (cookieless="UseUri") is not supported: Initialize throws. AutoDetect and UseDeviceProfile use cookies,
// as 4.8 does for every browser that supports them.
using System.Globalization;
using System.Security.Cryptography;

namespace System.Web.SessionState {
  public interface ISessionIDManager {
    bool InitializeRequest(HttpContext context, bool suppressAutoDetectRedirect, out bool supportSessionIDReissue);

    string GetSessionID(HttpContext context);

    string CreateSessionID(HttpContext context);

    void SaveSessionID(HttpContext context, string id, out bool redirected, out bool cookieAdded);

    void RemoveSessionID(HttpContext context);

    bool Validate(string id);

    void Initialize();
  }

  public class SessionIDManager : ISessionIDManager {
    internal const string ASP_SESSIONID_MANAGER_INITIALIZEREQUEST_CALLED_KEY = "AspSessionIDManagerInitializeRequestCalled";
    internal const HttpCookieMode COOKIEMODE_DEFAULT = HttpCookieMode.UseCookies;
    internal const string SESSION_COOKIE_DEFAULT = "ASP.NET_SessionId";
    internal const int SESSION_ID_LENGTH_LIMIT = 80;

    static readonly object s_lock = new object();
    static SessionStateConfig s_config;
    bool _isInherited;

    public SessionIDManager() { }

    public static int SessionIDMaxLength => SESSION_ID_LENGTH_LIMIT;

    static SessionStateConfig Config => s_config ?? throw new HttpException(SessionStateMessages.SessionIDManager_uninit);

    public void Initialize() {
      if (s_config == null) {
        lock (s_lock) {
          if (s_config == null) {
            var config = SessionStateConfig.Current;
            if (config.Cookieless == HttpCookieMode.UseUri) throw new NotSupportedException(SessionStateMessages.Cookieless_not_supported);
            s_config = config;
          }
        }
      }
      _isInherited = GetType() != typeof(SessionIDManager);
    }

    static HttpCookie CreateSessionCookie(string id) => new HttpCookie(Config.CookieName, id) {
      Path = "/",
      SameSite = Config.CookieSameSite,
      HttpOnly = true,
    };

    internal static bool CheckIdLength(string id, bool throwOnFail) {
      if (id.Length > SESSION_ID_LENGTH_LIMIT) {
        if (throwOnFail)
          throw new HttpException(string.Format(CultureInfo.CurrentCulture, SessionStateMessages.Session_id_too_long, SESSION_ID_LENGTH_LIMIT.ToString(CultureInfo.InvariantCulture), id));
        return false;
      }
      return true;
    }

    bool ValidateInternal(string id, bool throwOnIdCheck) => CheckIdLength(id, throwOnIdCheck) && Validate(id);

    public virtual bool Validate(string id) => SessionId.IsLegit(id);

    // The built-in manager's IDs need no encoding; a derived one may create any ID, so it is URL-encoded, as in 4.8.
    public virtual string Encode(string id) => _isInherited ? HttpUtility.UrlEncode(id) : id;

    public virtual string Decode(string id) => _isInherited ? HttpUtility.UrlDecode(id) : id.ToLower(CultureInfo.InvariantCulture);

    void CheckInitializeRequestCalled(HttpContext context) {
      if (context.Items[ASP_SESSIONID_MANAGER_INITIALIZEREQUEST_CALLED_KEY] == null)
        throw new HttpException(SessionStateMessages.SessionIDManager_InitializeRequest_not_called);
    }

    public bool InitializeRequest(HttpContext context, bool suppressAutoDetectRedirect, out bool supportSessionIDReissue) {
      // Cookies only, so the ID is never reissued in the URL and the request is never redirected.
      context.Items[ASP_SESSIONID_MANAGER_INITIALIZEREQUEST_CALLED_KEY] = true;
      _ = Config;
      supportSessionIDReissue = false;
      return false;
    }

    public string GetSessionID(HttpContext context) {
      CheckInitializeRequestCalled(context);
      string s = null;
      var cookie = context.Request.Cookies[Config.CookieName];
      if (cookie != null && cookie.Value != null) {
        s = Decode(cookie.Value);
        if (s != null && !ValidateInternal(s, false)) s = null;
      }
      return s;
    }

    public virtual string CreateSessionID(HttpContext context) => SessionId.Create();

    public void SaveSessionID(HttpContext context, string id, out bool redirected, out bool cookieAdded) {
      redirected = false;
      cookieAdded = false;
      CheckInitializeRequestCalled(context);
      if (context.Response.HeadersWritten) throw new HttpException(SessionStateMessages.Cant_save_session_id_because_response_was_flushed);
      if (!ValidateInternal(id, true)) throw new HttpException(string.Format(CultureInfo.CurrentCulture, SessionStateMessages.Cant_save_session_id_because_id_is_invalid, id));
      context.Response.Cookies.Add(CreateSessionCookie(Encode(id)));
      cookieAdded = true;
    }

    public void RemoveSessionID(HttpContext context) => context.Response.Cookies.Remove(Config.CookieName);
  }

  // 4.8's SessionId: 120 random bits as 24 characters of a URL-safe 32-character alphabet.
  internal static class SessionId {
    internal const int ID_LENGTH_BYTES = 15;
    internal const int ID_LENGTH_CHARS = 24;
    static readonly char[] s_encoding = "abcdefghijklmnopqrstuvwxyz012345".ToCharArray();
    static readonly bool[] s_legalchars = new bool[128];

    static SessionId() {
      foreach (var ch in s_encoding) s_legalchars[ch] = true;
    }

    internal static bool IsLegit(string s) {
      if (s == null || s.Length != ID_LENGTH_CHARS) return false;
      foreach (var ch in s) {
        if (ch >= s_legalchars.Length || !s_legalchars[ch]) return false;
      }
      return true;
    }

    static string Encode(byte[] buffer) {
      var chars = new char[ID_LENGTH_CHARS];
      int j = 0;
      for (int i = 0; i < ID_LENGTH_BYTES; i += 5) {
        int n = buffer[i] | (buffer[i + 1] << 8) | (buffer[i + 2] << 16) | (buffer[i + 3] << 24);
        chars[j++] = s_encoding[n & 0x1F];
        chars[j++] = s_encoding[(n >> 5) & 0x1F];
        chars[j++] = s_encoding[(n >> 10) & 0x1F];
        chars[j++] = s_encoding[(n >> 15) & 0x1F];
        chars[j++] = s_encoding[(n >> 20) & 0x1F];
        chars[j++] = s_encoding[(n >> 25) & 0x1F];
        n = ((n >> 30) & 0x03) | (buffer[i + 4] << 2);
        chars[j++] = s_encoding[n & 0x1F];
        chars[j++] = s_encoding[(n >> 5) & 0x1F];
      }
      return new string(chars);
    }

    internal static string Create() {
      var buffer = new byte[ID_LENGTH_BYTES];
      RandomNumberGenerator.Fill(buffer);
      return Encode(buffer);
    }
  }
}
