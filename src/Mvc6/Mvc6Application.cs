// Runs an MVC 5 application on .NET 10. The application owns Program.cs:
//
//     var builder = WebApplication.CreateBuilder(args);
//     builder.AddMvc6();
//     var app = builder.Build();
//     app.UseMvc6();
//     app.Run();
//
// Anything else the app wants from .NET 10 (authentication, health checks, its own middleware) goes around these two calls.
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Routing;
using Mvc6.Hosting;

namespace Microsoft.AspNetCore.Builder
{
    public static class Mvc6Extensions
    {
        /// <summary>
        /// Adds what an MVC 5 application needs: its assemblies and web.config, the Global.asax application, the System.Web
        /// modules from web.config, session, and .NET 10 endpoint routing for RouteTable.Routes.
        /// </summary>
        public static WebApplicationBuilder AddMvc6(this WebApplicationBuilder builder)
        {
            ArgumentNullException.ThrowIfNull(builder);
            if (builder.Services.Any(s => s.ServiceType == typeof(Mvc6Marker))) return builder;
            builder.Services.AddSingleton<Mvc6Marker>();
            var appPath = Mvc6Application.Start(builder.Environment.ContentRootPath);
            AspNetHost.ConfigureServices(builder, appPath, Mvc6Application.ApplicationType(appPath));
            RouteEndpointMatcher.AddServices(builder.Services);
            return builder;
        }

        /// <summary>
        /// Runs the MVC 5 application's request pipeline: the Global.asax events and web.config modules, routing on .NET 10's
        /// endpoint routing, MVC, then static files from the application folder.
        /// </summary>
        public static WebApplication UseMvc6(this WebApplication app)
        {
            ArgumentNullException.ThrowIfNull(app);
            if (app.Services.GetService<Mvc6Marker>() == null)
                throw new InvalidOperationException("Call builder.AddMvc6() before builder.Build().");
            RouteTable.Routes.EndpointMatcher = new RouteEndpointMatcher(app.Services, RouteTable.Routes);
            AspNetHost.Configure(app, Mvc6Application.AppPath!);
            return app;
        }
    }

    internal sealed class Mvc6Marker { }
}

namespace Mvc6.Hosting
{
    public static class Mvc6Application
    {
        internal static string? AppPath { get; private set; }

        /// <summary>
        /// A WebApplicationBuilder for the MVC 5 application, rooted at the folder that holds Web.config, with AddMvc6() called.
        /// </summary>
        public static WebApplicationBuilder CreateBuilder(string[] args)
        {
            var appPath = FindAppRoot(Directory.GetCurrentDirectory());
            return WebApplication.CreateBuilder(new WebApplicationOptions { Args = args ?? Array.Empty<string>(), ContentRootPath = appPath, WebRootPath = appPath })
                .AddMvc6();
        }

        /// <summary>Builds and runs the application with nothing added: CreateBuilder, Build, UseMvc6, Run.</summary>
        public static void Run(string[] args)
        {
            var app = CreateBuilder(args).Build();
            app.UseMvc6();
            app.Run();
        }

        // What IIS and 4.8's HttpRuntime did before the first request. Returns the application root (the folder with Web.config).
        internal static string Start(string contentRoot)
        {
            if (AppPath != null) return AppPath;
            string appPath = FindAppRoot(contentRoot), bin = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            AppContext.SetData("MVC6_BIN_DIR", bin + Path.DirectorySeparatorChar);
            // As on IIS, the app domain's base directory is the application root (AppDomain.CurrentDomain.BaseDirectory, AppContext.BaseDirectory).
            AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY", appPath.EndsWith(Path.DirectorySeparatorChar) ? appPath : appPath + Path.DirectorySeparatorChar);
            // As 4.8 HttpRuntime.SetUpDataDirectory: |DataDirectory| in connection strings means the app's App_Data folder.
            AppDomain.CurrentDomain.SetData("DataDirectory", Path.Combine(appPath, "App_Data"));

            // 4.8 loaded every assembly of the application before Application_Start, so controllers and start-up attributes are found.
            foreach (var dll in Directory.EnumerateFiles(bin, "*.dll"))
            {
                AssemblyName name;
                try { name = AssemblyName.GetAssemblyName(dll); } catch { continue; }
                try { Assembly.Load(name); } catch (Exception e) { Console.Error.WriteLine($"skip {name.Name}: {e.Message}"); }
            }

            // As 4.8's HttpRuntime did: System.Configuration.ConfigurationManager reads web.config from here on.
            typeof(System.Web.Configuration.WebConfigurationManager).Assembly.GetType("System.Web.Configuration.HttpConfigurationSystem", true)
                .GetMethod("EnsureInit", BindingFlags.Static | BindingFlags.Public)!.Invoke(null, null);
            return AppPath = appPath;
        }

        // Global.asax names the application class, as on IIS.
        internal static Type ApplicationType(string appPath)
        {
            var globalAsax = Path.Combine(appPath, "Global.asax");
            var inherits = File.Exists(globalAsax) ? Regex.Match(File.ReadAllText(globalAsax), "Inherits\\s*=\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase).Groups[1].Value : null;
            return string.IsNullOrEmpty(inherits) ? typeof(HttpApplication)
                : AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(inherits, false)).FirstOrDefault(t => t != null)
                  ?? throw new InvalidOperationException($"Global.asax names {inherits}, which is not in the application's assemblies.");
        }

        // The folder with Web.config: the content root (dotnet run from the project), the output folder (published), or the project
        // folder above bin/.
        static string FindAppRoot(string start)
        {
            static bool HasConfig(string d) => File.Exists(Path.Combine(d, "Web.config")) || File.Exists(Path.Combine(d, "web.config"));
            var env = Environment.GetEnvironmentVariable("MVC6_APP_ROOT");
            if (!string.IsNullOrEmpty(env)) return Path.GetFullPath(env);
            if (HasConfig(start)) return start;
            var cwd = Directory.GetCurrentDirectory();
            if (HasConfig(cwd)) return cwd;
            var baseDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
            if (HasConfig(baseDir)) return baseDir;
            for (var d = Directory.GetParent(baseDir); d != null; d = d.Parent)
                if (HasConfig(d.FullName) && Directory.EnumerateFiles(d.FullName, "*.csproj").Any()) return d.FullName;
            return start;
        }
    }
}
