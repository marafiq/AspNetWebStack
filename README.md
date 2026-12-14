# MVC 6: ASP.NET MVC 5.3 on .NET 10

ASP.NET MVC 5.3, Web Pages 3, Razor 3, the Ajax helpers and the `System.Web` API under them, built for .NET 10.
An MVC 5 app keeps its controllers, views, `Global.asax`, `web.config`, filters, model binders and Ajax forms.
It targets `net10.0`, references the `Mvc6` package in place of `Microsoft.AspNet.Mvc`, gets a five-line `Program.cs`, rebuilds and runs
as an ordinary .NET 10 app on Kestrel.

Under the public API it is .NET 10: requests run on ASP.NET Core's pipeline, `RouteTable.Routes` and attribute routes are
matched by .NET 10 endpoint routing, and sign-in is .NET 10 authentication.

The public API keeps MVC 5.3's and .NET Framework 4.8's names, namespaces and assembly names, so app code and third-party
MVC 5 libraries compile and load without changes. What does change is listed in [BREAKING-CHANGES.md](BREAKING-CHANGES.md).

## Move an app

```
dotnet tool install -g Mvc6.Upgrade --prerelease
mvc6-upgrade path/to/MyApp.csproj
cd path/to/MyApp
dotnet run
```

`mvc6-upgrade` rewrites the project as an SDK-style `net10.0` project (it keeps the original as `MyApp.csproj.net48`):

- `packages.config` becomes `PackageReference`; MVC, Web Pages, Razor and the old compiler packages give way to `Mvc6`.
- Project references are upgraded the same way.
- It adds `Program.cs` (below).
- Web Forms code-behind, Glimpse and OWIN (`Owin`, `Microsoft.Owin.*`, `Microsoft.AspNet.Identity.Owin` and the files that use
  `IAppBuilder`) are left out, and each removal is reported.
- `web.config` keeps working as it is; only `webpages:Version` is set to 3.0.0.0.

## Program.cs

The app owns its entry point, as any .NET 10 app does. `Global.asax` still starts MVC (`Application_Start`, routes, bundles, filters).

```csharp
using Microsoft.AspNetCore.Builder;

var builder = WebApplication.CreateBuilder(args);
builder.AddMvc6();
var app = builder.Build();
app.UseMvc6();
app.Run();
```

Anything else from .NET 10 goes around `UseMvc6()`: authentication, health checks, the app's own middleware. Endpoints the app maps
itself (`app.MapGet`, `app.MapHealthChecks`) are served by .NET 10 ahead of MVC's routes.

### Sign-in without OWIN

OWIN is gone. The OWIN cookie set-up in `Startup.Auth.cs` becomes .NET 10 cookie authentication in `Program.cs`, and
`HttpContext.GetOwinContext().Authentication` becomes `HttpContext.AsAspNetCore()` (`using Microsoft.AspNetCore.SystemWebAdapters;`):

```csharp
builder.Services.AddAuthentication("ApplicationCookie")
    .AddCookie("ApplicationCookie", o => o.LoginPath = "/Account/Login");
...
app.UseAuthentication();
app.UseMvc6();
```

```csharp
// AccountController (was AuthenticationManager.SignIn / SignOut)
await HttpContext.AsAspNetCore().SignInAsync("ApplicationCookie", new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = isPersistent });
await HttpContext.AsAspNetCore().SignOutAsync("ApplicationCookie");
```

MVC 5's `[Authorize]` works with it unchanged: `User` is the signed-in principal, and an unauthenticated request is sent to
`LoginPath` (Ajax requests get 401), as OWIN's cookie middleware did. `<authentication mode="Forms">` keeps working as before.

Or by hand:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Mvc6" Version="6.0.0-preview.1" />
  </ItemGroup>
