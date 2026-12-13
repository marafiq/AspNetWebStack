// The API of 4.8's WmiWebEventProvider (Management/wmiprovider.cs), which raised each event as a WMI event through the
// native ASP.NET WMI provider. WMI event raising is not available on .NET 10: Initialize throws PlatformNotSupportedException,
// so a <healthMonitoring> rule that uses this provider fails when the providers are created, as a missing provider would.
#nullable disable

namespace System.Web.Management {
    using System.Collections.Specialized;

    public class WmiWebEventProvider : WebEventProvider {
        internal const string NotSupportedMessage =
            "WmiWebEventProvider is not supported on .NET: it raises WMI events through the native ASP.NET WMI provider, which does not exist here. Use EventLogWebEventProvider, TraceWebEventProvider, a mail provider or a custom WebEventProvider in <healthMonitoring><providers>.";

        public override void Initialize(string name, NameValueCollection config)
        {
            Debug.Trace("WmiWebEventProvider", "Initializing: name=" + name);
            throw new PlatformNotSupportedException(NotSupportedMessage);
        }

        public override void ProcessEvent(WebBaseEvent eventRaised)
        {
            throw new PlatformNotSupportedException(NotSupportedMessage);
        }

        public override void Flush() {
        }

        public override void Shutdown() {
        }
    }
}
