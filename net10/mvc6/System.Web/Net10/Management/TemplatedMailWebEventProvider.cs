// Ported from the 4.8 reference source (Management/TemplatedMailWebEventProvider.cs). 4.8 rendered the message body by running
// the template page as a local request (HttpServerUtility.ExecuteLocalRequestAndCaptureResponse), which works with or without a
// current request. Here the template runs through HttpServerUtility.Execute of the current request, so it renders only when
// the event is mailed during a request (an unbuffered provider raising from a request). Outside a request, or when the template
// fails, the message is sent with 4.8's template-error subject and a plain HTML body that lists the events, in place of 4.8's
// error page for the template. MailEventNotificationInfo / CurrentNotification are as in 4.8 (an AsyncLocal in place of the
// remoting CallContext).
#nullable disable
//------------------------------------------------------------------------------
// <copyright file="TemplatedMailWebEventProvider  .cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation.  All rights reserved.
// </copyright>
//------------------------------------------------------------------------------

namespace System.Web.Management {
    using System.Configuration;
    using System.Collections.Specialized;
    using System.Net.Mail;
    using System.Globalization;
    using System.Web.Configuration;
    using System.Text;
    using System.IO;
    using System.Threading;

    public sealed class TemplatedMailWebEventProvider  : MailWebEventProvider, IInternalWebEventProvider   {
        int     _nonBufferNotificationSequence = 0;
        string  _templateUrl;
        bool    _detailedTemplateErrors = false;

        static readonly AsyncLocal<MailEventNotificationInfo> s_currentNotification = new AsyncLocal<MailEventNotificationInfo>();

        internal TemplatedMailWebEventProvider() { }

        public override void Initialize(string name, NameValueCollection config)
        {
            Debug.Trace("TemplatedMailWebEventProvider", "Initializing: name=" + name);

            ProviderUtil.GetAndRemoveStringAttribute(config, "template", name, ref _templateUrl);

            if (_templateUrl == null) {
                throw new ConfigurationErrorsException(SR.GetString(SR.Provider_missing_attribute, "template", name));
            }

            _templateUrl = _templateUrl.Trim();

            if (_templateUrl.Length == 0) {
                throw new ConfigurationErrorsException(SR.GetString(SR.Invalid_provider_attribute, "template", name, _templateUrl));
            }

            if (!IsRelativeUrl(_templateUrl)) {
                throw new ConfigurationErrorsException(SR.GetString(SR.Invalid_mail_template_provider_attribute,
                                "template", name, _templateUrl));
            }

            string appPath = HttpRuntime.AppDomainAppVirtualPath ?? "/";
            _templateUrl = VirtualPathUtility.Combine(VirtualPathUtility.AppendTrailingSlash(appPath), _templateUrl);

            // VSWhidbey 440081: Guard against templates outside the AppDomain path
            if (!_templateUrl.StartsWith(VirtualPathUtility.AppendTrailingSlash(appPath), StringComparison.OrdinalIgnoreCase)) {
                throw new ConfigurationErrorsException(SR.GetString(SR.Invalid_mail_template_provider_attribute,
                                "template", name, _templateUrl));
            }

            ProviderUtil.GetAndRemoveBooleanAttribute(config, "detailedTemplateErrors", name, ref _detailedTemplateErrors);

            base.Initialize(name, config);
        }

        // 4.8's UrlPath.IsRelativeUrl: no scheme and not rooted at the server.
        static bool IsRelativeUrl(string virtualPath) {
            if (virtualPath.IndexOf(":", StringComparison.Ordinal) != -1) {
                return false;
            }
            return virtualPath.Length == 0 || (virtualPath[0] != '/' && virtualPath[0] != '\\');
        }

