// From the 4.8 reference source (Hosting/IApplicationHost.cs). HostingEnvironment.ApplicationHost returns an implementation that
// describes the ASP.NET Core host this application runs in.
#nullable disable

namespace System.Web.Hosting {
    using System.Web.Configuration;

    public interface IApplicationHost {
        string GetVirtualPath();
        String GetPhysicalPath();
        IConfigMapPathFactory GetConfigMapPathFactory();
        IntPtr GetConfigToken();
        String GetSiteName();
        String GetSiteID();
        void MessageReceived();
    }

    // The host of this application: its virtual and physical paths and site from the hosting options. 4.8's hosts returned the
    // IIS/ISAPI configuration; there is no IIS configuration map path or config token here (null and IntPtr.Zero).
    internal sealed class AspNetCoreApplicationHost : IApplicationHost {
        public string GetVirtualPath() => HostingEnvironment.ApplicationVirtualPath;
        public string GetPhysicalPath() => HostingEnvironment.ApplicationPhysicalPath;
        public IConfigMapPathFactory GetConfigMapPathFactory() => null;
        public IntPtr GetConfigToken() => IntPtr.Zero;
        public string GetSiteName() => HostingEnvironment.SiteName;
        public string GetSiteID() => "1";
        public void MessageReceived() => HostingEnvironment.MessageReceived();
    }
}
