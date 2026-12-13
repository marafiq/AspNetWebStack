// 4.8's WebRequestHandler, on .NET 10's HttpClientHandler. Settings with a .NET 10 equivalent are applied to it
// (client certificates, server certificate validation, response header limit); the HttpWebRequest-only settings
// (pipelining, cache policy, NTLM connection sharing, impersonation, read/write and 100-continue timeouts) are kept
// with their 4.8 defaults and have no effect, because .NET 10's handler has no such knobs.
using System.Net.Cache;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;

namespace System.Net.Http
{
    public class WebRequestHandler : HttpClientHandler
    {
        RemoteCertificateValidationCallback _serverCertificateValidationCallback;
        int _readWriteTimeout = 300000;

        public WebRequestHandler()
        {
            AllowPipelining = true;
            AuthenticationLevel = AuthenticationLevel.MutualAuthRequested;
            ImpersonationLevel = TokenImpersonationLevel.Delegation;
            ContinueTimeout = TimeSpan.FromMilliseconds(350);
        }

        public AuthenticationLevel AuthenticationLevel { get; set; }
        public TokenImpersonationLevel ImpersonationLevel { get; set; }
        public bool AllowPipelining { get; set; }
        public bool UnsafeAuthenticatedConnectionSharing { get; set; }
        public RequestCachePolicy CachePolicy { get; set; }
        public TimeSpan ContinueTimeout { get; set; }

        public new int MaxResponseHeadersLength
        {
            get => base.MaxResponseHeadersLength;
            set => base.MaxResponseHeadersLength = value;
        }

        public int ReadWriteTimeout
        {
            get => _readWriteTimeout;
            set
            {
                if (value <= 0 && value != Threading.Timeout.Infinite) throw new ArgumentOutOfRangeException(nameof(value));
                _readWriteTimeout = value;
            }
        }

        // 4.8 sent these certificates whatever ClientCertificateOptions said; .NET 10 sends them only in Manual mode.
        public new X509CertificateCollection ClientCertificates
        {
            get
            {
                if (ClientCertificateOptions != ClientCertificateOption.Manual) ClientCertificateOptions = ClientCertificateOption.Manual;
                return base.ClientCertificates;
            }
        }

        public RemoteCertificateValidationCallback ServerCertificateValidationCallback
        {
            get => _serverCertificateValidationCallback;
            set
            {
                _serverCertificateValidationCallback = value;
                ServerCertificateCustomValidationCallback = value == null ? null
                    : (request, certificate, chain, errors) => value(request, certificate, chain, errors);
            }
        }
    }
}
