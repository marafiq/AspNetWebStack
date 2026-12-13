// The application's <system.web><browserCaps> sections, evaluated with HttpCapabilitiesSectionHandler like 4.8's
// RuntimeConfig.GetAppConfig().BrowserCaps. The configuration system shows browserCaps as a DefaultSection (see SystemWebConfig),
// so the web.config files are read here directly, root first, each section inheriting from the one above.
// The root plays 4.8's machine.config section: <result type="System.Web.HttpBrowserCapabilities" />.
#nullable disable

namespace System.Web.Configuration {
    using System;
    using System.Xml;

    internal static class BrowserCapsProviderConfig {
        static readonly object s_lock = new object();
        static HttpCapabilitiesDefaultProvider s_appConfig;

        internal static HttpCapabilitiesDefaultProvider GetAppConfig() {
            HttpCapabilitiesDefaultProvider config = s_appConfig;
            if (config != null) {
                return config;
            }
            if (System.Web.Hosting.HostingEnvironment.ApplicationPhysicalPath == null) {
                // No application yet (and nothing to cache): 4.8's machine.config section alone.
                return null;
            }
            lock (s_lock) {
                if (s_appConfig == null) {
                    var root = new HttpCapabilitiesDefaultProvider((HttpCapabilitiesDefaultProvider)null);
                    root.ResultType = typeof(HttpBrowserCapabilities);
                    root.UserAgentCacheKeyLength = 64;
                    HttpCapabilitiesDefaultProvider current = root;
                    var handler = new HttpCapabilitiesSectionHandler();
                    foreach (string file in WebConfigurationManager.Chain("~/")) {
                        var doc = new XmlDocument();
                        doc.Load(file);
                        foreach (XmlNode systemWeb in doc.DocumentElement?.SelectNodes("system.web") ?? EmptyNodes) {
                            foreach (XmlNode section in systemWeb.SelectNodes("browserCaps")) {
                                current = (HttpCapabilitiesDefaultProvider)handler.Create(current, null, section.CloneNode(true));
                            }
                        }
                    }
                    s_appConfig = current;
                }
                return s_appConfig;
            }
        }

        static readonly XmlNodeList EmptyNodes = new XmlDocument().ChildNodes;

        // Request.Browser's provider when no HttpCapabilitiesBase.BrowserCapabilitiesProvider is set: the type named by
        // <browserCaps provider="...">, else the <browserCaps> evaluator when it names a <result type> of its own; otherwise
        // null, and Request.Browser uses the built-in browser definitions directly.
        internal static HttpCapabilitiesProvider GetConfiguredProvider() {
            if (System.Web.Hosting.HostingEnvironment.ApplicationPhysicalPath == null) {
                return null;
            }
            HttpCapabilitiesDefaultProvider config = GetAppConfig();
            HttpCapabilitiesProvider provider = config.BrowserCapabilitiesProvider;
            if (provider != null) {
                return provider;
            }
            if (config.ResultType != null && config.ResultType != typeof(HttpBrowserCapabilities)) {
                return config;
            }
            return null;
        }
    }
}
