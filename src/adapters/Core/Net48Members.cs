// Smaller System.Web 4.8 members the member-level contract diff found missing: HttpCookie, HttpCookieCollection,
// HttpException, MachineKey, CacheDependency and HostingEnvironment.
#nullable disable
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Threading;
using Microsoft.Net.Http.Headers;

namespace System.Web
{
    public sealed partial class HttpCookie
    {
        // 4.8: parses one Set-Cookie header value (cookie-pair then attributes, RFC 6265).
        public static bool TryParse(string input, out HttpCookie result)
        {
            result = null;
            if (string.IsNullOrEmpty(input) || !SetCookieHeaderValue.TryParse(input, out var header) || string.IsNullOrEmpty(header.Name.Value))
            {
                return false;
            }

            var cookie = new HttpCookie(header.Name.Value, Uri.UnescapeDataString(header.Value.Value ?? string.Empty))
            {
                HttpOnly = header.HttpOnly,
                Secure = header.Secure,
            };
            if (header.Domain.HasValue) cookie.Domain = header.Domain.Value;
            if (header.Path.HasValue) cookie.Path = header.Path.Value;
            if (header.Expires is { } expires) cookie.Expires = expires.UtcDateTime;
            else if (header.MaxAge is { } maxAge) cookie.Expires = DateTime.UtcNow.Add(maxAge);
            if (header.SameSite != Microsoft.Net.Http.Headers.SameSiteMode.Unspecified) cookie.SameSite = (SameSiteMode)header.SameSite;
            result = cookie;
            return true;
        }
    }

    public sealed partial class HttpCookieCollection
    {
        public void CopyTo(Array dest, int index)
        {
            ArgumentNullException.ThrowIfNull(dest);
            for (var i = 0; i < Count; i++)
            {
                dest.SetValue(Get(i), index + i);
            }
        }
    }

    public partial class HttpException
    {
        private int _webEventCode;

        public HttpException(string message, int hr) : base(message)
        {
            HResult = hr;
        }

        public HttpException(int httpCode, string message, int hr) : base(message)
        {
            HResult = hr;
            _httpStatusCode = httpCode;
        }

        [Obsolete("Formatter-based serialization is obsolete.")]
        protected HttpException(SerializationInfo info, StreamingContext context) : base(message: info?.GetString("Message"))
        {
            _httpStatusCode = info?.GetInt32("_httpCode") ?? 0;
        }

        [Obsolete("Formatter-based serialization is obsolete.")]
        public override void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            base.GetObjectData(info, context);
            info.AddValue("_httpCode", _httpStatusCode);
        }

        public static HttpException CreateFromLastError(string message) => new(message, Marshal.GetHRForLastWin32Error());

        // System.Web renders the error page (the "yellow screen") through this hook when it is loaded.
        internal static Func<HttpException, string> HtmlErrorMessageFormatter;

        public string GetHtmlErrorMessage() => HtmlErrorMessageFormatter?.Invoke(this);

        public int WebEventCode
        {
            get => _webEventCode;
            internal set => _webEventCode = value;
        }
    }
}

namespace System.Web.Security
{
    public enum MachineKeyProtection
    {
        All,
        Encryption,
        Validation,
    }

    public static partial class MachineKey
    {
        private const string EncodePurpose = "System.Web.Security.MachineKey.Encode";

        // 4.0's Encode/Decode: hex text. Here the bytes are protected with the same keys as Protect/Unprotect.
        [Obsolete("This method is obsolete and is only provided for compatibility with existing code. It is recommended that new code use the Protect and Unprotect methods instead.")]
        public static string Encode(byte[] data, MachineKeyProtection protectionOption)
        {
            ArgumentNullException.ThrowIfNull(data);
            return Convert.ToHexString(Protect(data, EncodePurpose, protectionOption.ToString()));
        }

        [Obsolete("This method is obsolete and is only provided for compatibility with existing code. It is recommended that new code use the Protect and Unprotect methods instead.")]
        public static byte[] Decode(string encodedData, MachineKeyProtection protectionOption)
        {
            ArgumentNullException.ThrowIfNull(encodedData);
            if (encodedData.Length % 2 != 0) throw new ArgumentException(null, nameof(encodedData));
            try
            {
                return Unprotect(Convert.FromHexString(encodedData), EncodePurpose, protectionOption.ToString());
            }
            catch (Exception ex) when (ex is not ArgumentException)
            {
                throw new HttpException("Unable to validate data.", ex);
            }
        }
    }
}

namespace System.Web.Caching
{
    public partial class CacheDependency
    {
        // 4.8 internals that became public for derived dependencies.
        public void ItemRemoved() { }

        public void KeepDependenciesAlive() { }

        private int _owned;

        public bool TakeOwnership() => Interlocked.Exchange(ref _owned, 1) == 0;
    }
}

namespace System.Web.Hosting
{
    public sealed partial class HostingEnvironment
    {
        // Impersonation is a Windows identity feature of IIS; on .NET 10 the process identity is used throughout,
        // so these return a no-op scope, which is what 4.8 does when impersonation is off.
        public static IDisposable Impersonate() => NoOp.Instance;

        public static IDisposable Impersonate(IntPtr token) => NoOp.Instance;

        public static IDisposable Impersonate(IntPtr userToken, string virtualPath) => NoOp.Instance;

        // 4.8: applies <globalization culture uiCulture> for code that runs outside a request.
        public static IDisposable SetCultures() => SetCultures(null);

        public static IDisposable SetCultures(string virtualPath)
        {
            var culture = Thread.CurrentThread.CurrentCulture;
            var uiCulture = Thread.CurrentThread.CurrentUICulture;
            return new Restore(culture, uiCulture);
        }

        private sealed class NoOp : IDisposable
        {
            public static readonly NoOp Instance = new();

            public void Dispose() { }
        }

        private sealed class Restore(CultureInfo culture, CultureInfo uiCulture) : IDisposable
        {
            public void Dispose()
            {
                Thread.CurrentThread.CurrentCulture = culture;
                Thread.CurrentThread.CurrentUICulture = uiCulture;
            }
        }
    }
}
