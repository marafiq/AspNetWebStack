using System.Reflection;
using System.Runtime.Loader;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Hosting;
using System.Web.Routing;
using Microsoft.AspNetCore.SystemWebAdapters;

// mvc6host <app folder> : runs an MVC 5 application folder as it is, the way IIS did.
var appPath = Path.GetFullPath(args.Length > 0 ? args[0] : Directory.GetCurrentDirectory());
var bin = Path.Combine(appPath, "bin");
// As on IIS, the app domain's base directory is the application root (AppDomain.CurrentDomain.BaseDirectory, AppContext.BaseDirectory).
AppContext.SetData("MVC6_HOST_DIR", AppContext.BaseDirectory);
AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY", appPath.EndsWith(Path.DirectorySeparatorChar) ? appPath : appPath + Path.DirectorySeparatorChar);
// As 4.8 HttpRuntime.SetUpDataDirectory: |DataDirectory| in connection strings means the app's App_Data folder.
AppDomain.CurrentDomain.SetData("DataDirectory", Path.Combine(appPath, "App_Data"));

// 1. The app's own assemblies come from its bin folder. System.Web, MVC, Web Pages and Razor resolve to the .NET 10 builds first,
//    so the net4x copies NuGet put in bin are never loaded.
AssemblyLoadContext.Default.Resolving += (alc, name) =>
{
    var file = Path.Combine(bin, name.Name + ".dll");
    return File.Exists(file) ? alc.LoadFromAssemblyPath(BinLoader.PathToLoad(bin, file)) : null;
};
foreach (var dll in Directory.EnumerateFiles(bin, "*.dll"))
{
    var name = AssemblyName.GetAssemblyName(dll);
    try { AssemblyLoadContext.Default.LoadFromAssemblyName(name); } catch (Exception e) { Console.Error.WriteLine($"skip {name.Name}: {e.Message}"); }
}

if (Environment.GetEnvironmentVariable("MVC6_TRACE") == "1")
    AppDomain.CurrentDomain.FirstChanceException += (_, e) => { if (_inTrace) return; _inTrace = true; try { File.AppendAllText("/tmp/mvc6-trace.log", "FIRST-CHANCE " + e.Exception.GetType().Name + ": " + e.Exception.Message + "\n" + (e.Exception is ObjectDisposedException or PlatformNotSupportedException or System.Reflection.ReflectionTypeLoadException ? Environment.StackTrace : e.Exception.StackTrace) + "\n"); } catch { } finally { _inTrace = false; } };

MachineConfig.Apply(appPath);
// As 4.8's HttpRuntime did: System.Configuration.ConfigurationManager reads web.config from here on.
typeof(System.Web.Configuration.WebConfigurationManager).Assembly.GetType("System.Web.Configuration.HttpConfigurationSystem", true)
    .GetMethod("EnsureInit", BindingFlags.Static | BindingFlags.Public)!.Invoke(null, null);

// 2. Global.asax names the application class, as on IIS.
var globalAsax = Path.Combine(appPath, "Global.asax");
var inherits = File.Exists(globalAsax) ? Regex.Match(File.ReadAllText(globalAsax), "Inherits\\s*=\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase).Groups[1].Value : null;
var appType = string.IsNullOrEmpty(inherits) ? typeof(HttpApplication)
    : AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(inherits, false)).FirstOrDefault(t => t != null)
      ?? throw new InvalidOperationException($"Global.asax names {inherits}, which is not in bin.");

var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args.Skip(1).ToArray(), ContentRootPath = appPath, WebRootPath = appPath });
AspNetHost.ConfigureServices(builder, appPath, appType);
var app = builder.Build();
AspNetHost.Configure(app, appPath);
app.Run();

partial class Program { [ThreadStatic] static bool _inTrace; }
