using System;
using System.Security.Principal;
using System.Web;
using System.Web.Security;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;

namespace Contoso
{
    public class MvcApplication : HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            GlobalFilters.Filters.Add(new HandleErrorAttribute());
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
            System.Web.Hosting.HostingEnvironment.RegisterObject(new ShutdownWatcher());
        }

        // The classic way modules and global.asax hook async pipeline work (OWIN uses the same API).
        public override void Init()
        {
            base.Init();
            var helper = new EventHandlerTaskAsyncHelper(async (sender, e) =>
            {
                await System.Threading.Tasks.Task.Delay(5);
                ((HttpApplication)sender).Context.Response.AppendHeader("X-Async-BeginRequest", "done");
            });
            AddOnBeginRequestAsync(helper.BeginEventHandler, helper.EndEventHandler);
        }

        // Runs once when the site shuts down, after registered objects are stopped.
        protected void Application_End()
        {
            ShutdownWatcher.Log("Application_End");
        }

        // An error thrown by a request event goes through Application_Error, then the error page, as on 4.8.
        public static string LastAppError = "";

        protected void Application_BeginRequest(object sender, EventArgs e)
        {
            if (Request.Path.StartsWith("/Platform/FailEarly", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("failed in BeginRequest");
        }

        protected void Application_Error(object sender, EventArgs e)
        {
            var error = Server.GetLastError();
            LastAppError = error?.Message ?? "";
            if (Request.QueryString["clear"] == "1") { Server.ClearError(); Response.Write("handled"); }
        }

        // The classic pattern: roles carried in the forms ticket's UserData.
        protected void Application_PostAuthenticateRequest(object sender, EventArgs e)
        {
            if (Context.User?.Identity is FormsIdentity id && !string.IsNullOrEmpty(id.Ticket.UserData))
                Context.User = new GenericPrincipal(id, id.Ticket.UserData.Split(','));
        }
    }

    // The classic IRegisteredObject pattern: the host asks it to stop, first gently, then immediately.
    public class ShutdownWatcher : System.Web.Hosting.IRegisteredObject
    {
        public static void Log(string line)
        {
            string path = System.Web.Hosting.HostingEnvironment.MapPath("~/App_Data/shutdown.log");
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            System.IO.File.AppendAllText(path, line + "\n");
        }

        public void Stop(bool immediate)
        {
            Log("Stop(" + immediate + ")");
            System.Web.Hosting.HostingEnvironment.UnregisterObject(this);
        }
    }
}
