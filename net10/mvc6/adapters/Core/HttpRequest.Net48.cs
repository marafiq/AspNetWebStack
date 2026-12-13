// HttpRequest members from System.Web 4.8 that the adapters did not have, found by the member-level contract diff.
// Each one follows the 4.8 reference source; where 4.8 talked to IIS directly, the ASP.NET Core equivalent is used.
#nullable disable
using System.Globalization;
using System.IO;
using System.Security.Authentication.ExtendedProtection;
using System.Threading;
using System.Web.Hosting;
using System.Web.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.SystemWebAdapters;

namespace System.Web
{
    public partial class HttpRequest
    {
        internal const string RequestContextKey = "__System.Web.Routing.RequestContext";
        internal const string AnonymousIdKey = "__System.Web.AnonymousID";

        // 4.8: HttpRequest.RequestContext is created on first use with an empty RouteData; UrlRoutingModule replaces it.
        public RequestContext RequestContext
        {
            get
            {
                var items = Request.HttpContext.Items;
                if (items.TryGetValue(RequestContextKey, out var value) && value is RequestContext rc)
                {
                    return rc;
                }

                rc = new RequestContext(new HttpContextWrapper(Request.HttpContext.AsSystemWeb()), new RouteData());
                items[RequestContextKey] = rc;
                return rc;
            }
            set => Request.HttpContext.Items[RequestContextKey] = value;
        }

        // Set by the anonymous identification module, as in 4.8.
        public string AnonymousID
        {
            get => Request.HttpContext.Items.TryGetValue(AnonymousIdKey, out var id) ? id as string : null;
            internal set => Request.HttpContext.Items[AnonymousIdKey] = value;
        }

        public HttpClientCertificate ClientCertificate
            => _clientCertificate ??= new HttpClientCertificate(Request.HttpContext.Connection.ClientCertificate, IsSecureConnection);

        private HttpClientCertificate _clientCertificate;

        public string CurrentExecutionFilePathExtension => VirtualPathUtility.GetExtension(CurrentExecutionFilePath);

        public string PhysicalApplicationPath => HttpRuntime.AppDomainAppPath;

        public ChannelBinding HttpChannelBinding
            => Request.HttpContext.Features.Get<ITlsConnectionFeature>() is null
                ? throw new PlatformNotSupportedException()
                : throw new PlatformNotSupportedException("Channel binding tokens are provided by IIS and HTTP.sys only.");

        public ITlsTokenBindingInfo TlsTokenBindingInfo => null;

        // 4.8 trips this when the request runs past its ScriptTimeout; ASP.NET Core's nearest signal is RequestAborted.
        public CancellationToken TimedOutToken => Request.HttpContext.RequestAborted;

        // 4.8: a filter stream that later reads of the entity body go through.
        private Stream _filter;

        public Stream Filter
        {
            get => _filter ?? InputStream;
            set
            {
                ArgumentNullException.ThrowIfNull(value);
                _filter = value;
                Request.Body = value;
            }
        }

        // 4.8 hands IIS a copy of the entity body so handlers after ASP.NET can read it again. The .NET 10 equivalent is to
        // put the bytes back as the request body.
        public void InsertEntityBody()
        {
            var stream = GetBufferedInputStream();
            if (stream.CanSeek)
            {
                stream.Position = 0;
            }

            using var copy = new MemoryStream();
            stream.CopyTo(copy);
            InsertEntityBody(copy.ToArray(), 0, (int)copy.Length);
        }

        public void InsertEntityBody(byte[] buffer, int offset, int count)
        {
            ArgumentNullException.ThrowIfNull(buffer);
            ArgumentOutOfRangeException.ThrowIfNegative(offset);
            ArgumentOutOfRangeException.ThrowIfNegative(count);
            if (buffer.Length - offset < count)
            {
                throw new ArgumentException($"offset and count describe a range beyond the buffer.");
            }

            Request.Body = new MemoryStream(buffer, offset, count, writable: false);
        }

        public Stream GetBufferlessInputStream(bool disableMaxRequestLength)
        {
            if (disableMaxRequestLength && Request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } max)
            {
                max.MaxRequestBodySize = null;
            }

            return GetBufferlessInputStream();
        }

        public string MapPath(string virtualPath, string baseVirtualDir, bool allowCrossAppMapping)
        {
            if (string.IsNullOrEmpty(virtualPath))
            {
                return MapPath(virtualPath);
            }

            if (!VirtualPathUtility.IsAppRelative(virtualPath) && virtualPath[0] != '/' && virtualPath[0] != '\\' && !string.IsNullOrEmpty(baseVirtualDir))
            {
                virtualPath = VirtualPathUtility.Combine(VirtualPathUtility.AppendTrailingSlash(baseVirtualDir), virtualPath);
            }

            return MapPath(virtualPath);
        }

        public int[] MapImageCoordinates(string imageFieldName)
        {
            var coords = MapRawImageCoordinates(imageFieldName);
            return coords is null ? null : new[] { (int)coords[0], (int)coords[1] };
        }

        public double[] MapRawImageCoordinates(string imageFieldName)
        {
            var c = HttpMethod switch
            {
                "GET" or "HEAD" => QueryString,
                "POST" => Form,
                _ => null,
            };

            if (c is null)
            {
                return null;
            }

            try
            {
                var x = c[imageFieldName + ".x"];
                var y = c[imageFieldName + ".y"];
                if (x != null && y != null && TryParseCoordinate(x, out var xv) && TryParseCoordinate(y, out var yv))
                {
                    return new[] { xv, yv };
                }
            }
            catch
            {
                // 4.8 eats parsing exceptions here.
            }

            return null;
        }

        // 4.8's HttpUtility.TryParseCoordinates: a float in the invariant culture.
        private static bool TryParseCoordinate(string value, out double d)
            => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out d);
    }
}
