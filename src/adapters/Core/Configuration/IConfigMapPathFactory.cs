// From the 4.8 reference source (Configuration/IConfigMapPathFactory.cs). Kept in the adapters assembly (System.Web forwards it) because
// IApplicationHost.GetConfigMapPathFactory, also here, returns it.
#nullable disable
//------------------------------------------------------------------------------
// <copyright file="IConfigMapPathFactory.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation.  All rights reserved.
// </copyright>
//------------------------------------------------------------------------------

namespace System.Web.Configuration {
    using System;
    using System.Collections;
    using System.Web;
    using System.Web.Configuration;

    //
    // This interface is public and implemented by 
    // the admin tools in IIS 7.  It must not refer to the VirtualPath
    // type
    //
    public interface IConfigMapPathFactory {
        IConfigMapPath Create(string virtualPath, string physicalPath);
    }
}
