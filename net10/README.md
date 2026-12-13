# MVC 6 on .NET 10: proof tools (Dec 13, 2026)

- ilscan: lists every System.Web type and member the shipped MVC 5.3 binaries reference (output: ilrefs.tsv).
- contractgen: compiles MVC 5.3, Web Pages 3, Razor 3 and Web Pages Deployment from AspNetWebStack source for net10.0.
  Missing System.Web types are generated from the .NET Framework 4.8 reference assemblies (exact public signatures,
  bodies throw) and the set grows from compile errors. Output: generated-contract/ and errors.tsv (what's left).
- routeproof: property check. MVC 5 routing from the .NET Framework reference source is the oracle; the .NET 10
  route uses ASP.NET Core's matcher as the fast filter. `dotnet run -c Release -- <seed> <routes>`.
- autoport: the rejected approach (pulling old System.Web source wholesale drags in 242k lines and 6.7k errors).

Inputs it expects: ~/src/aspnetwebstack (github.com/aspnet/AspNetWebStack), ~/src/peek/rs (github.com/microsoft/referencesource,
System.Web folder), NuGet packages Microsoft.NETFramework.ReferenceAssemblies.net48, Microsoft.Web.Infrastructure 2.0.0,
Microsoft.AspNetCore.SystemWebAdapters 2.3.0.

## Working tree (mvc6-work.tgz, refreshed Dec 13, 2026, 18:56 UTC)

Unpack into ~/work. It holds mvc6 (System.Web, the patched adapters, Mvc6.Host and the scripts), sample/Contoso
(a net48 MVC 5 app), e2e, loadtest and realapps/tools. bin, obj and the copied test trees are left out.
Web Forms, .ashx files, ELMAH's pages and Glimpse are out of scope; mvc6-with-webforms.tgz keeps the earlier tree with Web Forms.
mvc6/NOTES.md lists the 4.8 behaviors kept and the proof.

- Build: `cd mvc6/Mvc6.Host && MSBUILDDISABLENODEREUSE=1 dotnet build -c Release -v q`; the sample builds with `dotnet build -c Release -v q` against net48 reference assemblies.
- run.sh: starts the .NET 10 host on :5080 serving the net48 sample's own binaries (log /tmp/host.log). Run it on its own.
- verify.sh: 63 end-to-end checks against the running host. e2e/ajax-jsdom.mjs: 5 Ajax checks in a real DOM with jQuery.
- shutdown-check.sh (on its own): graceful stop calls IRegisteredObject.Stop then Application_End.
- loadtest: `dotnet bin/Release/net10.0/loadtest.dll http://127.0.0.1:5080 500 20`.
- run-tests.sh: the MVC 5.3, Web Pages, Razor and Helpers test suites built for .NET 10.
- realapps/tools: port.py and buildall.sh build open-source MVC 5 apps for net48 (sources: Apress/pro-asp.net-mvc-5,
  Apress/pro-asp.net-mvc-5-platform, aspnet/samples); crawlall.sh serves each one unchanged on the .NET 10 host and
  crawls its pages and forms; summary.py prints the result.
- contract-diff.sh: compares our System.Web with the 4.8 reference assembly (types and every public member, with modifiers).
