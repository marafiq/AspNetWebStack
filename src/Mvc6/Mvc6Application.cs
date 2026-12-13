// Runs an MVC 5 application on .NET 10: the part IIS, w3wp and 4.8's HttpRuntime played.
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web;
using Microsoft.AspNetCore.Builder;

namespace Mvc6.Hosting;

public static class Mvc6Application
{
    /// <summary>
    /// Starts the application. An app that references the Mvc6 package gets a Main that calls this; it can also call it from its own Main.
    /// The application root is the folder that holds Web.config (the project folder under <c>dotnet run</c>, the output folder once published).
    /// Arguments are passed to ASP.NET Core (for example <c>--urls http://localhost:5000</c>).
    /// </summary>
    public static void Run(string[] args)
    {
        args ??= Array.Empty<string>();
        // The app was built for net10.0: its assemblies sit beside this one; the application root is the folder with Web.config.
        string appPath = FindAppRoot(), bin = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        AppContext.SetData("MVC6_BIN_DIR", bin + Path.DirectorySeparatorChar);
        // As on IIS, the app domain's base directory is the application root (AppDomain.CurrentDomain.BaseDirectory, AppContext.BaseDirectory).
        AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY", appPath.EndsWith(Path.DirectorySeparatorChar) ? appPath : appPath + Path.DirectorySeparatorChar);
        // As 4.8 HttpRuntime.SetUpDataDirectory: |DataDirectory| in connection strings means the app's App_Data folder.
        AppDomain.CurrentDomain.SetData("DataDirectory", Path.Combine(appPath, "App_Data"));

        // 4.8 loaded every assembly in bin before Application_Start, so controllers and start-up attributes are found.
        foreach (var dll in Directory.EnumerateFiles(bin, "*.dll"))
        {
            AssemblyName name;
            try { name = AssemblyName.GetAssemblyName(dll); } catch { continue; }
            try { Assembly.Load(name); } catch (Exception e) { Console.Error.WriteLine($"skip {name.Name}: {e.Message}"); }
        }

        // As 4.8's HttpRuntime did: System.Configuration.ConfigurationManager reads web.config from here on.
        typeof(System.Web.Configuration.WebConfigurationManager).Assembly.GetType("System.Web.Configuration.HttpConfigurationSystem", true)
            .GetMethod("EnsureInit", BindingFlags.Static | BindingFlags.Public)!.Invoke(null, null);

        // Global.asax names the application class, as on IIS.
        var globalAsax = Path.Combine(appPath, "Global.asax");
        var inherits = File.Exists(globalAsax) ? Regex.Match(File.ReadAllText(globalAsax), "Inherits\\s*=\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase).Groups[1].Value : null;
        var appType = string.IsNullOrEmpty(inherits) ? typeof(HttpApplication)
            : AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(inherits, false)).FirstOrDefault(t => t != null)
              ?? throw new InvalidOperationException($"Global.asax names {inherits}, which is not in the application's assemblies.");

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = appPath, WebRootPath = appPath });
        AspNetHost.ConfigureServices(builder, appPath, appType);
        var app = builder.Build();
        AspNetHost.Configure(app, appPath);
        app.Run();
    }

    // The folder with Web.config: the working folder (dotnet run), the output folder (published), or the project folder above bin/.
    static string FindAppRoot()
    {
        static bool HasConfig(string d) => File.Exists(Path.Combine(d, "Web.config")) || File.Exists(Path.Combine(d, "web.config"));
        var env = Environment.GetEnvironmentVariable("MVC6_APP_ROOT");
        if (!string.IsNullOrEmpty(env)) return Path.GetFullPath(env);
        var cwd = Directory.GetCurrentDirectory();
        if (HasConfig(cwd)) return cwd;
        var baseDir = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        if (HasConfig(baseDir)) return baseDir;
        for (var d = Directory.GetParent(baseDir); d != null; d = d.Parent)
            if (HasConfig(d.FullName) && Directory.EnumerateFiles(d.FullName, "*.csproj").Any()) return d.FullName;
        return cwd;
    }
}
