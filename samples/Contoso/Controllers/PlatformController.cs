using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Configuration;
using System.Web.Mvc;
using System.Web.WebSockets;

namespace Contoso.Controllers
{
    // Platform features MVC 5 apps lean on beyond MVC itself: session, profile, typed config, web sockets, tracing.
    // An app-registered handler (Web.config <handlers>): IIS splits /probe.axd/extra into FilePath and PathInfo.
    public class ProbeHandler : IHttpHandler
    {
        public bool IsReusable => true;
        public void ProcessRequest(HttpContext context) => context.Response.Write(context.Request.FilePath + "|" + context.Request.PathInfo);
    }

    public class PlatformController : Controller
    {
        // Request collections answer by index, through Keys, and copy into a NameValueCollection, as on 4.8.
        [HttpPost]
        public ActionResult Collections()
        {
            var form = Request.Form;
            var keys = string.Join(",", System.Linq.Enumerable.Cast<string>(form.Keys));
            var headers = new System.Collections.Specialized.NameValueCollection(Request.Headers);
            var query = new System.Collections.Specialized.NameValueCollection();
            query.Add(Request.QueryString);
            var p = Request.Params;
            return Content(keys + " " + form.GetKey(1) + "=" + form[1] + " " + headers["X-Probe"] + " " + query.GetKey(0) + "=" + query[0]
                + " " + p["b"] + " " + (System.Array.IndexOf(p.AllKeys, "q") >= 0 && System.Array.IndexOf(p.AllKeys, "a") >= 0));
        }

        // Response.Flush() sends what is buffered so far; the rest follows.
        public void Flushed()
        {
            Response.Write("first ");
            Response.Flush();
            Thread.Sleep(1500);
            Response.Write("second");
        }

        // BufferOutput off: writes go straight to the client.
        public void Unbuffered()
        {
            Response.BufferOutput = false;
            Response.ContentType = "text/plain";
            Response.Write("streamed ");
            Response.Write("output");
        }

        public ActionResult Counter()
        {
            var n = (Session["n"] as int? ?? 0) + 1;
            Session["n"] = n;
            // InProc keeps live objects: no serialization, any type.
            var seen = Session["seen"] as System.Collections.Generic.List<DateTime> ?? new System.Collections.Generic.List<DateTime>();
            seen.Add(DateTime.UtcNow);
            Session["seen"] = seen;
            return Content("count " + n + " list " + seen.Count);
        }

        [Authorize]
        public ActionResult Profile()
        {
            var visits = (int)HttpContext.Profile["Visits"] + 1;
            HttpContext.Profile["Visits"] = visits;
            return Content(HttpContext.Profile["Color"] + " " + visits + " saves " + Providers.MemProfileProvider.Saves);
        }

        public ActionResult Config()
        {
            var rt = (HttpRuntimeSection)WebConfigurationManager.GetSection("system.web/httpRuntime");
            var ce = (CustomErrorsSection)WebConfigurationManager.GetSection("system.web/customErrors");
            var auth = (AuthenticationSection)WebConfigurationManager.GetSection("system.web/authentication");
            var pages = (PagesSection)WebConfigurationManager.GetSection("system.web/pages");
            return Content(rt.MaxRequestLength + " " + rt.ExecutionTimeout.TotalSeconds + " " + ce.Mode + " " + auth.Forms.LoginUrl + " " + pages.Namespaces[0].Namespace);
        }

        public ActionResult Socket()
        {
            if (!HttpContext.IsWebSocketRequest) return new HttpStatusCodeResult(400);
            HttpContext.AcceptWebSocketRequest(async ctx =>
            {
                var ws = ctx.WebSocket;
                var buf = new byte[1024];
                while (ws.State == WebSocketState.Open)
                {
                    var r = await ws.ReceiveAsync(new ArraySegment<byte>(buf), CancellationToken.None);
                    if (r.MessageType == WebSocketMessageType.Close) { await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None); break; }
                    var reply = Encoding.UTF8.GetBytes("echo " + Encoding.UTF8.GetString(buf, 0, r.Count));
                    await ws.SendAsync(new ArraySegment<byte>(reply), WebSocketMessageType.Text, true, CancellationToken.None);
                }
            });
            return new EmptyResult();
        }

        static string _lastTrace = "none";
        public ActionResult Traced()
        {
            HttpContext.Trace.TraceFinished += (s, e) => { var n = 0; foreach (TraceContextRecord rec in e.TraceRecords) if (rec.Category == "app") n++; _lastTrace = "records " + n; };
            HttpContext.Trace.Write("app", "one");
            HttpContext.Trace.Warn("app", "two");
            return Content("ok");
        }

        public ActionResult LastTrace() => Content(_lastTrace);
    
        public ActionResult DbResource(string culture = "")
        {
            var c = string.IsNullOrEmpty(culture) ? System.Globalization.CultureInfo.InvariantCulture : new System.Globalization.CultureInfo(culture);
            return Content((string)HttpContext.GetGlobalResourceObject("Db", "Greeting", c));
        }

        // Raises a custom web event and lists the event codes the recorder has seen.
        public ActionResult Health()
        {
            new Contoso.Providers.ContosoEvent("from the sample", this).Raise();
            var codes = new System.Collections.Generic.SortedSet<int>();
            lock (Contoso.Providers.RecordingEventProvider.Events)
                foreach (var e in Contoso.Providers.RecordingEventProvider.Events) codes.Add(e.EventCode);
            return Content(string.Join(",", codes));
        }

        public ActionResult LastAppError() => Content(MvcApplication.LastAppError);

        public ActionResult Boom() { throw new System.InvalidOperationException("boom"); }
    }
}
