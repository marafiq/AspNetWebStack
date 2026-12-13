// HttpResponse members from System.Web 4.8 that the adapters did not have, found by the member-level contract diff.
#nullable disable
using System.Collections;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Caching;
using System.Web.Routing;
using Microsoft.AspNetCore.SystemWebAdapters;

namespace System.Web
{
    public partial class HttpResponse
    {
        private string _cacheControl;
        private int _expiresInMinutes;
        private bool _expiresInMinutesSet;
        private DateTime _expiresAbsolute;
        private bool _expiresAbsoluteSet;
        private Encoding _headerEncoding;

        // Output cache dependencies: kept for the output cache module (System.Web), which drops entries when they change.
        internal ArrayList CacheDependencies { get; } = new();
        internal ArrayList FileDependencies { get; } = new();
        internal ArrayList CacheItemDependencies { get; } = new();

        // Set by System.Web's output cache module.
        internal static Action<string, string> RemoveOutputCacheItemHook;

        public void AddCacheDependency(params CacheDependency[] dependencies) { ArgumentNullException.ThrowIfNull(dependencies); CacheDependencies.AddRange(dependencies); }
        public void AddCacheItemDependencies(ArrayList cacheKeys) { ArgumentNullException.ThrowIfNull(cacheKeys); CacheItemDependencies.AddRange(cacheKeys); }
        public void AddCacheItemDependencies(string[] cacheKeys) { ArgumentNullException.ThrowIfNull(cacheKeys); CacheItemDependencies.AddRange(cacheKeys); }
        public void AddCacheItemDependency(string cacheKey) { ArgumentNullException.ThrowIfNull(cacheKey); CacheItemDependencies.Add(cacheKey); }
        public void AddFileDependencies(ArrayList filenames) { ArgumentNullException.ThrowIfNull(filenames); FileDependencies.AddRange(filenames); }
        public void AddFileDependencies(string[] filenames) { ArgumentNullException.ThrowIfNull(filenames); FileDependencies.AddRange(filenames); }
        public void AddFileDependency(string filename) { ArgumentNullException.ThrowIfNull(filename); FileDependencies.Add(filename); }

        public ISubscriptionToken AddOnSendingHeaders(Action<HttpContext> callback)
        {
            ArgumentNullException.ThrowIfNull(callback);
            var token = new SubscriptionToken();
            Response.OnStarting(() => { if (token.IsActive) callback(Response.HttpContext.AsSystemWeb()); return Task.CompletedTask; });
            return token;
        }

        private sealed class SubscriptionToken : ISubscriptionToken
        {
            private int _active = 1;
            public bool IsActive => Volatile.Read(ref _active) == 1;
            public void Unsubscribe() => Volatile.Write(ref _active, 0);
        }

        // IIS log fields have no ASP.NET Core counterpart; the text goes to the request's trace.
        public void AppendToLog(string param) => Diagnostics.Trace.WriteLine(param, "AppendToLog");

        public IAsyncResult BeginFlush(AsyncCallback callback, object state)
        {
            var task = Response.Body.FlushAsync();
            var tcs = new TaskCompletionSource<object>(state);
            task.ContinueWith(t => { if (t.IsFaulted) tcs.TrySetException(t.Exception.InnerExceptions); else tcs.TrySetResult(null); callback?.Invoke(tcs.Task); }, TaskScheduler.Default);
            return tcs.Task;
        }

        public void EndFlush(IAsyncResult asyncResult) => ((Task)asyncResult).GetAwaiter().GetResult();

        public bool SupportsAsyncFlush => true;

        public void Close() => Response.HttpContext.Abort();

        public void DisableKernelCache() { }

        public void DisableUserCache() => Cache.SetNoServerCaching();

        public void Pics(string value) => AppendHeader("PICS-Label", value);

        // HTTP/2 server push: browsers no longer accept it and Kestrel never sent it; 4.8 also ignored it where unsupported.
        public void PushPromise(string path) { }
        public void PushPromise(string path, string method, System.Collections.Specialized.NameValueCollection headers) { }

        public void RedirectToRoute(object routeValues) => RedirectToRoute(new RouteValueDictionary(routeValues));
        public void RedirectToRoute(string routeName) => RedirectToRoute(routeName, (RouteValueDictionary)null, false);
        public void RedirectToRoute(RouteValueDictionary routeValues) => RedirectToRoute(null, routeValues, false);
        public void RedirectToRoute(string routeName, object routeValues) => RedirectToRoute(routeName, new RouteValueDictionary(routeValues), false);
        public void RedirectToRoute(string routeName, RouteValueDictionary routeValues) => RedirectToRoute(routeName, routeValues, false);
        public void RedirectToRoutePermanent(object routeValues) => RedirectToRoutePermanent(new RouteValueDictionary(routeValues));
        public void RedirectToRoutePermanent(string routeName) => RedirectToRoute(routeName, (RouteValueDictionary)null, true);
        public void RedirectToRoutePermanent(RouteValueDictionary routeValues) => RedirectToRoute(null, routeValues, true);
        public void RedirectToRoutePermanent(string routeName, object routeValues) => RedirectToRoute(routeName, new RouteValueDictionary(routeValues), true);
        public void RedirectToRoutePermanent(string routeName, RouteValueDictionary routeValues) => RedirectToRoute(routeName, routeValues, true);

