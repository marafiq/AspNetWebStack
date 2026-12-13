# Breaking changes from MVC 5.3 on .NET Framework 4.8

MVC 6 keeps MVC 5.3's behavior wherever .NET 10 allows. These are the places it doesn't.

## Project and hosting

- **Target:** `net10.0`, SDK-style project, `OutputType` `Exe`. The app runs on Kestrel; there is no IIS pipeline. IIS-only APIs and native
  modules are gone; ASP.NET Core middleware covers rewrite, compression and static files.
- **Packages:** `Microsoft.AspNet.Mvc`, `Microsoft.AspNet.WebPages`, `Microsoft.AspNet.Razor` and `Microsoft.Web.Infrastructure` are replaced by
  `Mvc6`. `mvc6-upgrade` raises other package versions where NuGet needs a consistent set.
- **Libraries:** NuGet libraries load as they were built. A .NET Framework-only library that calls an API .NET 10 removed fails where it
  calls it; move it to its .NET build (Entity Framework 6.3 and later, Ninject 3.3 and later, Autofac, and most others have one).
- **Database providers:** .NET 10 has no `machine.config`, so no ADO.NET provider is registered for you. An app that uses SQL Server
  references `Microsoft.Data.SqlClient` and registers it (`DbProviderFactories.RegisterFactory("System.Data.SqlClient", SqlClientFactory.Instance)`);
  Entity Framework 6 needs this before its first query.
- **Platforms:** the real apps, end-to-end, Ajax and load checks run on Linux; CI builds and runs MVC 5.3's tests on Linux and Windows.

## Removed

- **Web Forms:** `.aspx` pages and views, `.ascx`, master pages, `.ashx` handlers, `.asmx`. The types exist so code compiles, and serving
  a Web Forms page throws a clear error. `mvc6-upgrade` leaves Web Forms code-behind out of the project.
- **Glimpse and ELMAH's pages:** `mvc6-upgrade` removes Glimpse's packages, code and `web.config` entries. Use ASP.NET Core logging,
  OpenTelemetry and `dotnet-counters`/`dotnet-trace`.
- **Health monitoring** (`<healthMonitoring>`, `System.Web.Management` web events and providers): use ASP.NET Core logging and OpenTelemetry.
  The `<healthMonitoring>` section is still accepted in `web.config` and ignored.
- **Tracing pages:** `trace.axd` and `<trace pageOutput>`. `Trace.Write`/`Trace.Warn` and `TraceContext` remain and reach
  `System.Diagnostics.Trace` with `writeToDiagnosticsTrace`.
- **`WebResource.axd`** (embedded Web Forms resources) and **`SmtpMail`** (obsolete since .NET 2.0; use `System.Net.Mail` or a mail library).
- **Site maps** (`System.Web.SiteMap`, `XmlSiteMapProvider`, `Web.sitemap`): a Web Forms navigation feature. The `<siteMap>` section is
  accepted and ignored.
- **SQL Server providers:** `SqlMembershipProvider`, `SqlRoleProvider`, `SqlProfileProvider` and `SqlCacheDependency` keep their API and
  configuration, so `web.config` loads and pages that don't use them run, but every data call throws. Use ASP.NET Identity or your own provider.
- **Chart helper:** needs `System.Web.DataVisualization`, which has no .NET 10 version.
- **Entity Framework 4** (`System.Data.Entity`, `ObjectContext` from .NET Framework): move to Entity Framework 6, which runs on .NET 10.
- **Partial trust and trust levels:** .NET 10 has no code access security; apps run in full trust.
- **Cookieless session and forms authentication:** cookies only.
- **Active Directory membership, AzMan roles, Passport:** removed; `<authentication mode="Passport">` gives a clear configuration error.
- **12 API members** whose types don't exist on .NET 10: `SqlCacheDependency(SqlCommand)` (System.Data.SqlClient), `HttpRuntime.ProcessRequest`
  and `HttpContext(HttpWorkerRequest)` (IIS worker requests), and members tied to code access security, COM+ and ASMX.

## Changed

- **`Response.End`, `Response.Redirect(url, true)`, `Server.Transfer`:** the request ends the same way, but no `ThreadAbortException` is thrown;
  .NET 10 can't abort threads.
- **BinaryFormatter:** .NET 10 doesn't have it. In-process session holds any object, as before; out-of-process session state and the
  output cache store primitive values and the types they know, and say which type they can't store.
- **WebImage:** needs GDI+, so it works only when the app runs on Windows.
- **Windows-only features:** Windows authentication, `WindowsTokenRoleProvider` and `WindowsPrincipal` claims conversion work only on Windows.
- **Exception messages:** where an exception comes from .NET itself, its wording follows .NET 10 (for example `(Parameter 'name')` in place
  of `Parameter name: name`, and type names from `System.Private.CoreLib` in place of `mscorlib`).
- **Culture data:** .NET 10 uses ICU, so some cultures format dates and numbers slightly differently than .NET Framework did.
  Unknown culture names in `Culture`/`UICulture` and `Accept-Language` are still rejected, as on 4.8.
- **Out-of-range numbers:** .NET 10 parses `1e400` as infinity. `float` and `double` route constraints still reject it, as on 4.8;
  model binding to `float` or `double` gets infinity.
