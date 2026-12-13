// From the 4.8 reference source (Configuration/IConfigMapPath.cs). Kept in the adapters assembly (System.Web forwards it) because
// IApplicationHost.GetConfigMapPathFactory, also here, returns it.
#nullable disable
//------------------------------------------------------------------------------
// <copyright file="IConfigMapPath.cs" company="Microsoft">
//     Copyright (c) Microsoft Corporation.  All rights reserved.
// </copyright>
//------------------------------------------------------------------------------
namespace System.Web.Configuration {
    using System;
    using System.Collections;
    using System.Web;
    using System.Web.Configuration;

    //
    // Note: this interface is public in IIS 7
    // and is implemented by the IIS admin tools.  It cannot
    // therefore refer to VirtualPath, which is internal
    //
    public interface IConfigMapPath {
        string  GetMachineConfigFilename();

        string  GetRootWebConfigFilename();

        void    GetPathConfigFilename(
                    string siteID, 
                    string path,
                    out string directory,
                    out string baseName);

        // The default ID should not be localizable, and must be unique
        void GetDefaultSiteNameAndID(out string siteName, out string siteID);

        // The siteID must be unique - no two sites share the same id
        // Many sites may share the same site name
        // Match the siteID first, then the name if no siteID match
        void ResolveSiteArgument(string siteArgument, out string siteName, out string siteID);

        string  MapPath(string siteID, string path);

        string GetAppPathForPath(string siteID, string path);
    }

}