        void GenerateMessageBody(
                            MailMessage msg,
                            WebBaseEventCollection events,
                            DateTime lastNotificationUtc,
                            int discardedSinceLastNotification,
                            int eventsInBuffer,
                            int notificationSequence,
                            EventNotificationType notificationType,
                            int eventsInNotification,
                            int eventsRemaining,
                            int messagesInNotification,
                            int eventsLostDueToMessageLimit,
                            int messageSequence,
                            out bool fatalError) {

            StringWriter  writer = new StringWriter(CultureInfo.InstalledUICulture);

            MailEventNotificationInfo info = new MailEventNotificationInfo(
                                                    msg,
                                                    events,
                                                    lastNotificationUtc,
                                                    discardedSinceLastNotification,
                                                    eventsInBuffer,
                                                    notificationSequence,
                                                    notificationType,
                                                    eventsInNotification,
                                                    eventsRemaining,
                                                    messagesInNotification,
                                                    eventsLostDueToMessageLimit,
                                                    messageSequence);

            s_currentNotification.Value = info;
            try {
                Exception templateError = null;
                HttpContext context = HttpContext.Current;
                if (context == null) {
                    templateError = new HttpException(SR.GetString(SR.MailWebEventProvider_template_runtime_error,
                                    (events.Count + eventsRemaining).ToString(CultureInfo.InstalledUICulture)));
                }
                else {
                    try {
                        context.Server.Execute(_templateUrl, writer, false);
                    }
                    catch (Exception e) {
                        templateError = e;
                    }
                }

                fatalError = templateError != null;
                if (fatalError) {
                    msg.Subject = HttpUtility.HtmlEncode(SR.GetString(SR.WebEvent_event_email_subject_template_error,
                                                notificationSequence.ToString(CultureInfo.InstalledUICulture),
                                                messageSequence.ToString(CultureInfo.InstalledUICulture),
                                                SubjectPrefix));
                    writer = new StringWriter(CultureInfo.InstalledUICulture);
                    WriteTemplateErrorBody(writer, templateError, events, eventsRemaining);
                }

                msg.Body = writer.ToString();
                msg.IsBodyHtml = true;
            }
            finally {
                s_currentNotification.Value = null;
            }
        }

        // Stands in for 4.8's TemplatedMailRuntimeErrorFormatter / TemplatedMailCompileErrorFormatter page.
        void WriteTemplateErrorBody(StringWriter writer, Exception error, WebBaseEventCollection events, int eventsRemaining) {
            string title = HttpException.GetHttpCodeForException(error) == 404
                ? SR.GetString(SR.MailWebEventProvider_template_file_not_found_error, (events.Count + eventsRemaining).ToString(CultureInfo.InstalledUICulture))
                : SR.GetString(SR.MailWebEventProvider_template_runtime_error, (events.Count + eventsRemaining).ToString(CultureInfo.InstalledUICulture));
            writer.Write("<html><body><h2>");
            writer.Write(HttpUtility.HtmlEncode(title));
            writer.Write("</h2><p>");
            writer.Write(HttpUtility.HtmlEncode(_detailedTemplateErrors ? error.ToString() : SR.GetString(SR.MailWebEventProvider_template_error_no_details)));
            writer.Write("</p>");
            foreach (WebBaseEvent eventRaised in events) {
                writer.Write("<pre>");
                writer.Write(HttpUtility.HtmlEncode(eventRaised.ToString(true, true)));
                writer.Write("</pre>");
            }
            writer.Write("</body></html>");
        }

        internal override void SendMessage(WebBaseEvent eventRaised) {
            WebBaseEventCollection events = new WebBaseEventCollection(eventRaised);
            bool templateError;

            SendMessageInternal(events,                        // events
                        DateTime.MinValue,              // lastNotificationUtc
                        0,                              // discardedSinceLastNotification
                        0,                              // eventsInBuffer
                        Interlocked.Increment(ref _nonBufferNotificationSequence), // notificationSequence
                        EventNotificationType.Unbuffered,    // notificationType
                        1,                              // eventsInNotification
                        0,                              // eventsRemaining
                        1,                              // messagesInNotification
                        0,                              // eventsLostDueToMessageLimit
                        MessageSequenceBase,            // messageSequence
                        out templateError);             // templateError
        }

