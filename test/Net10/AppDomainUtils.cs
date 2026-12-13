// .NET 10 version of the MVC 5.3 test helper. .NET 10 has one AppDomain per process, so the
// "separate AppDomain" runs inline; the test assemblies run serially (see xunit.runner.json)
// and the static state that a separate AppDomain would have discarded is reset afterwards.
using System.Reflection;

namespace System.Web.WebPages.TestUtils
{
    public static class AppDomainUtils
    {
        private static readonly object Gate = new object();

        public static void RunInSeparateAppDomain(Action action)
        {
            lock (Gate)
            {
                var keys = new[] { ".appDomain", ".appId", ".appPath", ".appVPath", ".domainId" };
                var saved = new object[keys.Length];
                for (int i = 0; i < keys.Length; i++) saved[i] = AppDomain.CurrentDomain.GetData(keys[i]);
                var savedContext = HttpContext.Current;
                var savedHost = HostingField.GetValue(null);
                var savedScope = ScopeState.Save();
                try { action(); }
                finally
                {
                    for (int i = 0; i < keys.Length; i++) AppDomain.CurrentDomain.SetData(keys[i], saved[i]);
                    WebUtils.RestoreHttpRuntime();
                    // A hosting environment the action created (new HostingEnvironment()) went away with 4.8's AppDomain.
                    HostingField.SetValue(null, savedHost);
                    HttpContext.Current = savedContext;
                    savedScope();
                }
            }
        }

        public static void RunInSeparateAppDomain(AppDomainSetup setup, Action action) => RunInSeparateAppDomain(action);

        private static readonly FieldInfo HostingField = typeof(HttpRuntime).Assembly.GetType("System.Web.Hosting.HostingEnvironmentAccessor", throwOnError: true)
            .GetField("_current", BindingFlags.Static | BindingFlags.NonPublic);

        // WebPages' ScopeStorage (application-wide settings such as ValidationMessageElement) lived in the discarded AppDomain too.
        private static class ScopeState
        {
            private static readonly Type ScopeStorage = Type.GetType("System.Web.WebPages.Scope.ScopeStorage, System.Web.WebPages", throwOnError: false);

            public static Action Save()
            {
                if (ScopeStorage == null) return () => { };
                var providerProperty = ScopeStorage.GetProperty("CurrentProvider");
                var provider = providerProperty.GetValue(null);
                var global = (System.Collections.Generic.IDictionary<object, object>)ScopeStorage.GetProperty("GlobalScope").GetValue(null);
                var entries = new System.Collections.Generic.Dictionary<object, object>();
                foreach (var e in global) entries[e.Key] = e.Value;
                return () =>
                {
                    providerProperty.SetValue(null, provider);
                    foreach (var e in new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<object, object>>(global))
                        if (!entries.ContainsKey(e.Key)) global.Remove(e.Key);
                    foreach (var e in entries)
                        if (!global.TryGetValue(e.Key, out var now) || !Equals(now, e.Value)) global[e.Key] = e.Value;
                };
            }
        }

        public static void SetPreAppStartStage()
        {
            SetAppData();
        }

        public static void SetAppData()
        {
            var appdomain = AppDomain.CurrentDomain;
            appdomain.SetData(".appDomain", "*");
            appdomain.SetData(".appId", "appId");
            appdomain.SetData(".appPath", "appPath");
            appdomain.SetData(".appVPath", "/WebSite1");
            appdomain.SetData(".domainId", "1");
        }
    }
}
