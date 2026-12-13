//------------------------------------------------------------------------------
// <copyright file="ProtocolsConfigurationHandler.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation.  All rights reserved.
// </copyright>
//------------------------------------------------------------------------------

namespace System.Web.Configuration {

    using System.IO;
    using System.Runtime.Serialization.Formatters;
    using System.Threading;
    using System.Runtime.InteropServices;
    using System.ComponentModel;
    using System.Collections;
    using System.Configuration;
    using System.Reflection;
    using System.Security;
    using System.Security.Permissions;
    using System.Globalization;
    using System.Web.Hosting;
    using System.Web.Security;
    using System.Web.Util;
    using System.Xml;

    //
    // Protocols config (machine.config only):
    //
    /*
        <protocols>
            <add
                id="<protocolID>" 
                processHandlerType="<typeName>"
                appDomainHandlerType="<typeName>"
                [validate="false"]
            />
            ...
        </protocols>
    */
    //
    public sealed class ProtocolsConfigurationHandler : IConfigurationSectionHandler {

        public ProtocolsConfigurationHandler() {
        }

        public object Create(Object parent, Object configContextObj, XmlNode section) {
            // can be called from client config ( default app domain)
            Debug.Assert(parent == null, "<protocols> config is only allowed in machine.config");
            return new ProtocolsConfiguration(section);
        }
    }

    // 4.8's ProtocolsConfiguration: the <add id processHandlerType appDomainHandlerType validate> entries of the section. 4.8 used
    // them to start IIS WAS protocol listeners; here they are only read.
    internal sealed class ProtocolsConfiguration {
        private readonly Hashtable _protocolEntries = new Hashtable();

        internal ProtocolsConfiguration(XmlNode section) {
            foreach (XmlNode child in section.ChildNodes) {
                if (child.NodeType == XmlNodeType.Comment || child.NodeType == XmlNodeType.Whitespace) continue;
                if (child.NodeType != XmlNodeType.Element)
                    throw new ConfigurationErrorsException(SR.GetString(SR.Config_base_unrecognized_element), child);
                if (child.Name != "add")
                    throw new ConfigurationErrorsException(SR.GetString(SR.Config_base_unrecognized_element), child);
                string id = child.Attributes["id"]?.Value;
                if (string.IsNullOrEmpty(id))
                    throw new ConfigurationErrorsException(SR.GetString(SR.Config_base_required_attribute_missing, "id"), child);
                _protocolEntries[id] = new string[] { child.Attributes["processHandlerType"]?.Value, child.Attributes["appDomainHandlerType"]?.Value };
            }
        }
    }
}


