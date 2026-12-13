// The <system.net><mailSettings><smtp> settings of the application's web.config files. On 4.8 System.Net.Mail.SmtpClient read
// them itself; .NET 10's SmtpClient has no configuration support, so the mail web event providers apply them here.
#nullable disable

namespace System.Web.Management {
    using System;
    using System.IO;
    using System.Net;
    using System.Net.Mail;
    using System.Web.Configuration;
    using System.Xml.Linq;

    internal static class SmtpSettings {

        // The nearest <smtp> element, searching the application's web.config files from the root down (the deepest wins).
        static XElement FindSmtpElement() {
            XElement found = null;
            try {
                foreach (string file in WebConfigurationManager.Chain("~/")) {
                    XDocument doc = XDocument.Load(file);
                    XElement smtp = doc.Root?.Element("system.net")?.Element("mailSettings")?.Element("smtp");
                    if (smtp != null) {
                        found = smtp;
                    }
                }
            }
            catch (Exception e) when (e is IOException || e is System.Xml.XmlException || e is UnauthorizedAccessException) {
            }
            return found;
        }

        internal static string DefaultFrom {
            get { return (string)FindSmtpElement()?.Attribute("from"); }
        }

        internal static SmtpClient CreateClient() {
            SmtpClient client = new SmtpClient();
            XElement smtp = FindSmtpElement();
            if (smtp == null) {
                return client;
            }

            string method = (string)smtp.Attribute("deliveryMethod");
            if (!String.IsNullOrEmpty(method) && Enum.TryParse(method, true, out SmtpDeliveryMethod deliveryMethod)) {
                client.DeliveryMethod = deliveryMethod;
            }

            string pickup = (string)smtp.Element("specifiedPickupDirectory")?.Attribute("pickupDirectoryLocation");
            if (!String.IsNullOrEmpty(pickup)) {
                client.PickupDirectoryLocation = pickup;
            }

            XElement network = smtp.Element("network");
            if (network != null) {
                string host = (string)network.Attribute("host");
                if (!String.IsNullOrEmpty(host)) {
                    client.Host = host;
                }
                if (Int32.TryParse((string)network.Attribute("port"), out int port)) {
                    client.Port = port;
                }
                if (Boolean.TryParse((string)network.Attribute("enableSsl"), out bool ssl)) {
                    client.EnableSsl = ssl;
                }
                if (Boolean.TryParse((string)network.Attribute("defaultCredentials"), out bool defaultCredentials) && defaultCredentials) {
                    client.UseDefaultCredentials = true;
                }
                else {
                    string user = (string)network.Attribute("userName");
                    if (!String.IsNullOrEmpty(user)) {
                        client.Credentials = new NetworkCredential(user, (string)network.Attribute("password"), (string)network.Attribute("domain"));
                    }
                }
                string targetName = (string)network.Attribute("targetName");
                if (!String.IsNullOrEmpty(targetName)) {
                    client.TargetName = targetName;
                }
            }
            return client;
        }
    }

    // Account names that 4.8 read from the Windows tokens of the worker process and the current thread.
    internal static class WebEventIdentity {
        internal static string ProcessAccountName {
            get {
                if (OperatingSystem.IsWindows()) {
                    try {
                        return System.Security.Principal.WindowsIdentity.GetCurrent().Name;
                    }
                    catch (Exception) {
                    }
                }
                return String.IsNullOrEmpty(Environment.UserDomainName) || Environment.UserDomainName == Environment.MachineName
                    ? Environment.UserName
                    : Environment.UserDomainName + "\\" + Environment.UserName;
            }
        }

        // The thread runs as the process account: .NET 10 has no ASP.NET impersonation.
        internal static string ThreadAccountName {
            get { return ProcessAccountName; }
        }
    }
}
