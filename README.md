# MVC 6: ASP.NET MVC 5.3 on .NET 10

ASP.NET MVC 5.3, Web Pages 3, Razor 3, the Ajax helpers and the `System.Web` API under them, built for .NET 10.
An MVC 5 app keeps its controllers, views, `Global.asax`, `web.config`, filters, model binders and Ajax forms.
It targets `net10.0`, references the `Mvc6` package in place of `Microsoft.AspNet.Mvc`, rebuilds and runs as an ordinary .NET 10 app on Kestrel.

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
- Web Forms code-behind and Glimpse are left out, and each removal is reported.
- `web.config` keeps working as it is; only `webpages:Version` is set to 3.0.0.0.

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

The package adds the entry point (`Global.asax` starts the app as before) and publishes `Views`, `Content`, `Scripts`, `web.config`
and the rest of the site with `dotnet publish`. The app runs as any .NET 10 app does, on Kestrel; `--urls` and `ASPNETCORE_URLS` set the address.

## Scope

MVC, Razor views, routing, bundling, Ajax, and the extension points MVC 5 apps and libraries plug into (filters, model binders,
view engines, modules, handlers, OWIN startup). Legacy pieces with a .NET 10 replacement are not carried over; see
[BREAKING-CHANGES.md](BREAKING-CHANGES.md).

## Packages

| Package | Assembly |
|---|---|
| `Mvc6` | the app-facing package: hosting, entry point, build targets; depends on all of the below |
| `Mvc6.System.Web.Mvc` | System.Web.Mvc 5.3 |
| `Mvc6.System.Web` | System.Web, with 4.8's public API |
| `Mvc6.System.Web.Razor`, `Mvc6.System.Web.WebPages`, `Mvc6.System.Web.WebPages.Razor`, `Mvc6.System.Web.WebPages.Deployment`, `Mvc6.System.Web.Helpers` | Razor 3 and Web Pages 3 |
| `Mvc6.System.Web.Extensions` (JSON for `JsonResult`), `Mvc6.System.Web.ApplicationServices`, `Mvc6.System.Net.Http.WebRequest` (for the MVC 5 template's OWIN sign-in), `Mvc6.System.Data.Linq` (`Binary` for model binding), `Mvc6.Microsoft.Web.Infrastructure` | the rest of the 4.8 surface MVC apps reference |
| `Mvc6.SystemWebAdapters`, `Mvc6.SystemWebAdapters.Abstractions`, `Mvc6.SystemWebAdapters.CoreServices` | Microsoft's System.Web adapters 2.3.0, changed to behave as 4.8 |
| `Mvc6.Upgrade` | the `mvc6-upgrade` tool |

## How it is checked

- **Real apps:** 71 open-source MVC 5 apps (the Apress *Pro ASP.NET MVC 5* books and `aspnet/samples`), upgraded with `mvc6-upgrade`,
  built against these packages and crawled page by page and form by form. All 71 build. 54 run clean and 14 fail only on pages that
  need their SQL Server database. Of the other 3, one calls a web site, one page has no view in the book's own code (it fails on 4.8
  too), and one uses .NET Framework's Entity Framework 4. `tools/realapps` runs it.
- **End to end:** 60 of 60 checks on the sample app in `samples/Contoso` (auth, roles, session, profile, caches, config, resources,
  sockets, errors, flushing, handlers, request collections, bundling), 5 of 5 Ajax checks with `jquery.unobtrusive-ajax` in a browser DOM, and a clean
  shutdown. `tools/run.sh`, `tools/verify.sh`, `tools/e2e`, `tools/shutdown-check.sh`.
- **Load:** 500 users × 20 rounds, 45,181 requests, 0 failures. `tools/loadtest`.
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