        private void RedirectToRoute(string routeName, RouteValueDictionary routeValues, bool permanent)
        {
            var data = RouteTable.Routes.GetVirtualPath(Response.HttpContext.AsSystemWeb().Request.RequestContext, routeName, routeValues);
            var url = data?.VirtualPath;
            if (string.IsNullOrEmpty(url)) throw new InvalidOperationException("No matching route found for RedirectToRoute.");
            Redirect(url, false, permanent);
        }

        public void Write(char[] buffer, int index, int count) => Output.Write(buffer, index, count);

        public void WriteFile(string filename, bool readIntoMemory) => TransmitFile(filename);
        public void WriteFile(string filename, long offset, long size) => TransmitFile(filename, offset, size);
        public void WriteFile(IntPtr fileHandle, long offset, long size)
        {
            using var handle = new Microsoft.Win32.SafeHandles.SafeFileHandle(fileHandle, ownsHandle: false);
            using var stream = new FileStream(handle, FileAccess.Read);
            stream.Seek(offset, SeekOrigin.Begin);
            var buffer = new byte[81920]; long left = size;
            while (left > 0) { var n = stream.Read(buffer, 0, (int)Math.Min(buffer.Length, left)); if (n <= 0) break; OutputStream.Write(buffer, 0, n); left -= n; }
        }

        // Post-cache substitution: the callback runs for this response (the output cache stores the result).
        public void WriteSubstitution(HttpResponseSubstitutionCallback callback)
        {
            ArgumentNullException.ThrowIfNull(callback);
            Write(callback(Response.HttpContext.AsSystemWeb()));
        }

        public bool Buffer { get => BufferOutput; set => BufferOutput = value; }

        public string CacheControl
        {
            get => _cacheControl ?? "private";
            set
            {
                if (string.IsNullOrEmpty(value)) { _cacheControl = null; Cache.SetCacheability(HttpCacheability.NoCache); }
                else if (string.Equals(value, "private", StringComparison.OrdinalIgnoreCase)) { _cacheControl = value; Cache.SetCacheability(HttpCacheability.Private); }
                else if (string.Equals(value, "public", StringComparison.OrdinalIgnoreCase)) { _cacheControl = value; Cache.SetCacheability(HttpCacheability.Public); }
                else if (string.Equals(value, "no-cache", StringComparison.OrdinalIgnoreCase)) { _cacheControl = value; Cache.SetCacheability(HttpCacheability.NoCache); }
                else throw new ArgumentException($"Property value for CacheControl is not valid. Value={value}.");
            }
        }

        public CancellationToken ClientDisconnectedToken => Response.HttpContext.RequestAborted;

        public int Expires
        {
            get => _expiresInMinutes;
            set
            {
                if (!_expiresInMinutesSet || value < _expiresInMinutes)
                {
                    _expiresInMinutes = value; _expiresInMinutesSet = true;
                    Cache.SetExpires(Response.HttpContext.AsSystemWeb().Timestamp + new TimeSpan(0, _expiresInMinutes, 0));
                }
            }
        }

        public DateTime ExpiresAbsolute
        {
            get => _expiresAbsolute;
            set
            {
                if (!_expiresAbsoluteSet || value < _expiresAbsolute)
                {
                    _expiresAbsolute = value; _expiresAbsoluteSet = true;
                    Cache.SetExpires(_expiresAbsolute);
                }
            }
        }

        public Encoding HeaderEncoding
        {
            get => _headerEncoding ??= Encoding.UTF8;
            set { ArgumentNullException.ThrowIfNull(value); if (value.Equals(Encoding.Unicode)) throw new HttpException("Invalid HeaderEncoding: Unicode"); _headerEncoding = value; }
        }

        public string Status
        {
            get => StatusCode.ToString(Globalization.CultureInfo.InvariantCulture) + " " + StatusDescription;
            set
            {
                var space = value?.IndexOf(' ') ?? -1;
                if (value == null || space < 0 || !int.TryParse(value.AsSpan(0, space), out var code)) throw new HttpException($"Invalid status string '{value}'.");
                StatusCode = code; StatusDescription = value[(space + 1)..];
            }
        }

        public static void RemoveOutputCacheItem(string path) => RemoveOutputCacheItem(path, null);

        public static void RemoveOutputCacheItem(string path, string providerName)
        {
            ArgumentNullException.ThrowIfNull(path);
            if (path.StartsWith(@"\\", StringComparison.Ordinal) || path.Contains(':') || !path.StartsWith('/'))
                throw new ArgumentException($"Invalid path for HttpResponse.RemoveOutputCacheItem '{path}'. An absolute virtual path is expected.");
            RemoveOutputCacheItemHook?.Invoke(path, providerName);
        }
    }
}
