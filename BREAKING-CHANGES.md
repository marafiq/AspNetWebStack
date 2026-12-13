# Breaking changes from MVC 5.3 on .NET Framework 4.8

MVC 6 keeps MVC 5.3's behavior wherever .NET 10 allows. These are the places it doesn't.

## Project and hosting

- **Target:** `net10.0`, SDK-style project, `OutputType` `Exe`. The app runs on Kestrel; there is no IIS pipeline. IIS-only APIs and native
  modules are gone; ASP.NET Core middleware covers rewrite, compression and static files.
- **Packages:** `Microsoft.AspNet.Mvc`, `Microsoft.AspNet.WebPages`, `Microsoft.AspNet.Razor` and `Microsoft.Web.Infrastructure` are replaced by
  `Mvc6`. `mvc6-upgrade` raises other package versions where NuGet needs a consistent set.
- **Library rewriting:** .NET Framework libraries from NuGet or `HintPath` that call members .NET 10 removed are patched at build time
  (`AppDomain.RelativeSearchPath`, `ShadowCopyFiles`, `AppDomainSetup` getters, `CallContext`, `AppDomain.Evidence`,
  `AppDomain.CreateDomain`/`Unload`). A temporary AppDomain becomes the current one, so Ninject's module scan and similar code work.
  Set `Mvc6RewriteLibraries=false` to turn this off; a library that can't be patched gets warning `MVC6001` and is copied as is.
- **Platforms:** the real apps, end-to-end, Ajax and load checks run on Linux; CI builds and runs MVC 5.3's tests on Linux and Windows.

## Removed

- **Web Forms:** `.aspx` pages and views, `.ascx`, master pages, `.ashx` handlers, `.asmx`. The types exist so code compiles, and serving
  a Web Forms page throws a clear error. `mvc6-upgrade` leaves Web Forms code-behind out of the project.
- **Glimpse and ELMAH's pages:** `mvc6-upgrade` removes Glimpse's packages, code and `web.config` entries. Use ASP.NET Core logging,
  OpenTelemetry and `dotnet-counters`/`dotnet-trace`.
- **Chart helper:** needs `System.Web.DataVisualization`, which has no .NET 10 version.
- **Entity Framework 4** (`System.Data.Entity`, `ObjectContext` from .NET Framework): move to Entity Framework 6, which runs on .NET 10.
- **Partial trust and trust levels:** .NET 10 has no code access security; apps run in full trust.
- **Cookieless session and forms authentication:** cookies only.
- **Active Directory membership, AzMan roles, Passport:** they throw a clear error.
- **12 API members** whose types don't exist on .NET 10: `SqlCacheDependency(SqlCommand)` (System.Data.SqlClient), `HttpRuntime.ProcessRequest`
  and `HttpContext(HttpWorkerRequest)` (IIS worker requests), and members tied to code access security, COM+ and ASMX.

## Changed

- **`Response.End`, `Response.Redirect(url, true)`, `Server.Transfer`:** the request ends the same way, but no `ThreadAbortException` is thrown;
  .NET 10 can't abort threads.
- **BinaryFormatter:** comes from Microsoft's compatibility package, which `Mvc6` references, so code that uses it keeps working within
  .NET 10's limits; some framework types, such as `System.Type`, can't be serialized. In-process session and profile hold any object, as before.
- **WebImage:** needs GDI+, so it works only when the app runs on Windows.
- **Windows-only providers:** the event log and WMI health-monitoring providers, and `WindowsPrincipal` claims conversion, work only on Windows.
- **Exception messages:** where an exception comes from .NET itself, its wording follows .NET 10 (for example `(Parameter 'name')` in place
  of `Parameter name: name`, and type names from `System.Private.CoreLib` in place of `mscorlib`).
- **Culture data:** .NET 10 uses ICU, so some cultures format dates and numbers slightly differently than .NET Framework did.
  Unknown culture names in `Culture`/`UICulture` and `Accept-Language` are still rejected, as on 4.8.
- **Out-of-range numbers:** .NET 10 parses `1e400` as infinity. `float` and `double` route constraints still reject it, as on 4.8;
  model binding to `float` or `double` gets infinity.
