// The part IIS and 4.8's HttpRuntime played: startup order, the module list from root web.config, and the request pipeline.
using System.Reflection;
using System.Web;
using System.Web.Hosting;
using System.Web.Net10;
using System.Web.Routing;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.AspNetCore.SystemWebAdapters;
using Microsoft.Extensions.FileProviders;

internal static class AspNetHost
{
    public static void ConfigureServices(WebApplicationBuilder builder, string appPath, Type appType)
    {
        HostState.GlobalAsaxType = appType;
        builder.Services.AddDistributedMemoryCache();
        builder.Services.Configure<SystemWebAdaptersOptions>(o =>
        {
            o.ApplicationPhysicalPath = appPath.EndsWith(Path.DirectorySeparatorChar) ? appPath : appPath + Path.DirectorySeparatorChar;
            o.AppDomainAppPath = o.ApplicationPhysicalPath;
            o.ApplicationVirtualPath = "/";
            o.AppDomainAppVirtualPath = "/";
            o.IsHosted = true;
            o.VirtualPathProvider = new MapPathVirtualPathProvider();
        });
        builder.Services.AddSystemWebAdapters()
            .AddHttpApplication(o =>
            {
                // Options are built once the host runs, which is when 4.8 ran PreApplicationStart code too.
                RunPreApplicationStartMethods();
                o.ApplicationType = appType;
                // The modules 4.8's root web.config registers, in its order, then the app's own <modules>/<httpModules> changes.
                o.RegisterModule(typeof(ContextDuringInitModule), "ContextDuringInit");
                o.RegisterModule(typeof(System.Web.Net10.RequestPathValidationModule), "RequestPathValidation");
                foreach (var (name, type) in AppModules(appPath)) o.RegisterModule(type, name);
                foreach (var m in HostState.DynamicModules) o.RegisterModule(m, m.FullName);
                // The app's own <system.webServer><handlers> / <system.web><httpHandlers> entries.
                o.RegisterModule(typeof(System.Web.Net10.HandlerMappingModule), "HandlerMapping");
                o.RegisterModule(typeof(ErrorHandlingModule), "Net10ErrorHandling");
            })
            .AddWrappedAspNetCoreSession()
            .AddInProcSession();
        // The adapters' IIS-only option readers refer to an IIS type this runtime doesn't have; on Kestrel they do nothing, so drop them.
    }

