# MVC 6: MVC 5.3 on .NET 10 — working notes (Dec 13, 2026)

Scope: MVC 5.3, Web Pages 3, Razor 3, the Ajax helpers and the System.Web API under them. Web Forms (.aspx, .ascx,
.master, .ashx files) is out of scope by the owner's decision; Web Forms pages answer a clear PlatformNotSupportedException.
Legacy diagnostics packages (ELMAH's pages, Glimpse) are out of scope; apps drop them for ASP.NET Core logging and diagnostics.

## Layout
- System.Web/: the 4.8 public API (Generated/ from the reference assemblies, Net10/ the ported bodies).
- adapters/Core, adapters/CoreServices: Microsoft.AspNetCore.SystemWebAdapters 2.3.0, patched to behave like 4.8.
- Mvc6.Host/: runs an app folder (`dotnet mvc6host.dll <app> --urls ...`). BinLoader rewrites calls to APIs .NET 10
  removed into System.Web.Net10.FrameworkShims (copies cached in /tmp/mvc6-shadow).

## 4.8 behaviors kept (each covered by verify.sh)
- Pipeline: Global.asax events after module events (integrated mode); async events (AddOnBeginRequestAsync etc.) awaited,
  no thread blocked; errors in events go through Application_Error then the error page.
- Session: loads asynchronously, only for handlers that need it; InProc keeps live objects.
- Response: Content-Type defaults and charset as 4.8; Response.Flush() sends what is buffered; BufferOutput=false streams;
  Content-Length fixed when modules append to a static file; synchronous IO allowed as 4.8 apps expect.
- Request: Form, QueryString, Headers, ServerVariables, Params answer by index, through Keys, and copy into a
  NameValueCollection; Params merges all four as 4.8; PathInfo split after a mapped handler segment as IIS.
- Handlers: the app's own <handlers>/<httpHandlers>, including inside <location path>, wildcard paths, verbs,
  resourceType=File, IHttpHandlerFactory with ReleaseHandler.
- Static files: IIS's default request-filtering deny list plus .cshtml, .vbhtml, .aspx, .ashx, .asmx, .svc, .axd, .dll, .pdb.

## Proof
- verify.sh: 63 end-to-end checks on sample/Contoso (net48 binaries, unchanged). e2e/ajax-jsdom.mjs: 5 Ajax checks.
- shutdown-check.sh (run it alone): Stop then Application_End.
- loadtest: 500 users x 20 rounds, 45,183 requests, 0 failures, about 7,000 req/s, p95 about 220 ms.
- run-tests.sh: MVC 5.3's own suites, 8,142 of 8,352 pass (failures: 49 Web Forms view engine, 84 GDI+ WebImage,
  12 Thread.Abort, 3 BinaryFormatter, the rest .NET Framework error wording, exception types and culture data).
- realapps (tools/crawlall.sh + summary.py): 71 open-source MVC 5 apps (Apress Pro ASP.NET MVC 5 and Platform books,
  aspnet/samples) built for net48 and served unchanged; 545 pages and 53 POST forms crawled.

## Rules for working on the tree
- Never run run.sh, shutdown-check.sh or a pkill of the 5080 host in the same shell command as anything else.
- MSBUILDDISABLENODEREUSE=1 for builds.
