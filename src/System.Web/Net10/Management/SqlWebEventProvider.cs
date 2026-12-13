// 4.8's SqlWebEventProvider (Management/SqlWebEventProvider.cs): its public API and its Initialize (the settings 4.8 read
// and the checks it made). Writing events to the aspnet_WebEvent_Events table needs a SQL Server data provider
// (System.Data.SqlClient / Microsoft.Data.SqlClient), which this System.Web does not depend on: ProcessEvent (unbuffered) and
// ProcessEventFlush throw PlatformNotSupportedException, which WebBaseEvent.Raise reports to System.Diagnostics.Trace as it
// reports any provider failure. The 4.8 check that an explicit connection string does not use integrated security is dropped.
#nullable disable

namespace System.Web.Management {
    using System.Collections.Specialized;
    using System.Configuration;
    using System.Globalization;
    using System.Web.Configuration;

    public class SqlWebEventProvider : BufferedWebEventProvider, IInternalWebEventProvider {
        internal const string NotSupportedMessage =
            "SqlWebEventProvider needs a SQL Server data provider, which System.Web on .NET 10 does not include. Use EventLogWebEventProvider, TraceWebEventProvider, a mail provider or a custom WebEventProvider in <healthMonitoring><providers>.";

        const int       SQL_MAX_NTEXT_SIZE = 1073741823;
        const int       NO_LIMIT = -1;

        string          _sqlConnectionString;
        int             _maxEventDetailsLength = NO_LIMIT;
        int             _commandTimeout = -1;

        protected internal SqlWebEventProvider() { }

        public override void Initialize(string name, NameValueCollection config) {

            Debug.Trace("SqlWebEventProvider", "Initializing: name=" + name);
            string  temp = null;

            ProviderUtil.GetAndRemoveStringAttribute(config, "connectionStringName", name, ref temp);
            ProviderUtil.GetAndRemoveStringAttribute(config, "connectionString", name, ref _sqlConnectionString);
            if (!String.IsNullOrEmpty(temp)) {
                if (!String.IsNullOrEmpty(_sqlConnectionString)) {
                    throw new ConfigurationErrorsException(SR.GetString(SR.Only_one_connection_string_allowed));
                }

                _sqlConnectionString = WebConfigurationManager.ConnectionStrings[temp]?.ConnectionString;
                if (_sqlConnectionString == null || _sqlConnectionString.Length < 1) {
                    throw new ConfigurationErrorsException(SR.GetString(SR.Connection_string_not_found, temp));
                }
            }

            if (String.IsNullOrEmpty(_sqlConnectionString)) {
                throw new ConfigurationErrorsException(SR.GetString(SR.Must_specify_connection_string_or_name, temp));
            }

            ProviderUtil.GetAndRemovePositiveOrInfiniteAttribute(config, "maxEventDetailsLength", name, ref _maxEventDetailsLength);
            if (_maxEventDetailsLength == ProviderUtil.Infinite) {
                _maxEventDetailsLength = NO_LIMIT;
            }
            else if (_maxEventDetailsLength > SQL_MAX_NTEXT_SIZE) {
                throw new ConfigurationErrorsException(SR.GetString(SR.Invalid_max_event_details_length, name, _maxEventDetailsLength.ToString(CultureInfo.CurrentCulture)));
            }

            ProviderUtil.GetAndRemovePositiveAttribute(config, "commandTimeout", name, ref _commandTimeout);

            base.Initialize(name, config);
        }

        public override void ProcessEventFlush(WebEventBufferFlushInfo flushInfo) {
            throw new PlatformNotSupportedException(NotSupportedMessage);
        }

        public override void ProcessEvent(WebBaseEvent eventRaised)
        {
            if (UseBuffering) {
                base.ProcessEvent(eventRaised);
            }
            else {
                throw new PlatformNotSupportedException(NotSupportedMessage);
            }
        }

        protected virtual void EventProcessingComplete(WebBaseEventCollection raisedEvents) {
        }

        public override void Shutdown() {
            try {
                Flush();
            }
            finally {
                base.Shutdown();
            }
        }
    }
}
