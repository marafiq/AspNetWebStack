// Ported from the 4.8 reference source (Management/EventlogProvider.cs). 4.8 reported through native code to the Windows event log
// with the ASP.NET message file's event ids; here, on Windows, the formatted event text goes to the Application log through
// System.Diagnostics.EventLog (source '.NET Runtime', event id 1000). On other operating
// systems there is no event log and ProcessEvent drops the event (no exception).
#nullable disable
//------------------------------------------------------------------------------
// <copyright file="EventlogProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation.  All rights reserved.
// </copyright>
//------------------------------------------------------------------------------

namespace System.Web.Management {
    using System.Configuration;
    using System.Configuration.Provider;
    using System.Collections.Specialized;
    using System.Security.Principal;
    using System.Globalization;
    using System.Collections;
    using System.Web.UI;
    using System.Text;
    using System.Diagnostics;

    ////////////
    // Events
    ////////////

    public sealed class EventLogWebEventProvider : WebEventProvider, IInternalWebEventProvider {

        const int    EventLogParameterMaxLength = 30 * 1024 - 2;
        const string _truncateWarning = "...";
        int          _maxTruncatedParamLen;

        internal EventLogWebEventProvider() { }

        public override void Initialize(string name, NameValueCollection config)
        {
            Debug.Trace("WebEventLogEventProvider", "Initializing: name=" + name);

            _maxTruncatedParamLen = EventLogParameterMaxLength - _truncateWarning.Length;

            base.Initialize(name, config);

            ProviderUtil.CheckUnrecognizedAttributes(config, name);
        }

