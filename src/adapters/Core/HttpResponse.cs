// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Headers;
using Microsoft.AspNetCore.SystemWebAdapters;
using Microsoft.Extensions.Primitives;
using Microsoft.AspNetCore.SystemWebAdapters.Features;
using Microsoft.AspNetCore.SystemWebAdapters.Internal;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace System.Web
{
    [SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "_writer is registered to be disposed by the owning HttpContext")]
    public partial class HttpResponse
    {
        private const string NoContentTypeMessage = "No content type declared";

        private NameValueCollection? _headers;
        private ResponseHeaders? _typedHeaders;
        private TextWriter? _writer;
        private HttpCookieCollection? _cookies;
        private HttpCachePolicy? _cache;

        // System.Web 4.8 public constructor.
        public HttpResponse(TextWriter writer)
        {
            Response = new Microsoft.AspNetCore.Http.DefaultHttpContext().Response;
            _writer = writer;
            WriterOverride = writer;
        }

        internal TextWriter? WriterOverride { get; }

        internal HttpResponse(HttpResponseCore response)
        {
            Response = response;

            if (!response.HasStarted)
            {
                response.OnStarting(static state => { ((HttpResponse)state).ApplyContentType(); return Task.CompletedTask; }, this);
            }
        }

        private bool _customCharSet;

        private bool _contentTypeSetByCaller;

        // 4.8 (integrated mode) sends the handler's default text/html when the response has a body, and appends the charset when
        // it was set or the text writer encoded output with it: MVC views go out as "text/html; charset=utf-8", JSON as
        // "application/json; charset=utf-8".
        private void ApplyContentType()
        {
            if (Response.StatusCode == 204)
            {
                return;
            }

            var encodingUsed = _writer is HttpWriter w && w.ResponseEncodingUsed;
            var contentType = TypedHeaders.ContentType;
            if (contentType is not null && !_contentTypeSetByCaller)
            {
                // Set by something outside System.Web (the static file server, as IIS's static module on 4.8): left as is.
                return;
            }

            if (contentType is null)
            {
                if (!encodingUsed && !_customCharSet && Response.ContentLength is not > 0)
                {
                    return;
                }

                contentType = new("text/html");
            }

            if ((encodingUsed || _customCharSet) && !_charsetSuppressed && !contentType.Charset.HasValue)
            {
                contentType.Charset = ContentEncoding.WebName;
            }

            TypedHeaders.ContentType = contentType;
        }


        private bool _charsetSuppressed;

        internal HttpResponseCore Response { get; }

        internal ResponseHeaders TypedHeaders => _typedHeaders ??= new(Response.Headers);

        public int StatusCode
        {
            get => Response.StatusCode;
            set => Response.StatusCode = value;
        }

        public int SubStatusCode { get; set; }

        [AllowNull]
        public string StatusDescription
        {
            get => Response.HttpContext.Features.GetRequiredFeature<IHttpResponseFeature>().ReasonPhrase ?? ReasonPhrases.GetReasonPhrase(Response.StatusCode);
            set => Response.HttpContext.Features.GetRequiredFeature<IHttpResponseFeature>().ReasonPhrase = value;
        }

        public NameValueCollection Headers => _headers ??= Response.Headers.ToNameValueCollection();

        public void ClearHeaders()
        {
            var signInCookies = Response.Headers.SetCookie;
            Response.Headers.Clear();
            RestoreSignInCookies(signInCookies);
            _cookies?.Clear();

            StatusCode = 200;
            SubStatusCode = 0;
            StatusDescription = null;
            ContentType = "text/html";
            Charset = Encoding.UTF8.WebName;
        }

        public bool SuppressFormsAuthenticationRedirect
        {
            get => Response.HttpContext.Items.TryGetValue("__SuppressFormsAuthenticationRedirect", out var v) && v is true;
            set => Response.HttpContext.Items["__SuppressFormsAuthenticationRedirect"] = value;
        }

        public bool SuppressDefaultCacheControlHeader { get; set; }

        public bool TrySkipIisCustomErrors
        {
            get => Response.HttpContext.Features.GetRequiredFeature<IStatusCodePagesFeature>().Enabled;
            set => Response.HttpContext.Features.GetRequiredFeature<IStatusCodePagesFeature>().Enabled = value;
        }

        public bool BufferOutput
        {
            get => Response.HttpContext.Features.GetRequiredFeature<IHttpResponseBufferingFeature>().IsEnabled;
            set
            {
                var feature = Response.HttpContext.Features.GetRequiredFeature<IHttpResponseBufferingFeature>();

                if (value)
                {
                    feature.EnableBuffering();
                }
                else
                {
                    feature.DisableBuffering();
                }
            }
        }

        public Stream OutputStream => Response.Body;

        [AllowNull]
        public Stream Filter
        {
            get => Response.HttpContext.Features.GetRequiredFeature<IHttpResponseBufferingFeature>().Filter;
            set => Response.HttpContext.Features.GetRequiredFeature<IHttpResponseBufferingFeature>().Filter = value;
        }

        public HttpCookieCollection Cookies => _cookies ??= new(this);

        public void AppendCookie(HttpCookie cookie) => Cookies.Add(cookie);

        public bool SuppressContent
        {
            get => Response.HttpContext.Features.GetRequiredFeature<IHttpResponseContentFeature>().SuppressContent;
            set => Response.HttpContext.Features.GetRequiredFeature<IHttpResponseContentFeature>().SuppressContent = value;
        }

        public Encoding ContentEncoding
        {
            get => TypedHeaders.ContentType?.Encoding ?? Encoding.UTF8;
            set
            {
                if (TypedHeaders.ContentType is { } contentType)
                {
                    if (contentType.Encoding == value)
                    {
                        return;
                    }

                    contentType.Encoding = value;
                    TypedHeaders.ContentType = contentType;

                    // Reset the writer for change in encoding (4.8's HttpWriter.UpdateResponseEncoding keeps the same writer)
                    if (_writer is HttpWriter httpWriter)
                    {
                        httpWriter.UpdateResponseEncoding();
                    }
                    else
                    {
                        _writer = null;
                    }
                }
                else
                {
                    // 4.8 keeps the encoding apart from the content type, which defaults to text/html.
                    TypedHeaders.ContentType = new("text/html") { Encoding = value };
                    if (_writer is HttpWriter httpWriter)
                    {
                        httpWriter.UpdateResponseEncoding();
                    }
                }

                _customCharSet = true;
                _contentTypeSetByCaller = true;
            }
        }

        public string? ContentType
        {
            get => TypedHeaders.ContentType?.MediaType.ToString() ?? "text/html";
            set
            {
                _contentTypeSetByCaller = true;
                if (TypedHeaders.ContentType is { } contentType)
                {
                    contentType.MediaType = value;
                    TypedHeaders.ContentType = contentType;
                }
                else
                {
                    TypedHeaders.ContentType = new(value);
                }
            }
        }

        public string Charset
        {
            get => TypedHeaders.ContentType?.Charset.Value ?? Encoding.UTF8.WebName;
            set
            {
                // 4.8: an empty charset suppresses the charset parameter.
                var contentType = TypedHeaders.ContentType ?? new("text/html");
                contentType.Charset = string.IsNullOrEmpty(value) ? null : value;
                TypedHeaders.ContentType = contentType;
                _customCharSet = !string.IsNullOrEmpty(value);
                _contentTypeSetByCaller = true;
                _charsetSuppressed = string.IsNullOrEmpty(value);
            }
        }

        public TextWriter Output
        {
            get
            {
                // 4.8: an HttpWriter over the response (it doesn't own the body stream and writes through to it).
                _writer ??= new HttpWriter(this);

                return _writer;
            }

            set => _writer = value;
        }

        public bool IsClientConnected => !Response.HttpContext.RequestAborted.IsCancellationRequested;

        public void AddHeader(string name, string value) => AppendHeader(name, value);

        public void AppendHeader(string name, string value) => Response.Headers.Append(name, value);

        public bool HeadersWritten
        {
            get => Response.HasStarted;
        }

        public string? RedirectLocation
        {
            get => Response.Headers.Location;
            set => Response.Headers.Location = value;
        }

        public bool IsRequestBeingRedirected => StatusCode is >= 300 and < 400;

        [SuppressMessage("Design", "CA1054:URI parameters should not be strings", Justification = Constants.ApiFromAspNet)]
        public void Redirect(string url) => Redirect(url, endResponse: true, permanent: false);

        [SuppressMessage("Design", "CA1054:URI parameters should not be strings", Justification = Constants.ApiFromAspNet)]
        public void Redirect(string url, bool endResponse) => Redirect(url, endResponse, permanent: false);

        [SuppressMessage("Design", "CA1054:URI parameters should not be strings", Justification = Constants.ApiFromAspNet)]
        public void RedirectPermanent(string url) => Redirect(url, endResponse: true, permanent: true);

        [SuppressMessage("Design", "CA1054:URI parameters should not be strings", Justification = Constants.ApiFromAspNet)]
        public void RedirectPermanent(string url, bool endResponse) => Redirect(url, endResponse, permanent: true);

        private void Redirect(string url, bool endResponse, bool permanent)
        {
            Clear();

            var resolved = ResolvePath(url);
            Response.Redirect(resolved, permanent);

            ContentType = "text/html";

            Output.WriteLine("<html><head><title>Object moved</title></head><body>");
            Output.Write("<h2>Object moved to <a href=\"");
            Output.Write(resolved);
            Output.WriteLine("\">here</a>.</h2>");
            Output.WriteLine("</body></html>");

            if (endResponse)
            {
                End();
            }
        }

        internal void ApplyCachePolicy()
        {
            if (_cache is { } cachePolicy)
            {
                cachePolicy.AddHeaders(Response.Headers, Response.HttpContext.AsSystemWeb().Timestamp);
            }

            // If no cache control has been set manually, apply a default policy similar to what ASP.NET Framework did
            else if (Response.Headers.CacheControl.Count == 0)
            {
                Response.Headers.CacheControl = "private";
            }
        }

        public HttpCachePolicy Cache => _cache ??= new();

        private string ResolvePath(string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return "/";
            }

            if (!url.StartsWith('~'))
            {
                return url;
            }

            var vdir = Response.HttpContext.RequestServices.GetRequiredService<IOptions<SystemWebAdaptersOptions>>().Value.AppDomainAppVirtualPath;

            var sb = new StringBuilder(url, 1, url.Length - 1, url.Length + vdir.Length);

            if (sb.Length == 0 || sb[0] != '/')
            {
                sb.Insert(0, '/');
            }

            sb.Insert(0, vdir);
            sb.Replace("//", "/");

            return sb.ToString();
        }

        public void SetCookie(HttpCookie cookie) => Cookies.Set(cookie);

        // 4.8: sends the headers and everything buffered so far to the client; output after it is buffered again.
        public void Flush()
        {
            var buffering = Response.HttpContext.Features.GetRequiredFeature<IHttpResponseBufferingFeature>();
            if (buffering.IsEnabled)
            {
                buffering.FlushAsync().AsTask().GetAwaiter().GetResult();
            }

            Response.Body.Flush();
        }

        public async Task FlushAsync()
        {
            var buffering = Response.HttpContext.Features.GetRequiredFeature<IHttpResponseBufferingFeature>();
            if (buffering.IsEnabled)
            {
                await buffering.FlushAsync();
            }

            await Response.Body.FlushAsync(Response.HttpContext.RequestAborted);
        }

        public void End() => Response.HttpContext.Features.GetRequiredFeature<IHttpResponseEndFeature>().EndAsync().GetAwaiter().GetResult();

        public void Write(char ch) => Output.Write(ch);

        public void Write(string s) => Output.Write(s);

        public void Write(object obj) => Output.Write(obj);

        public void BinaryWrite(byte[] buffer)
        {
            ArgumentNullException.ThrowIfNull(buffer);

            OutputStream.Write(buffer, 0, buffer.Length);
        }

        public void Clear()
        {
            var signInCookies = Response.Headers.SetCookie;
            Response.Clear();
            RestoreSignInCookies(signInCookies);
            ClearContent();
        }

        // Response.Cookies are written to Set-Cookie only when the response starts, so a Set-Cookie header that is already there
        // came from .NET 10 code, such as SignInAsync/SignOutAsync of the app's authentication. On 4.8 the matching OWIN code
        // wrote its cookies as the response was sent, after any Clear or Redirect, so clearing the response never removed them;
        // keep them here too (a redirect right after sign-in must still carry the sign-in cookie).
        private void RestoreSignInCookies(StringValues cookies)
        {
            if (cookies.Count > 0)
            {
                Response.Headers.SetCookie = cookies;
            }
        }

        public void ClearContent() => Response.HttpContext.Features.GetRequiredFeature<IHttpResponseContentFeature>().ClearContent();

        public void WriteFile(string filename)
            => TransmitFile(filename);

        public void TransmitFile(string filename)
            => TransmitFile(filename, 0, -1);

        public void TransmitFile(string filename, long offset, long length)
            => Response.SendFileAsync(filename, offset, length >= 0 ? length : null).GetAwaiter().GetResult();

        [return: NotNullIfNotNull(nameof(response))]
        public static implicit operator HttpResponse?(HttpResponseCore? response) => response?.HttpContext.AsSystemWeb().Response;

        [return: NotNullIfNotNull(nameof(response))]
        public static implicit operator HttpResponseCore?(HttpResponse? response) => response?.AsAspNetCore();
    
    // 4.8's HttpWriter never writes a byte-order mark.
    internal static Encoding NoPreamble(Encoding e) => e switch
    {
        UTF8Encoding => new UTF8Encoding(false),
        UnicodeEncoding u => new UnicodeEncoding(u.CodePage == 1201, false),
        UTF32Encoding u => new UTF32Encoding(u.CodePage == 12001, false),
        _ => e,
    };

        // Cookieless sessions don't exist on ASP.NET Core, so the path comes back unchanged (as 4.8 does without them).
        public string ApplyAppPathModifier(string virtualPath) => virtualPath;

}
}