</Project>
```

Add the `Program.cs` above. The package publishes `Views`, `Content`, `Scripts`, `web.config`
and the rest of the site with `dotnet publish`. The app runs as any .NET 10 app does, on Kestrel; `--urls` and `ASPNETCORE_URLS` set the address.

## Scope

MVC, Razor views, routing, bundling, Ajax, and the extension points MVC 5 apps and libraries plug into (filters, model binders,
view engines, modules, handlers). Legacy pieces with a .NET 10 replacement are not carried over; see
[BREAKING-CHANGES.md](BREAKING-CHANGES.md).

## Packages

| Package | Assembly |
|---|---|
| `Mvc6` | the app-facing package: `AddMvc6()`/`UseMvc6()`, build targets; depends on all of the below |
| `Mvc6.System.Web.Mvc` | System.Web.Mvc 5.3 |
| `Mvc6.System.Web` | System.Web, with 4.8's public API |
| `Mvc6.System.Web.Razor`, `Mvc6.System.Web.WebPages`, `Mvc6.System.Web.WebPages.Razor`, `Mvc6.System.Web.WebPages.Deployment`, `Mvc6.System.Web.Helpers` | Razor 3 and Web Pages 3 |
| `Mvc6.System.Web.Extensions` (JSON for `JsonResult`), `Mvc6.System.Web.ApplicationServices`, `Mvc6.System.Data.Linq` (`Binary` for model binding), `Mvc6.Microsoft.Web.Infrastructure` | the rest of the 4.8 surface MVC apps reference |
| `Mvc6.SystemWebAdapters`, `Mvc6.SystemWebAdapters.Abstractions`, `Mvc6.SystemWebAdapters.CoreServices` | Microsoft's System.Web adapters 2.3.0, changed to behave as 4.8 |
| `Mvc6.Upgrade` | the `mvc6-upgrade` tool |

## How it is checked

- **Real apps:** 71 open-source MVC 5 apps (the Apress *Pro ASP.NET MVC 5* books and `aspnet/samples`), upgraded with `mvc6-upgrade`,
  built against these packages and crawled page by page and form by form. 57 build unchanged: 45 run clean, 10 fail only on pages
  that need their SQL Server database, one calls a web site, and one page has no view in the book's own code (it fails on 4.8 too).
  The other 14 use OWIN for sign-in and stop at that code until it moves to .NET 10 authentication. The MVC 5 project template
  (Individual Accounts), which most of them start from, was moved by hand as described above, about 60 changed lines in the account controller, one view and `Program.cs`. On it, `[Authorize]`
  redirects to the login page, Ajax gets 401, sign-in and sign-out set and clear the cookie through MVC redirects, and an endpoint the
  app maps in `Program.cs` answers beside MVC. `tools/realapps` runs the check.
- **End to end:** 60 of 60 checks on the sample app in `samples/Contoso` (auth, roles, session, profile, caches, config, resources,
  sockets, errors, flushing, handlers, request collections, bundling), 5 of 5 Ajax checks with `jquery.unobtrusive-ajax` in a browser DOM, and a clean
  shutdown. `tools/run.sh`, `tools/verify.sh`, `tools/e2e`, `tools/shutdown-check.sh`.
- **Load:** 500 users × 20 rounds, 45,181 requests, 0 failures. `tools/loadtest`.
- **Routing:** generated tests compare .NET 10-based parsing, matching, endpoint selection and URL generation with 4.8's routing code
  on tens of thousands of random route tables, templates, paths and values. `test/System.Web.Routing.Test`.
- **MVC 5.3's own tests:** on .NET 10, 8,150 of 8,352 pass on Linux and 8,237 on Windows, where WebImage has GDI+. The rest test the
  Web Forms view engine, need GDI+ on Linux, use
  `Thread.Abort` or `BinaryFormatter`, or expect .NET Framework's exact exception wording, type names or culture data.
  CI runs them on Linux and Windows and fails on any failure not in `test/known-failures.txt`.

## Build

```
dotnet build Mvc6.slnx -c Release
dotnet test Mvc6.slnx -c Release
dotnet pack Mvc6.slnx -c Release -o artifacts/packages
```

Pushing a `v*` tag builds, tests and publishes the packages to nuget.org (`.github/workflows`).

## Sources

MVC 5.3.1 and its tests come from [aspnet/AspNetWebStack](https://github.com/aspnet/AspNetWebStack), `System.Web` from the
[.NET Framework reference source](https://github.com/microsoft/referencesource), and the adapters from
[dotnet/systemweb-adapters](https://github.com/dotnet/systemweb-adapters). Licensed under Apache 2.0 and MIT, as those are.