        void AddBasicDataFields(ArrayList dataFields, WebBaseEvent eventRaised) {
            WebApplicationInformation       appInfo = WebBaseEvent.ApplicationInformation;

            // Data contained in WebBaseEvent
            dataFields.Add(eventRaised.EventCode.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(eventRaised.Message);
            dataFields.Add(eventRaised.EventTime.ToString());
            dataFields.Add(eventRaised.EventTimeUtc.ToString());
            dataFields.Add(eventRaised.EventID.ToString("N", CultureInfo.InstalledUICulture));
            dataFields.Add(eventRaised.EventSequence.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(eventRaised.EventOccurrence.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(eventRaised.EventDetailCode.ToString(CultureInfo.InstalledUICulture));

            dataFields.Add(appInfo.ApplicationDomain);
            dataFields.Add(appInfo.TrustLevel);
            dataFields.Add(appInfo.ApplicationVirtualPath);
            dataFields.Add(appInfo.ApplicationPath);
            dataFields.Add(appInfo.MachineName);

            if (eventRaised.IsSystemEvent) {
                dataFields.Add(null);   // custom event details
            }
            else {
                WebEventFormatter   formatter = new WebEventFormatter();
                eventRaised.FormatCustomEventDetails(formatter);
                dataFields.Add(formatter.ToString());
            }
        }

        void AddWebProcessInformationDataFields(ArrayList dataFields, WebProcessInformation     processEventInfo) {
            dataFields.Add(processEventInfo.ProcessID.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(processEventInfo.ProcessName);
            dataFields.Add(processEventInfo.AccountName);
        }

        void AddWebRequestInformationDataFields(ArrayList dataFields, WebRequestInformation reqInfo) {
            string      user;
            string      authType;
            bool        authed;
            IPrincipal  iprincipal = reqInfo.Principal;

            if (iprincipal == null) {
                user = null;
                authed = false;
                authType = null;
            }
            else {
                IIdentity    id = iprincipal.Identity;

                user = id.Name;
                authed = id.IsAuthenticated;
                authType = id.AuthenticationType;
            }

            dataFields.Add(HttpUtility.UrlDecode(reqInfo.RequestUrl));
            dataFields.Add(reqInfo.RequestPath);
            dataFields.Add(reqInfo.UserHostAddress);
            dataFields.Add(user);
            dataFields.Add(authed.ToString());
            dataFields.Add(authType);
            dataFields.Add(reqInfo.ThreadAccountName);
        }

        void AddWebProcessStatisticsDataFields(ArrayList dataFields, WebProcessStatistics procStats) {
            dataFields.Add(procStats.ProcessStartTime.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(procStats.ThreadCount.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(procStats.WorkingSet.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(procStats.PeakWorkingSet.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(procStats.ManagedHeapSize.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(procStats.AppDomainCount.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(procStats.RequestsExecuting.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(procStats.RequestsQueued.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(procStats.RequestsRejected.ToString(CultureInfo.InstalledUICulture));
        }

        private const int MAX_CHARS_IN_EXCEPTION_MSG = 8000;
        void AddExceptionDataFields(ArrayList dataFields, Exception exception) {
            if (exception == null) {
                dataFields.Add(null);
                dataFields.Add(null);
            }
            else {
                dataFields.Add(exception.GetType().Name);

                // Get the message and stack with all InnerExceptions
                StringBuilder sb = new StringBuilder(1024);
                for(int totalLength = 0; totalLength<MAX_CHARS_IN_EXCEPTION_MSG && exception != null; ) {

                    // Append message
                    // Dev10 720406: ReportEvent treats %N as an insertion string, so we can't include this in the message.
                    string msg =  ReplaceInsertionStringPlaceholders(exception.Message);
                    sb.Append(msg); // Always append full message (shouldn't be too big)

                    totalLength += msg.Length;
                    int remainingSpace = MAX_CHARS_IN_EXCEPTION_MSG - totalLength;

                    if (remainingSpace > 0) {
                        // Append stack if there is space
                        string stackTrace = exception.StackTrace;
                        if (!String.IsNullOrEmpty(stackTrace)) {
                            if (stackTrace.Length > remainingSpace) {
                                stackTrace = stackTrace.Substring(0, remainingSpace);
                            }
                            sb.Append("\n");
                            sb.Append(stackTrace);
                            totalLength += stackTrace.Length + 1;
                        }
                        sb.Append("\n\n");
                        totalLength += 2;
                    }

                    // deal with next InnerException in next iteration
                    exception = exception.InnerException;
                }

                dataFields.Add(sb.ToString());
             }
        }

        void AddWebThreadInformationDataFields(ArrayList dataFields, WebThreadInformation threadInfo) {
            dataFields.Add(threadInfo.ThreadID.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(threadInfo.ThreadAccountName);
            dataFields.Add(threadInfo.IsImpersonating.ToString(CultureInfo.InstalledUICulture));
            dataFields.Add(threadInfo.StackTrace);
        }

        void AddViewStateExceptionDataFields(ArrayList dataFields, ViewStateException vse) {
            dataFields.Add(SR.GetString(vse.ShortMessage));
            dataFields.Add(vse.RemoteAddress);
            dataFields.Add(vse.RemotePort);
            dataFields.Add(vse.UserAgent);
            dataFields.Add(vse.PersistedState);
            dataFields.Add(vse.Referer);
            dataFields.Add(vse.Path);
        }

        public override void ProcessEvent(WebBaseEvent eventRaised)
        {
            Debug.Trace("EventLogWebEventProvider", "ProcessEvent: event=" + eventRaised.GetType().Name);

            if (!OperatingSystem.IsWindows()) {
                // No event log outside Windows: the event is dropped.
                return;
            }

            ArrayList       dataFields = new ArrayList(35);
            WebEventType    eventType = WebBaseEvent.WebEventTypeFromWebEvent(eventRaised);

            // !!! IMPORTANT note:
            // The order of fields added to dataFields MUST match that of the fields defined in the events
            // in msg.mc

            AddBasicDataFields(dataFields, eventRaised);

            if (eventRaised is WebManagementEvent) {
                AddWebProcessInformationDataFields(dataFields, ((WebManagementEvent)eventRaised).ProcessInformation);
            }

            if (eventRaised is WebHeartbeatEvent) {
                AddWebProcessStatisticsDataFields(dataFields, ((WebHeartbeatEvent)eventRaised).ProcessStatistics);
            }

            if (eventRaised is WebRequestEvent) {
                AddWebRequestInformationDataFields(dataFields, ((WebRequestEvent)eventRaised).RequestInformation);
            }

            if (eventRaised is WebBaseErrorEvent) {
                AddExceptionDataFields(dataFields, ((WebBaseErrorEvent)eventRaised).ErrorException);
            }

            if (eventRaised is WebAuditEvent) {
                AddWebRequestInformationDataFields(dataFields, ((WebAuditEvent)eventRaised).RequestInformation);
            }

            if (eventRaised is WebRequestErrorEvent) {
                AddWebRequestInformationDataFields(dataFields, ((WebRequestErrorEvent)eventRaised).RequestInformation);
                AddWebThreadInformationDataFields(dataFields, ((WebRequestErrorEvent)eventRaised).ThreadInformation);
            }

            if (eventRaised is WebErrorEvent) {
                AddWebRequestInformationDataFields(dataFields, ((WebErrorEvent)eventRaised).RequestInformation);
                AddWebThreadInformationDataFields(dataFields, ((WebErrorEvent)eventRaised).ThreadInformation);
            }

            if (eventRaised is WebAuthenticationSuccessAuditEvent) {
                dataFields.Add(((WebAuthenticationSuccessAuditEvent)eventRaised).NameToAuthenticate);
            }

            if (eventRaised is WebAuthenticationFailureAuditEvent) {
                dataFields.Add(((WebAuthenticationFailureAuditEvent)eventRaised).NameToAuthenticate);
            }

            if (eventRaised is WebViewStateFailureAuditEvent) {
                AddViewStateExceptionDataFields(dataFields, ((WebViewStateFailureAuditEvent)eventRaised).ViewStateException );
            }

            for (int i = 0; i < dataFields.Count; i++) {
                object field = dataFields[i];

                if (field == null) {
                    continue;
                }

                int len = ((string)field).Length;

                if (len > EventLogParameterMaxLength) {
                    // Truncate it and append a warning message to the end
                    dataFields[i] = ((string)field).Substring(0, _maxTruncatedParamLen) + _truncateWarning;
                }
            }

            WriteToEventLog(eventRaised, eventType, dataFields);
        }

        [System.Runtime.Versioning.SupportedOSPlatform("windows")]
        static void WriteToEventLog(WebBaseEvent eventRaised, WebEventType eventType, ArrayList dataFields) {
            EventLogEntryType entryType;
            switch (eventType) {
                case WebEventType.WEBEVENT_BASE_ERROR_EVENT:
                case WebEventType.WEBEVENT_REQUEST_ERROR_EVENT:
                case WebEventType.WEBEVENT_ERROR_EVENT:
                    entryType = EventLogEntryType.Warning;
                    break;
                case WebEventType.WEBEVENT_FAILURE_AUDIT_EVENT:
                case WebEventType.WEBEVENT_AUTHENTICATION_FAILURE_AUDIT_EVENT:
                case WebEventType.WEBEVENT_VIEWSTATE_FAILURE_AUDIT_EVENT:
                    entryType = EventLogEntryType.FailureAudit;
                    break;
                case WebEventType.WEBEVENT_AUDIT_EVENT:
                case WebEventType.WEBEVENT_SUCCESS_AUDIT_EVENT:
                case WebEventType.WEBEVENT_AUTHENTICATION_SUCCESS_AUDIT_EVENT:
                    entryType = EventLogEntryType.SuccessAudit;
                    break;
                default:
                    entryType = EventLogEntryType.Information;
                    break;
            }

            // 4.8 passed dataFields as insertion strings for the ASP.NET message file; the full event text carries the same data.
            string message = ReplaceInsertionStringPlaceholders(eventRaised.ToString(true, true));
            if (message.Length > EventLogParameterMaxLength) {
                message = message.Substring(0, EventLogParameterMaxLength - _truncateWarning.Length) + _truncateWarning;
            }

            try {
                // The ASP.NET source's message file formats its own event ids from insertion strings, so the text goes out under the
                // runtime's source, whose event 1000 shows the message as written.
                EventLog.WriteEntry(".NET Runtime", message, entryType, 1000);
            }
            catch (Exception e) {
                throw new HttpException(SR.GetString(SR.Event_log_provider_error, e.Message), e);
            }
        }

        public override void Flush() {
        }

        public override void Shutdown() {
        }

        // Dev10 720406: ReportEvent treats %N as an insertion string, so we can't include this in the message.  
        // Instead, we will replace such occurrences with [%]N.
        private static string ReplaceInsertionStringPlaceholders(string s) {
            if (String.IsNullOrEmpty(s)) {
                return s;
            }
            int len = s.Length;
            int maxIndex = len - 1;
            int matches = 0;
            for (int i = 0; i < maxIndex; i++) {
                if (s[i] == '%' && Char.IsDigit(s[i+1])) {
                    matches++;
                } 
            }
            if (matches == 0) {
                return s;
            }
            char[] newChars = new char[len + (2 * matches)];
            int idx = 0;
            for (int i = 0; i < maxIndex; i++) {
                if (s[i] == '%' && Char.IsDigit(s[i+1])) {
                    newChars[idx++] = '[';
                    newChars[idx++] = '%';
                    newChars[idx++] = ']';
                } 
                else {
                    newChars[idx++] = s[i];
                }
            }
            newChars[newChars.Length-1] = s[maxIndex];
            return new String(newChars);
        }
    }

}

