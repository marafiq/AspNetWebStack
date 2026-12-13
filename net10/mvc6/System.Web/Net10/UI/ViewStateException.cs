// Ported from the 4.8 reference source (UI/ViewStateException.cs); WebViewStateFailureAuditEvent carries it. The request details
// come from the request itself instead of IIS server variables (which need a server-variables feature), the
// AspNetHostingPermission check is gone (always full trust), and the thrown HttpException has no custom error formatter
// (4.8's UseLastUnhandledErrorFormatter), as this port has no YSOD formatters.
#nullable disable
//------------------------------------------------------------------------------
// <copyright file="ViewStateException.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation.  All rights reserved.
// </copyright>
//------------------------------------------------------------------------------

namespace System.Web.UI {
    using System;
    using System.Globalization;
    using System.Runtime.Serialization;
    using System.Web;

    [Serializable]
    public sealed class ViewStateException : Exception, ISerializable {

        // not in System.Web.txt because it should not be localized
        private const string _format = "\r\n\tClient IP: {0}\r\n\tPort: {1}\r\n\tReferer: {2}\r\n\tPath: {3}\r\n\tUser-Agent: {4}\r\n\tViewState: {5}";

        // From System.Web.txt.
        internal const string ViewState_InvalidViewState = "ViewState_InvalidViewState";
        const string ViewState_InvalidViewStatePlus = "Invalid viewstate. {0}";
        const string ViewState_ClientDisconnected = "The client disconnected.";
        const string ViewState_AuthenticationFailed = "Validation of viewstate MAC failed. If this application is hosted by a Web Farm or cluster, ensure that <machineKey> configuration specifies the same validationKey and validation algorithm. AutoGenerate cannot be used in a cluster.\r\n\r\nSee http://go.microsoft.com/fwlink/?LinkID=314055 for more information.";
        const string Invalid_ControlState = "The state information is invalid for this page and might be corrupted.";
        const string ViewState_InvalidViewStateText = "Invalid viewstate.";

        private bool _isConnected = true;
        private string _remoteAddr;
        private string _remotePort;
        private string _userAgent;
        private string _persistedState;
        private string _referer;
        private string _path;
        private string _message;
        internal bool  _macValidationError;

        public override string Message { get { return _message; } }
        public string RemoteAddress { get { return _remoteAddr; } }
        public string RemotePort { get { return _remotePort; } }
        public string UserAgent { get { return _userAgent; } }
        public string PersistedState { get { return _persistedState; } }
        public string Referer { get { return _referer; } }
        public string Path { get { return _path; } }
        public bool IsConnected { get { return _isConnected; } }

        private ViewStateException(SerializationInfo info, StreamingContext context)
            :base(info, context) {
        }

        // Create by calling appropriate Throw*Error method, which wraps the error
        // in an HttpException that displays a meaningful message at the top of the page.

        public ViewStateException() {}
        private ViewStateException(string message) {}
        private ViewStateException(string message, Exception e) {}

        private ViewStateException(Exception innerException, string persistedState):
            base(null, innerException) {
            Initialize(persistedState);
        }

        private void Initialize(string persistedState) {

            _persistedState = persistedState;

            HttpContext context = HttpContext.Current;
            HttpRequest request = context != null ? context.Request : null;
            HttpResponse response = context != null ? context.Response : null;

            if (request == null || response == null) {
                _message = ViewState_InvalidViewStateText;
                return;
            }

            _isConnected = response.IsClientConnected;
            // 4.8 read REMOTE_ADDR, REMOTE_PORT, HTTP_USER_AGENT, HTTP_REFERER and PATH_INFO from the server variables.
            Microsoft.AspNetCore.Http.HttpRequest core = request;
            _remoteAddr = core.HttpContext.Connection.RemoteIpAddress?.ToString();
            _remotePort = core.HttpContext.Connection.RemotePort.ToString(CultureInfo.InvariantCulture);
            _userAgent = request.UserAgent;
            _referer = request.Headers["Referer"];
            _path = request.Path;

            string debugInfo = String.Format(CultureInfo.InvariantCulture,
                                             _format,
                                             _remoteAddr,
                                             _remotePort,
                                             _referer,
                                             _path,
                                             _userAgent,
                                             _persistedState);

            _message = String.Format(CultureInfo.CurrentCulture, ViewState_InvalidViewStatePlus, debugInfo);
        }

        [Obsolete("This API supports obsolete formatter-based serialization. It should not be called or extended by application code.", DiagnosticId = "SYSLIB0051")]
        public override void GetObjectData(SerializationInfo info, StreamingContext context) {
            base.GetObjectData(info, context);
        }

        // The resource name of the short message, as in 4.8 (callers look it up).
        internal string ShortMessage {
            get { return ViewState_InvalidViewState; }
        }

        // if the client disconnected, we want to display that at the top of the error page
        private static string GetCorrectErrorPageMessage(ViewStateException vse, string message) {
            if (!vse.IsConnected)
                return ViewState_ClientDisconnected;
            else
                return message;
        }

        private static void ThrowError(Exception inner, string persistedState, string errorPageMessage,
                                        bool macValidationError) {
            ViewStateException middle;
            HttpException outer;

            middle = new ViewStateException(inner, persistedState);
            middle._macValidationError = macValidationError;

            outer = new HttpException(GetCorrectErrorPageMessage(middle, errorPageMessage), middle);
            throw outer;
        }

        internal static void ThrowMacValidationError(Exception inner, string persistedState) {
            ThrowError(inner, persistedState, ViewState_AuthenticationFailed, true);
        }

        internal static void ThrowViewStateError(Exception inner, string persistedState) {
            ThrowError(inner, persistedState, Invalid_ControlState, false);
        }

        // Returns true if this exception was caused by a view state MAC validation failure; false otherwise
        internal static bool IsMacValidationException(Exception e) {
            for (; e != null; e = e.InnerException) {
                ViewStateException vse = e as ViewStateException;
                if (vse != null && vse._macValidationError) {
                    return true;
                }
            }

            // not a ViewState MAC validation exception
            return false;
        }
    }
}
