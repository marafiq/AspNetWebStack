// Ported from the 4.8 reference source (Configuration/CustomWebEventKey.cs): a key of the <healthMonitoring> rule cache for custom events.
#nullable disable
//------------------------------------------------------------------------------
// <copyright file="CustomWebEventKey.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation.  All rights reserved.
// </copyright>
//------------------------------------------------------------------------------

namespace System.Web.Configuration
{
    internal class CustomWebEventKey {
        internal Type   _type;
        internal int    _eventCode;

        internal CustomWebEventKey(Type eventType, int eventCode) {
            _type = eventType;
            _eventCode = eventCode;
        }
    }
}