    // 4.8's root web.config module list (the ones that exist on .NET 10), changed by the app's web.config the same way IIS does:
    // <system.webServer><modules> and <system.web><httpModules> with <add>, <remove> and <clear/>.
    static List<(string Name, Type Type)> AppModules(string appPath)
    {
        var list = new List<(string Name, Type Type)>
        {
            ("OutputCache", typeof(System.Web.Net10.OutputCacheModule)),
            // Acts only for <sessionState mode="Custom">; every other mode stays with the adapters' session (AddWrappedAspNetCoreSession).
            ("Session", typeof(System.Web.SessionState.SessionStateModule)),
            // Acts only for <authentication mode="Windows"> (as FormsAuthentication acts only for mode="Forms").
            ("WindowsAuthentication", typeof(System.Web.Security.WindowsAuthenticationModule)),
            ("FormsAuthentication", typeof(System.Web.Security.FormsAuthenticationModule)),
            // Turns MVC's 401 into the challenge of the app's .NET 10 authentication (AddAuthentication in Program.cs), if any.
            ("Net10AuthenticationChallenge", typeof(AuthenticationChallengeModule)),
            ("DefaultAuthentication", typeof(System.Web.Security.DefaultAuthenticationModule)),
            ("RoleManager", typeof(System.Web.Security.RoleManagerModule)),
            ("UrlAuthorization", typeof(System.Web.Security.UrlAuthorizationModule)),
            // Checks NTFS ACLs only for Windows users under <authentication mode="Windows"> on Windows; allows everything elsewhere.
            ("FileAuthorization", typeof(System.Web.Security.FileAuthorizationModule)),
            ("AnonymousIdentification", typeof(System.Web.Security.AnonymousIdentificationModule)),
            ("Profile", typeof(System.Web.Profile.ProfileModule)),
            ("UrlRoutingModule-4.0", typeof(UrlRoutingModule)),
        };
        var file = Path.Combine(appPath, "Web.config");
        if (!File.Exists(file)) file = Path.Combine(appPath, "web.config");
        if (!File.Exists(file)) return list;
        var root = System.Xml.Linq.XDocument.Load(file).Root;
        foreach (var section in new[] { root?.Element("system.web")?.Element("httpModules"), root?.Element("system.webServer")?.Element("modules") })
        {
            if (section == null) continue;
            foreach (var e in section.Elements())
            {
                var name = (string?)e.Attribute("name");
                switch (e.Name.LocalName)
                {
                    case "clear": list.Clear(); break;
                    case "remove": list.RemoveAll(m => string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase)); break;
                    case "add":
                        var typeName = (string?)e.Attribute("type");
                        if (name == null || typeName == null || list.Any(m => string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase))) break;
                        var type = ResolveType(typeName) ?? throw new System.Configuration.ConfigurationErrorsException($"Could not load type '{typeName}' for module '{name}'.");
                        list.Add((name, type));
                        break;
                }
            }
        }
        return list;
    }

    static Type? ResolveType(string typeName) =>
        Type.GetType(typeName, an => AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == an.Name) ?? Assembly.Load(an), null, false)
        ?? AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(typeName.Split(',')[0].Trim(), false)).FirstOrDefault(t => t != null);

    // 4.8 runs every [PreApplicationStartMethod] in the bin folder before Application_Start.
    static bool _started;
    public static void RunPreApplicationStartMethods()
    {
        if (_started) return; _started = true;
        System.Web.Net10.PreStartInit.SetStage(1);
        try { RunPreApplicationStartMethodsCore(); }
        finally { System.Web.Net10.PreStartInit.SetStage(2); }
    }

    static void RunPreApplicationStartMethodsCore()
    {
        var done = new HashSet<Assembly>();
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies().ToArray())
        {
            if (!done.Add(asm) || asm.IsDynamic) continue;
            PreApplicationStartMethodAttribute[] attrs;
            try { attrs = asm.GetCustomAttributes<PreApplicationStartMethodAttribute>().ToArray(); } catch { continue; }
            foreach (var a in attrs)
            {
                var m = a.Type.GetMethod(a.MethodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, Type.EmptyTypes)
                    ?? throw new InvalidOperationException($"PreApplicationStartMethod {a.Type}.{a.MethodName} not found.");
                m.Invoke(null, null);
            }
        }
    }

    public static void Configure(WebApplication app, string appPath)
    {
        // Start the System.Web hosting environment now (the adapters do it lazily), so PreApplicationStart code sees it, as on 4.8.
        app.Services.GetRequiredService(typeof(HostingEnvironment).Assembly.GetType("System.Web.Hosting.HostingEnvironmentAccessor", true));
        // Endpoints the app maps itself in Program.cs (MapGet, MapHealthChecks, MapHub...) are .NET 10's own: a request .NET 10
        // routing matched to one goes straight to it. Every other request runs the System.Web pipeline (MVC, handlers, static files).
        app.UseWhen(ctx => ctx.GetEndpoint()?.RequestDelegate == null, mvc => ConfigureSystemWeb(mvc, appPath));
    }

    static void ConfigureSystemWeb(IApplicationBuilder app, string appPath)
    {
        // Response.TrySkipIisCustomErrors (set by MVC's HandleErrorAttribute) maps onto this feature; give every request one.
        app.Use((ctx, next) => { ctx.Features.Set<Microsoft.AspNetCore.Diagnostics.IStatusCodePagesFeature>(new Microsoft.AspNetCore.Diagnostics.StatusCodePagesFeature { Enabled = false }); 
            return next(ctx); });
        app.UseWebSockets();
        app.UseSession();
        app.UseSystemWebAdapters();
        // Requests no route or handler took: static files, as IIS's static file handler did. Code, config and views are never served.
        // IIS's default <requestFiltering><fileExtensions> deny list, plus the extensions IIS hands to ASP.NET handlers.
        var blocked = new[] { ".asax", ".ascx", ".master", ".skin", ".browser", ".sitemap", ".config", ".cs", ".csproj", ".vb", ".vbproj",
            ".webinfo", ".licx", ".resx", ".resources", ".mdb", ".vjsproj", ".java", ".jsl", ".ldb", ".dsdgm", ".ssdgm", ".lsad", ".ssmap",
            ".cd", ".dsprototype", ".lsaprototype", ".sdm", ".sdmDocument", ".mdf", ".ldf", ".ad", ".dd", ".ldd", ".sd", ".adprototype",
            ".lddprototype", ".exclude", ".refresh", ".compiled", ".msgx", ".vsdisco", ".rules",
            ".cshtml", ".vbhtml", ".aspx", ".ashx", ".asmx", ".svc", ".axd", ".dll", ".pdb" };
        var hidden = new[] { "bin", "App_Code", "App_GlobalResources", "App_LocalResources", "App_WebReferences", "App_Data", "App_Browsers" };
        app.Use(async (ctx, next) =>
        {
            var path = ctx.Request.Path.Value ?? "";
            if (blocked.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase)) { ctx.Response.StatusCode = 404; return; }
            // IIS's requestFiltering hiddenSegments: these folders are never served.
            var first = path.TrimStart('/').Split('/')[0];
            if (hidden.Contains(first, StringComparer.OrdinalIgnoreCase)) { ctx.Response.StatusCode = 404; return; }
            // Windows file names ignore case: /scripts/JQuery.js finds Scripts/jquery.js.
            if (path.Length > 1)
            {
                var physical = Path.Combine(appPath, path.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(physical))
                {
                    var resolved = Microsoft.AspNetCore.SystemWebAdapters.CaseInsensitivePath.Resolve(physical);
                    if (resolved != physical && File.Exists(resolved) && resolved.StartsWith(appPath, StringComparison.Ordinal))
                        ctx.Request.Path = "/" + Path.GetRelativePath(appPath, resolved).Replace(Path.DirectorySeparatorChar, '/');
                }
            }
            await next();
        });
        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(appPath),
            ContentTypeProvider = new FileExtensionContentTypeProvider(),
            OnPrepareResponse = _ => { },
        });
    }
}