        internal override void SendMessage(WebBaseEventCollection events,
                            WebEventBufferFlushInfo flushInfo,
                            int eventsInNotification,
                            int eventsRemaining,
                            int messagesInNotification,
                            int eventsLostDueToMessageLimit,
                            int messageSequence,
                            int eventsSent,
                            out bool fatalError) {

            SendMessageInternal(events,
                            flushInfo.LastNotificationUtc,
                            flushInfo.EventsDiscardedSinceLastNotification,
                            flushInfo.EventsInBuffer,
                            flushInfo.NotificationSequence,
                            flushInfo.NotificationType,
                            eventsInNotification,
                            eventsRemaining,
                            messagesInNotification,
                            eventsLostDueToMessageLimit,
                            messageSequence,
                            out fatalError);
        }

        void SendMessageInternal(WebBaseEventCollection events,
                            DateTime lastNotificationUtc,
                            int discardedSinceLastNotification,
                            int eventsInBuffer,
                            int notificationSequence,
                            EventNotificationType notificationType,
                            int eventsInNotification,
                            int eventsRemaining,
                            int messagesInNotification,
                            int eventsLostDueToMessageLimit,
                            int messageSequence,
                            out bool fatalError) {

            using (MailMessage msg = GetMessage()) {

                msg.Subject = GenerateSubject(notificationSequence, messageSequence, events, events.Count);

                GenerateMessageBody(
                            msg,
                            events,
                            lastNotificationUtc,
                            discardedSinceLastNotification,
                            eventsInBuffer,
                            notificationSequence,
                            notificationType,
                            eventsInNotification,
                            eventsRemaining,
                            messagesInNotification,
                            eventsLostDueToMessageLimit,
                            messageSequence,
                            out fatalError);

                SendMail(msg);
            }
        }

        public static MailEventNotificationInfo  CurrentNotification   {
            get {
                return s_currentNotification.Value;
            }
        }
    }

    public sealed class MailEventNotificationInfo {
        WebBaseEventCollection  _events;
        DateTime                _lastNotificationUtc;
        int                     _discardedSinceLastNotification;
        int                     _eventsInBuffer;
        int                     _notificationSequence;
        EventNotificationType   _notificationType;
        int                     _eventsInNotification;
        int                     _eventsRemaining;
        int                     _messagesInNotification;
        int                     _eventsLostDueToMessageLimit;
        int                     _messageSequence;
        MailMessage             _msg;

        internal MailEventNotificationInfo(
                            MailMessage msg,
                            WebBaseEventCollection events,
                            DateTime lastNotificationUtc,
                            int discardedSinceLastNotification,
                            int eventsInBuffer,
                            int notificationSequence,
                            EventNotificationType notificationType,
                            int eventsInNotification,
                            int eventsRemaining,
                            int messagesInNotification,
                            int eventsLostDueToMessageLimit,
                            int messageSequence) {
            _events = events;
            _lastNotificationUtc = lastNotificationUtc;
            _discardedSinceLastNotification = discardedSinceLastNotification;
            _eventsInBuffer = eventsInBuffer;
            _notificationSequence = notificationSequence;
            _notificationType = notificationType;
            _eventsInNotification = eventsInNotification;
            _eventsRemaining = eventsRemaining  ;
            _messagesInNotification = messagesInNotification;
            _eventsLostDueToMessageLimit = eventsLostDueToMessageLimit;
            _messageSequence = messageSequence;
            _msg = msg;
        }

        public WebBaseEventCollection Events {
            get { return _events; }
        }

        public EventNotificationType NotificationType {
            get { return _notificationType; }
        }

        public int EventsInNotification {
            get { return _eventsInNotification; }
        }

        public int EventsRemaining {
            get { return _eventsRemaining; }
        }

        public int MessagesInNotification {
            get { return _messagesInNotification; }
        }

        public int EventsInBuffer {
            get { return _eventsInBuffer; }
        }

        public int EventsDiscardedByBuffer {
            get { return _discardedSinceLastNotification; }
        }

        public int EventsDiscardedDueToMessageLimit {
            get { return _eventsLostDueToMessageLimit; }
        }

        public int NotificationSequence {
            get { return _notificationSequence; }
        }

        public int MessageSequence {
            get { return _messageSequence; }
        }

        public DateTime LastNotificationUtc   {
            get { return _lastNotificationUtc; }
        }

        public MailMessage Message {
            get { return _msg; }
        }
    }
}
