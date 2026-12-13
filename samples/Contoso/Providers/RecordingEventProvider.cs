using System.Collections.Generic;
using System.Web.Management;

namespace Contoso.Providers
{
    // Health monitoring provider that keeps the events it receives, for the checks.
    public class RecordingEventProvider : WebEventProvider
    {
        public static readonly List<WebBaseEvent> Events = new List<WebBaseEvent>();
        public override void ProcessEvent(WebBaseEvent raisedEvent) { lock (Events) Events.Add(raisedEvent); }
        public override void Flush() { }
        public override void Shutdown() { }
    }

    public class ContosoEvent : WebBaseEvent
    {
        public ContosoEvent(string message, object source) : base(message, source, WebEventCodes.WebExtendedBase + 7) { }
    }
}
