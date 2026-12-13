// Ported from the 4.8 reference source (Management/IisTraceWebEventProvider.cs). 4.8 handed each event to IIS 7's
// tracing (failed request tracing) through the worker request. There is no IIS trace on .NET 10, so ProcessEvent drops
// the event, and the constructor no longer requires the IIS 7 integrated pipeline.
#nullable disable
//------------------------------------------------------------------------------
// <copyright file="IisTraceWebEventProvider.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation.  All rights reserved.
// </copyright>
//------------------------------------------------------------------------------

namespace System.Web.Management {
    using System.Collections.Specialized;

    public sealed class IisTraceWebEventProvider  : WebEventProvider {

        public IisTraceWebEventProvider() {
        }

        public override void Initialize(string name, NameValueCollection config)
        {
            Debug.Trace("IisTraceWebEventProvider", "Initializing: name=" + name);
            base.Initialize(name, config);

            ProviderUtil.CheckUnrecognizedAttributes(config, name);
        }

        public override void ProcessEvent(WebBaseEvent eventRaised)
        {
            // 4.8: context.WorkerRequest.RaiseTraceEvent(eventRaised). No IIS trace here: the event is dropped.
        }

        public override void Flush() {
        }

        public override void Shutdown() {
        }
    }
}
