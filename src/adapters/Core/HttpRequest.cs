// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

using System.Buffers;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Net;
using System.Security.Principal;
using System.Text;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Http.Headers;
using Microsoft.AspNetCore.SystemWebAdapters;
using Microsoft.AspNetCore.SystemWebAdapters.Features;
using Microsoft.AspNetCore.SystemWebAdapters.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace System.Web
{
    public partial class HttpRequest
    {
        private RequestHeaders? _typedHeaders;
        private string[]? _userLanguages;
        private string[]? _acceptTypes;
        private NameValueCollection? _headers;
        private NameValueCollection? _serverVariables;
        private NameValueCollection? _form;
        private NameValueCollection? _query;
        private HttpFileCollection? _files;
        private HttpCookieCollection? _cookies;
        private NameValueCollection? _params;
        private HttpBrowserCapabilities? _browser;

        // System.Web 4.8 public constructor.
        public HttpRequest(string filename, string url, string? queryString)
        {
            var ctx = new Microsoft.AspNetCore.Http.DefaultHttpContext();
            if (Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                ctx.Request.Scheme = uri.Scheme;
                ctx.Request.Host = new Microsoft.AspNetCore.Http.HostString(uri.Authority);
                ctx.Request.Path = uri.AbsolutePath;
            }
            else if (!string.IsNullOrEmpty(url))
            {
                ctx.Request.Path = url.StartsWith('/') ? url : "/" + url;
            }
            if (!string.IsNullOrEmpty(queryString))
            {
                ctx.Request.QueryString = new Microsoft.AspNetCore.Http.QueryString("?" + queryString.TrimStart('?'));
            }
            Request = ctx.Request;
        }

        internal HttpRequest(HttpRequestCore request)
        {
            Request = request;
        }

        internal HttpRequestCore Request { get; }

        internal RequestHeaders TypedHeaders => _typedHeaders ??= new(Request.Headers);

        public string Path => Request.HttpContext.Features.GetRequiredFeature<IHttpRequestPathFeature>().Path;

        public string PathInfo => Request.HttpContext.Features.GetRequiredFeature<IHttpRequestPathFeature>().PathInfo;

        public string FilePath => Request.HttpContext.Features.GetRequiredFeature<IHttpRequestPathFeature>().FilePath;

        [SuppressMessage("Design", "CA1056:URI-like properties should not be strings", Justification = Constants.ApiFromAspNet)]
        public string RawUrl => Request.HttpContext.Features.GetRequiredFeature<IHttpRequestPathFeature>().RawUrl;

        public string? PhysicalPath => Request.HttpContext.Features.GetRequiredFeature<IHttpRequestPathFeature>().PhysicalPath;

        public string CurrentExecutionFilePath => Request.HttpContext.Features.GetRequiredFeature<IHttpRequestPathFeature>().CurrentExecutionFilePath;

        public WindowsIdentity? LogonUserIdentity => Request.HttpContext.Features.GetRequiredFeature<IRequestUserFeature>().LogonUserIdentity;

        public NameValueCollection Headers => _headers ??= Request.Headers.ToNameValueCollection();

        public Uri Url => new(Request.GetEncodedUrl());

        public ReadEntityBodyMode ReadEntityBodyMode => Request.HttpContext.Features.GetRequiredFeature<IHttpRequestInputStreamFeature>().Mode;

        public Stream GetBufferlessInputStream() => Request.HttpContext.Features.GetRequiredFeature<IHttpRequestInputStreamFeature>().GetBufferlessInputStream();

        public Stream GetBufferedInputStream() => Request.HttpContext.Features.GetRequiredFeature<IHttpRequestInputStreamFeature>().GetBufferedInputStream();

        public string HttpMethod => Request.Method;

        public string? UserHostAddress => Request.HttpContext.Connection.RemoteIpAddress?.ToString();

        [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = Constants.ApiFromAspNet)]
        public string[] UserLanguages
        {
            get
            {
                if (_userLanguages is null)
                {
                    var languages = TypedHeaders.AcceptLanguage;
                    var length = languages.Count;

                    if (length == 0)
                    {
                        _userLanguages = Array.Empty<string>();
                    }
                    else
                    {
                        var qualityArray = ArrayPool<StringWithQualityHeaderValue>.Shared.Rent(length);
                        var userLanguages = new string[length];

                        languages.CopyTo(qualityArray, 0);
                        Array.Sort(qualityArray, 0, length, StringWithQualityHeaderValueComparer.Instance);

                        for (var i = 0; i < length; i++)
                        {
                            if (qualityArray[i].Value.Value is { } language)
                            {
                                userLanguages[i] = language;
                            }
                        }

                        ArrayPool<StringWithQualityHeaderValue>.Shared.Return(qualityArray);

                        _userLanguages = userLanguages;
                    }
                }

                return _userLanguages;
            }
        }

        public string? UserAgent => Request.Headers[HeaderNames.UserAgent];

        public string RequestType { get => _requestType ?? HttpMethod; set => _requestType = value; }

        private string? _requestType;

        // 4.8 request validation (granular, as in requestValidationMode 4.5): Form and QueryString check a value when it is read;
        // Request.Unvalidated reads the raw values. System.Web supplies the check, from <httpRuntime> and RequestValidator.Current.
        internal static Action<HttpRequest, string?, string?, int>? ValueValidator;

        private NameValueCollection? _validatedForm;
        private NameValueCollection? _validatedQuery;

        internal NameValueCollection RawForm => _form ??= Request.HasFormContentType ? Request.Form.ToNameValueCollection() : StringValuesReadOnlyDictionaryNameValueCollection.Empty;

        internal NameValueCollection RawQueryString => _query ??= Request.Query.ToNameValueCollection();

        public NameValueCollection Form => ValueValidator is null ? RawForm : _validatedForm ??= new ValidatingNameValueCollection(RawForm, this, 1);

        public HttpCookieCollection Cookies => _cookies ??= new(Request.Cookies);

        public HttpFileCollection Files => _files ??= Request.HasFormContentType ? new(Request.Form.Files) : HttpFileCollection.Empty;

        public int ContentLength => (int)(Request.ContentLength ?? 0);

        [SuppressMessage("Performance", "CA1819:Properties should not return arrays", Justification = Constants.ApiFromAspNet)]
        public string[] AcceptTypes
        {
            get
            {
                if (_acceptTypes is null)
                {
                    var accept = TypedHeaders.Accept;

                    if (accept.Count == 0)
                    {
                        _acceptTypes = Array.Empty<string>();
                    }
                    else
                    {
                        _acceptTypes = new string[accept.Count];

                        for (var i = 0; i < accept.Count; i++)
                        {
                            if (accept[i].MediaType.Value is { } value)
                            {
                                _acceptTypes[i] = value;
                            }
                        }
                    }
                }

                return _acceptTypes;
            }
        }

        public string? ContentType
        {
            // 4.8 returns "" when the request has no Content-Type.
            get => Request.ContentType ?? string.Empty;
            set => Request.ContentType = value;
        }

        public Stream InputStream => Request.HttpContext.Features.GetRequiredFeature<IHttpRequestInputStreamFeature>().InputStream;

        public NameValueCollection ServerVariables => _serverVariables ??= Request.HttpContext.Features.GetRequiredFeature<IServerVariablesFeature>().ToNameValueCollection();

        public bool IsSecureConnection => Request.IsHttps;

        private UnvalidatedRequestValues? _unvalidated;

        public UnvalidatedRequestValues Unvalidated => _unvalidated ??= new(this);

        // Relative paths resolve against the current request's directory, as in 4.8.
        public string MapPath(string virtualPath)
        {
            if (string.IsNullOrEmpty(virtualPath))
            {
                virtualPath = FilePath;
            }
            else if (!VirtualPathUtility.IsAppRelative(virtualPath) && virtualPath[0] != '/' && virtualPath[0] != '\\')
            {
                virtualPath = VirtualPathUtility.Combine(FilePath, virtualPath);
            }

            return System.Web.Hosting.HostingEnvironment.MapPath(virtualPath);
        }

        // ASP.NET Core never runs ASP.NET request validation.
        public void ValidateInput()
        {
        }

        public NameValueCollection QueryString => ValueValidator is null ? RawQueryString : _validatedQuery ??= new ValidatingNameValueCollection(RawQueryString, this, 0);

        public bool IsLocal
        {
            get
            {
                var connectionInfo = Request.HttpContext.Connection;

                // If unknown, assume not local
                if (connectionInfo.RemoteIpAddress is null)
                {
                    return false;
                }

                // Check if localhost
                if (IPAddress.IsLoopback(connectionInfo.RemoteIpAddress))
                {
                    return true;
                }

                return connectionInfo.RemoteIpAddress.Equals(connectionInfo.LocalIpAddress);
            }
        }

        public string AppRelativeCurrentExecutionFilePath => $"~{FilePath}";

        public string ApplicationPath => Request.HttpContext.RequestServices?.GetService<IOptions<SystemWebAdaptersOptions>>()?.Value.AppDomainAppVirtualPath ?? HttpRuntime.AppDomainAppVirtualPath ?? "/";

        // ASP.NET Framework would assume a relative referer is relative to the current app
        public Uri? UrlReferrer => TypedHeaders.Referer switch
        {
            { IsAbsoluteUri: true } abs => abs,
            { } relative => new Uri(Url, relative),
            null => null,
        };

        public int TotalBytes => (int)InputStream.Length;

        public bool IsAuthenticated => Request.HttpContext.User is { Identity.IsAuthenticated: true };

        private Encoding? _contentEncoding;

        // As 4.8: the request's charset, else <globalization requestEncoding> (UTF-8); settable.
        public Encoding ContentEncoding
        {
            get => _contentEncoding ??= TypedHeaders.ContentType?.Encoding ?? Encoding.UTF8;
            set => _contentEncoding = value;
        }

        public string? UserHostName => Request.HttpContext.Connection.RemoteIpAddress?.ToString();

        public HttpBrowserCapabilities Browser { get => _browser ??= System.Web.Configuration.HttpCapabilitiesBase.GetBrowserCapabilitiesFromProvider(this) ?? new(Request.HttpContext); set => _browser = value; }

        public string? this[string key] => Params[key];

        public NameValueCollection Params => _params ??= new ParamsCollection(Request);

        public byte[] BinaryRead(int count)
        {
#if NET8_0_OR_GREATER
            ArgumentOutOfRangeException.ThrowIfNegative(count);
#else
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }
#endif

            if (count == 0)
            {
                return Array.Empty<byte>();
            }

            var buffer = new byte[count];
            var read = InputStream.Read(buffer);

            if (read == 0)
            {
                return Array.Empty<byte>();
            }

            if (read < count)
            {
                Array.Resize(ref buffer, read);
            }

            return buffer;
        }

        public void SaveAs(string filename, bool includeHeaders)
        {
            using var f = new FileStream(filename, FileMode.Create);

            if (includeHeaders)
            {
                using var w = new StreamWriter(f, leaveOpen: true);

                w.Write(HttpMethod);
                w.Write(" ");
                w.Write(Path);

                // Includes the leading '?' if non-empty
                w.Write(Request.QueryString);

                w.Write(" ");
                w.WriteLine(Request.Protocol);

                foreach (var header in Request.Headers)
                {
                    w.Write(header.Key);
                    w.Write(": ");
                    w.WriteLine(header.Value);
                }

                w.WriteLine();
            }

            WriteTo(GetBufferedInputStream(), f);
        }

        /// <summary>
        /// Copies the entire stream, but ensures the position is reset to what it was when starting
        /// </summary>
        private static void WriteTo(Stream source, Stream destination)
        {
            var currentPosition = source.Position;

            source.Position = 0;
            source.CopyTo(destination);
            source.Position = currentPosition;
        }

        public void Abort() => Request.HttpContext.Abort();

        [return: NotNullIfNotNull(nameof(request))]
        public static implicit operator HttpRequest?(HttpRequestCore? request) => request?.HttpContext.AsSystemWeb().Request;

        [return: NotNullIfNotNull(nameof(request))]
        public static implicit operator HttpRequestCore?(HttpRequest? request) => request?.AsAspNetCore();

        private class StringWithQualityHeaderValueComparer : IComparer<StringWithQualityHeaderValue>
        {
            public static StringWithQualityHeaderValueComparer Instance { get; } = new();

            public int Compare(StringWithQualityHeaderValue? x, StringWithQualityHeaderValue? y)
            {
                var xValue = x?.Quality ?? 1;
                var yValue = y?.Quality ?? 1;

                return yValue.CompareTo(xValue);
            }
        }
    }
}
