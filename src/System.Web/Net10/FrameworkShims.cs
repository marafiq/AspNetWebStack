// Replacements for .NET Framework members whose .NET 10 versions behave differently in a hosted web app.
// The host redirects calls to them when it loads an application or library assembly from bin (Mvc6.Host/BinLoader.cs).
using System.ComponentModel;
using System.Web.Hosting;

namespace System.Web.Net10
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static class FrameworkShims
    {
        // 4.8 gives every ASP.NET app domain PrivateBinPath "bin", so RelativeSearchPath is "bin" (library scanners such as
        // Ninject, Castle Windsor and StructureMap combine it with BaseDirectory to find the bin folder). .NET 10 always returns null.
        // An app built for net10.0 keeps its assemblies next to the program instead, so the path is the one from the root to there.
        public static string AppDomain_get_RelativeSearchPath(AppDomain domain) =>
            HostingEnvironment.IsHosted ? BinRelativeToRoot : domain.RelativeSearchPath;

        static string BinRelativeToRoot
        {
            get
            {
                var root = HostingEnvironment.ApplicationPhysicalPath;
                var bin = System.Web.HttpRuntime.BinDirectory;
                if (string.IsNullOrEmpty(root) || string.IsNullOrEmpty(bin)) return "bin";
                var rel = System.IO.Path.GetRelativePath(root, bin).TrimEnd('/', '\\');
                return rel.Length == 0 ? "." : rel;
            }
        }

        // AppDomainSetup members .NET 10 removed, with the values 4.8 gave an ASP.NET app domain.
        public static string AppDomainSetup_get_ShadowCopyFiles(AppDomainSetup setup) => HostingEnvironment.IsHosted ? "true" : "false";
        public static string AppDomainSetup_get_PrivateBinPath(AppDomainSetup setup) => HostingEnvironment.IsHosted ? BinRelativeToRoot : null;
        public static string AppDomainSetup_get_PrivateBinPathProbe(AppDomainSetup setup) => HostingEnvironment.IsHosted ? "*" : null;
        public static string AppDomainSetup_get_ConfigurationFile(AppDomainSetup setup) =>
            HostingEnvironment.IsHosted ? System.IO.Path.Combine(HostingEnvironment.ApplicationPhysicalPath, "web.config") : null;
        public static string AppDomainSetup_get_ApplicationName(AppDomainSetup setup) => AppDomain.CurrentDomain.FriendlyName;
        public static string AppDomainSetup_get_CachePath(AppDomainSetup setup) => HostingEnvironment.IsHosted ? System.Web.HttpRuntime.CodegenDir : null;
        public static string AppDomainSetup_get_DynamicBase(AppDomainSetup setup) => HostingEnvironment.IsHosted ? System.Web.HttpRuntime.CodegenDir : null;
        public static string AppDomainSetup_get_ShadowCopyDirectories(AppDomainSetup setup) => HostingEnvironment.IsHosted ? System.Web.HttpRuntime.BinDirectory.TrimEnd('/', '\\') : null;
        public static bool AppDomain_get_ShadowCopyFiles(AppDomain domain) => HostingEnvironment.IsHosted;

        // Libraries that load assemblies in a throwaway app domain (Ninject's module loader, some plugin scanners) do the work in
        // the one domain .NET 10 has: CreateDomain hands back the current domain and Unload of it does nothing.
        public static System.Security.Policy.Evidence AppDomain_get_Evidence(AppDomain domain) => null; // .NET 10 has no evidence-based security; the constructor throws on non-Windows.
        public static AppDomain AppDomain_CreateDomain(string friendlyName) => AppDomain.CurrentDomain;
        public static AppDomain AppDomain_CreateDomain(string friendlyName, System.Security.Policy.Evidence securityInfo) => AppDomain.CurrentDomain;
        public static AppDomain AppDomain_CreateDomain(string friendlyName, System.Security.Policy.Evidence securityInfo, AppDomainSetup info) => AppDomain.CurrentDomain;
        public static AppDomain AppDomain_CreateDomain(string friendlyName, System.Security.Policy.Evidence securityInfo, string appBasePath, string appRelativeSearchPath, bool shadowCopyFiles) => AppDomain.CurrentDomain;
        public static void AppDomain_Unload(AppDomain domain)
        {
            if (domain == AppDomain.CurrentDomain) return;
            AppDomain.Unload(domain);
        }

        // System.Runtime.Remoting.Messaging.CallContext, which .NET 10 does not have (Glimpse, log4net, older IoC containers use it).
        // As in 4.8: logical data flows with the execution context (here AsyncLocal, copy-on-write); "illogical" data stays on the
        // thread; GetData looks at logical data first; HostContext is the current HttpContext, which 4.8 kept there.
        static readonly System.Threading.AsyncLocal<System.Collections.Immutable.ImmutableDictionary<string, object>> s_logical = new();
        [ThreadStatic] static System.Collections.Generic.Dictionary<string, object> t_illogical;
        [ThreadStatic] static object t_hostContext;

        public static object CallContext_LogicalGetData(string name) =>
            s_logical.Value is { } d && d.TryGetValue(name, out var v) ? v : null;
        public static void CallContext_LogicalSetData(string name, object data) =>
            s_logical.Value = (s_logical.Value ?? System.Collections.Immutable.ImmutableDictionary.Create<string, object>(StringComparer.Ordinal)).SetItem(name, data);
        public static object CallContext_GetData(string name) =>
            CallContext_LogicalGetData(name) ?? (t_illogical != null && t_illogical.TryGetValue(name, out var v) ? v : null);
        public static void CallContext_SetData(string name, object data) => (t_illogical ??= new(StringComparer.Ordinal))[name] = data;
        public static void CallContext_FreeNamedDataSlot(string name)
        {
            if (s_logical.Value is { } d && d.ContainsKey(name)) s_logical.Value = d.Remove(name);
            t_illogical?.Remove(name);
        }
        public static object CallContext_get_HostContext() => (object)System.Web.HttpContext.Current ?? t_hostContext;
        public static void CallContext_set_HostContext(object value)
        {
            if (value is System.Web.HttpContext context) System.Web.HttpContext.Current = context;
            else t_hostContext = value;
        }

        // Called by the host around the PreApplicationStart methods (0 = before, 1 = during, 2 = after), as 4.8's BuildManager tracks it.
        public static void SetPreStartInitStage(int stage) => System.Web.Compilation.BuildManager.PreStartInitStage = (System.Web.Compilation.PreStartInitStage)stage;
        internal static bool CanInitializeDefaultProvider =>
            !HostingEnvironment.IsHosted || System.Web.Compilation.BuildManager.PreStartInitStage == System.Web.Compilation.PreStartInitStage.AfterPreStartInit;
    }
}
