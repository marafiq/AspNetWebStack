// .NET 10 version of the MVC 5.3 test helper: sets the hosting environment that HttpRuntime reads.
using System.IO;
using System.Reflection;
using Microsoft.AspNetCore.SystemWebAdapters;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace System.Web.WebPages.TestUtils
{
    public static class WebUtils
    {
        private static IDisposable _current;

        public static IDisposable CreateHttpRuntime(string appVPath, string appPath = null)
        {
            RestoreHttpRuntime();
            var vpath = string.IsNullOrEmpty(appVPath) ? "/" : appVPath.EndsWith("/") ? appVPath : appVPath + "/";
            var options = Options.Create(new SystemWebAdaptersOptions
            {
                AppDomainAppVirtualPath = vpath,
                ApplicationVirtualPath = vpath,
                AppDomainAppPath = appPath != null ? Path.GetFullPath(appPath) : Path.GetTempPath(),
                ApplicationID = "test",
            });
            var services = new ServiceCollection().BuildServiceProvider();
            var type = typeof(HttpRuntime).Assembly.GetType("System.Web.Hosting.HostingEnvironmentAccessor", throwOnError: true);
            _current = (IDisposable)Activator.CreateInstance(type, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, new object[] { services, options }, null);
            return new DisposableAction(RestoreHttpRuntime);
        }

        internal static void RestoreHttpRuntime()
        {
            var c = _current;
            _current = null;
            c?.Dispose();
        }

        private class DisposableAction : IDisposable
        {
            private Action _action;
            public DisposableAction(Action action) { _action = action ?? throw new ArgumentNullException("action"); }
            public void Dispose() { var a = _action; _action = null; a?.Invoke(); }
        }
    }
}
