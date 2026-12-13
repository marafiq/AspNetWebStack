// 4.8's System.Web.Handlers.TraceHandler (Handlers/TraceHandler.cs), the trace.axd handler, and the per-request trace data
// 4.8's TraceContext collected for it (UI/TraceContext.cs InitMaster / InitRequest / EndRequest): a DataSet with 4.8's table and
// column names, built here once the request ends (TraceProfile.RequestDataFactory) instead of while the request runs, so the
// headers, form and query string are the ones at the end of the request. The adapters' TraceProfile keeps the last
// <trace requestLimit> requests as 4.8's Profiler did.
// The pages are written as plain HTML with 4.8's style sheet, markup and texts; 4.8 rendered the same tables with Web Forms
// controls (Table, TableRow, HtmlAnchor), which this runtime does not have. The Control Tree table stays empty: there are no
// Web Forms pages. <deployment retail="true"> is not read (trace.axd is not disabled by it).
#nullable disable
using System.Collections;
using System.Collections.Specialized;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using System.Web.SessionState;

namespace System.Web.Handlers {
  public class TraceHandler : IHttpHandler {
    const string _style =
      "<style type=\"text/css\">\r\n" +
      "span.tracecontent b { color:white }\r\n" +
      "span.tracecontent { background-color:white; color:black;font: 10pt verdana, arial; }\r\n" +
      "span.tracecontent table { clear:left; font: 10pt verdana, arial; cellspacing:0; cellpadding:0; margin-bottom:25}\r\n" +
      "span.tracecontent tr.subhead { background-color:#cccccc;}\r\n" +
      "span.tracecontent th { padding:0,3,0,3 }\r\n" +
      "span.tracecontent th.alt { background-color:black; color:white; padding:3,3,2,3; }\r\n" +
      "span.tracecontent td { color: black; padding:0,3,0,3; text-align: left }\r\n" +
      "span.tracecontent td.err { color: red; }\r\n" +
      "span.tracecontent tr.alt { background-color:#eeeeee }\r\n" +
      "span.tracecontent h1 { font: 24pt verdana, arial; margin:0,0,0,0}\r\n" +
      "span.tracecontent h2 { font: 18pt verdana, arial; margin:0,0,0,0}\r\n" +
      "span.tracecontent h3 { font: 12pt verdana, arial; margin:0,0,0,0}\r\n" +
      "span.tracecontent th a { color:darkblue; font: 8pt verdana, arial; }\r\n" +
      "span.tracecontent a { color:darkblue;text-decoration:none }\r\n" +
      "span.tracecontent a:hover { color:darkblue;text-decoration:underline; }\r\n" +
      "span.tracecontent div.outer { width:90%; margin:15,15,15,15}\r\n" +
      "span.tracecontent table.viewmenu td { background-color:#006699; color:white; padding:0,5,0,5; }\r\n" +
      "span.tracecontent table.viewmenu td.end { padding:0,0,0,0; }\r\n" +
      "span.tracecontent table.viewmenu a {color:white; font: 8pt verdana, arial; }\r\n" +
      "span.tracecontent table.viewmenu a:hover {color:white; font: 8pt verdana, arial; }\r\n" +
      "span.tracecontent a.tinylink {color:darkblue; background-color:black; font: 8pt verdana, arial;text-decoration:underline;}\r\n" +
      "span.tracecontent a.link {color:darkblue; text-decoration:underline;}\r\n" +
      "span.tracecontent div.buffer {padding-top:7; padding-bottom:17;}\r\n" +
      "span.tracecontent .small { font: 8pt verdana, arial }\r\n" +
      "span.tracecontent table td { padding-right:20 }\r\n" +
      "span.tracecontent table td.nopad { padding-right:5 }\r\n" +
      "</style>\r\n";

    HttpContext _context;
    HttpResponse _response;
    HttpRequest _request;
    TextWriter _writer;

    public TraceHandler() { }

    protected void ProcessRequest(HttpContext context) => ((IHttpHandler)this).ProcessRequest(context);

    protected bool IsReusable => ((IHttpHandler)this).IsReusable;

    void IHttpHandler.ProcessRequest(HttpContext context) {
      // trace.axd itself is never traced.
      context.Trace.IsEnabled = false;

      if (!context.Request.IsLocal && TraceProfile.LocalOnly)
        throw new HttpException(403, TraceSR.Trace_Error_LocalOnly_Description);
      if (!TraceProfile.IsConfigEnabled)
        throw new HttpException(TraceSR.Trace_Error_Enabled_Description);

      _context = context;
      _response = context.Response;
      _request = context.Request;
      _response.ContentType = "text/html";
      _writer = _response.Output;

      IList datasets = TraceProfile.GetData();

      // First check if we should clear the data.
      if (_request.QueryString["clear"] != null) {
        TraceProfile.ClearData();
        string url = _request.RawUrl;
        _response.Redirect(url.Substring(0, url.IndexOf("?", StringComparison.Ordinal)));
        return;
      }

      _writer.Write("<html>\r\n");
      _writer.Write("<head>\r\n");
      _writer.Write(StyleSheet);
      _writer.Write("</head>\r\n");
      _writer.Write("<body>\r\n");
      _writer.Write("<span class=\"tracecontent\">\r\n");

      // Then check if we are drilling down.
      string strid = _request.QueryString["id"];
      if (strid != null && int.TryParse(strid, NumberStyles.Integer, CultureInfo.InvariantCulture, out int index) && index >= 0 && index < datasets.Count) {
        ShowDetails((DataSet)datasets[index]);
        ShowVersionDetails();
        _writer.Write("</span>\r\n</body>\r\n</html>\r\n");
        return;
      }

      ShowRequests(datasets);
      ShowVersionDetails();
      _writer.Write("</span>\r\n</body>\r\n</html>\r\n");
    }

    bool IHttpHandler.IsReusable => false;

    protected void ShowDetails(DataSet data) {
      if (data == null) return;

      _writer.Write("<h1>" + TraceSR.Get("Trace_Request_Details") + "</h1><br>");
      WriteDetailsTable(data.Tables["Trace_Request"]);
      WriteTraceTable(data.Tables["Trace_Trace_Information"]);
      WriteControlTable(data.Tables["Trace_Control_Tree"]);
      WriteTable(data.Tables["Trace_Session_State"], true);
      WriteTable(data.Tables["Trace_Application_State"], true);
      WriteTable(data.Tables["Trace_Request_Cookies_Collection"], true);
      WriteTable(data.Tables["Trace_Response_Cookies_Collection"], true);
      WriteTable(data.Tables["Trace_Headers_Collection"], true);
      WriteTable(data.Tables["Trace_Form_Collection"], false);
      WriteTable(data.Tables["Trace_Querystring_Collection"], false);
      WriteTable(data.Tables["Trace_Server_Variables"], true);
    }

    protected void ShowVersionDetails() {
      _writer.Write("<hr width=100% size=1 color=silver>\r\n\r\n");
      _writer.Write(TraceSR.Error_Formatter_CLR_Build + Environment.Version.ToString() +
                    TraceSR.Error_Formatter_ASPNET_Build + typeof(HttpContext).Assembly.GetName().Version + "\r\n\r\n");
      _writer.Write("</font>\r\n\r\n");
    }

    protected void ShowRequests(IList data) {
      // Title, application name, physical path.
      var sb = new StringBuilder();
      sb.Append(TableStart());
      sb.Append("<tr><td>").Append(TraceSR.Get("Trace_Application_Trace")).Append("</td></tr>");
      string vroot = _request.ApplicationPath;
      int vrootLen = vroot.Length;
      sb.Append("<tr><td><h2>").Append(HttpUtility.HtmlEncode(vroot.Substring(1))).Append("<h2><p></td></tr>");
      sb.Append("<tr><td>[ <a href=\"Trace.axd?clear=1\" class=\"link\">").Append(TraceSR.Get("Trace_Clear_Current")).Append("</a> ]</td></tr>");
      sb.Append("<tr><td>").Append(TraceSR.Get("Trace_Physical_Directory")).Append(_request.PhysicalApplicationPath).Append("</td></tr>");
      sb.Append("</table>");
      _writer.Write(sb.ToString());

      // The table of requests.
      sb.Clear();
      sb.Append(TableStart());
      sb.Append("<tr><th class=\"alt\" align=\"left\" colspan=\"5\"><h3><b>").Append(TraceSR.Get("Trace_Requests_This")).Append("</b></h3></th>");
      sb.Append("<th class=\"alt\" align=\"right\">").Append(TraceSR.Get("Trace_Remaining")).Append(' ')
        .Append(TraceProfile.RequestsRemaining.ToString(NumberFormatInfo.InvariantInfo)).Append("</th></tr>");
      sb.Append("<tr class=\"subhead\" align=\"left\">");
      foreach (var h in new[] { "Trace_No", "Trace_Time_of_Request", "Trace_File", "Trace_Status_Code", "Trace_Verb" })
        sb.Append("<th>").Append(TraceSR.Get(h)).Append("</th>");
      sb.Append("<th>&nbsp</th></tr>");

      bool isAlt = true;
      for (int i = 0; i < data.Count; i++) {
        DataRow row = ((DataSet)data[i]).Tables["Trace_Request"].Rows[0];
        sb.Append(isAlt ? "<tr class=\"alt\">" : "<tr>");
        Cell(sb, (i + 1).ToString(NumberFormatInfo.InvariantInfo));
        Cell(sb, row["Trace_Time_of_Request"].ToString());
        string file = HttpUtility.HtmlEncode(row["Trace_Url"].ToString());
        Cell(sb, file.Length >= vrootLen ? file.Substring(vrootLen) : file);
        Cell(sb, row["Trace_Status_Code"].ToString());
        Cell(sb, row["Trace_Request_Type"].ToString());
        Cell(sb, "<a href=\"Trace.axd?id=" + i.ToString(CultureInfo.InvariantCulture) + "\" class=\"link\"><nobr>" + TraceSR.Get("Trace_View_Details") + "</a>");
        sb.Append("</tr>");
        isAlt = !isAlt;
      }
      sb.Append("</table>");
      _writer.Write(sb.ToString());
    }

    internal static string StyleSheet => _style;

    static string TableStart() => "<table cellspacing=\"0\" cellpadding=\"0\" style=\"width:100%;border-collapse:collapse;\">";

    static void Cell(StringBuilder sb, string html, string cssClass = null) =>
      sb.Append(cssClass == null ? "<td>" : "<td class=\"" + cssClass + "\">").Append(html).Append("</td>");

    static void Title(StringBuilder sb, string tableName, int colspan) =>
      sb.Append("<tr><th class=\"alt\" align=\"left\" colspan=\"").Append(colspan.ToString(CultureInfo.InvariantCulture))
        .Append("\"><h3><b>").Append(TraceSR.Get(tableName)).Append("</b></h3></th></tr>");

    void WriteDetailsTable(DataTable table) {
      var sb = new StringBuilder(TableStart());
      if (table != null && table.Rows.Count > 0) {
        DataRow row = table.Rows[0];
        Title(sb, "Trace_Request_Details", 10);
        void Pair(string name1, string value1, string name2, string value2) {
          sb.Append("<tr align=\"left\"><th>").Append(TraceSR.Get(name1)).Append(":</th>");
          Cell(sb, value1);
          sb.Append("<th>").Append(TraceSR.Get(name2)).Append(":</th>");
          Cell(sb, value2);
          sb.Append("</tr>");
        }
        Pair("Trace_Session_Id", HttpUtility.HtmlEncode(row["Trace_Session_Id"].ToString()), "Trace_Request_Type", row["Trace_Request_Type"].ToString());
        Pair("Trace_Time_of_Request", row["Trace_Time_of_Request"].ToString(), "Trace_Status_Code", row["Trace_Status_Code"].ToString());
        Pair("Trace_Request_Encoding", row["Trace_Request_Encoding"].ToString(), "Trace_Response_Encoding", row["Trace_Response_Encoding"].ToString());
      }
      _writer.Write(sb.Append("</table>").ToString());
    }

    void WriteTraceTable(DataTable table) {
      var sb = new StringBuilder(TableStart());
      if (table != null) {
        Title(sb, table.TableName, 10);
        sb.Append("<tr class=\"subhead\" align=\"left\">");
        foreach (var h in new[] { "Trace_Category", "Trace_Message", "Trace_From_First", "Trace_From_Last" })
          sb.Append("<th>").Append(TraceSR.Get(h)).Append("</th>");
        sb.Append("</tr>");
        bool isAlt = false;
        foreach (DataRowView view in table.DefaultView) {
          DataRow row = view.Row;
          bool isErr = row["Trace_Warning"].Equals("yes");
          string css = isErr ? "err" : null;
          sb.Append(isAlt ? "<tr class=\"alt\">" : "<tr>");
          Cell(sb, FormatPlainTextAsHtml(row["Trace_Category"] as string), css);
          var message = new StringBuilder(FormatPlainTextAsHtml(row["Trace_Message"] as string));
          if (row["ErrorInfoMessage"] is string errorMessage) message.Append("<br>" + FormatPlainTextAsHtml(errorMessage));
          if (row["ErrorInfoStack"] is string errorStack) message.Append("<br>" + FormatPlainTextAsHtml(errorStack));
          Cell(sb, message.ToString(), css);
          Cell(sb, FormatPotentialDouble(row["Trace_From_First"]), css);
          Cell(sb, FormatPotentialDouble(row["Trace_From_Last"]), css);
          sb.Append("</tr>");
          isAlt = !isAlt;
        }
      }
      _writer.Write(sb.Append("</table>").ToString());
    }

    void WriteControlTable(DataTable table) {
      var sb = new StringBuilder(TableStart());
      if (table != null) {
        Title(sb, table.TableName, 5);
        sb.Append("<tr class=\"subhead\" align=\"left\">");
        foreach (var h in new[] { "Trace_Control_Id", "Trace_Type", "Trace_Render_Size_children", "Trace_Viewstate_Size_Nochildren", "Trace_Controlstate_Size_Nochildren" })
          sb.Append("<th>").Append(TraceSR.Get(h)).Append("</th>");
        sb.Append("</tr>");
      }
      _writer.Write(sb.Append("</table>").ToString());
    }

    void WriteTable(DataTable table, bool encodeSpaces) {
      var sb = new StringBuilder(TableStart());
      if (table != null) {
        Title(sb, table.TableName, 10);
        sb.Append("<tr class=\"subhead\" align=\"left\">");
        foreach (DataColumn column in table.Columns) sb.Append("<th>").Append(TraceSR.Get(column.ColumnName)).Append("</th>");
        sb.Append("</tr>");
        bool isAlt = false;
        foreach (DataRow row in table.Rows) {
          sb.Append(isAlt ? "<tr class=\"alt\">" : "<tr>");
          foreach (object cell in row.ItemArray) {
            string temp = HttpUtility.HtmlEncode(cell.ToString());
            if (encodeSpaces) temp = FormatPlainTextSpacesAsHtml(temp);
            Cell(sb, temp.Length != 0 ? temp : "&nbsp;");
          }
          sb.Append("</tr>");
          isAlt = !isAlt;
        }
      }
      _writer.Write(sb.Append("</table>").ToString());
    }

    // Pretty-prints double values (no scientific notation).
    static string FormatPotentialDouble(object o) => o is double d ? d.ToString("F6", CultureInfo.CurrentCulture) : o.ToString();

    // 4.8's HttpUtility.FormatPlainTextAsHtml: HTML-encodes and turns line breaks into <br>.
    static string FormatPlainTextAsHtml(string s) {
      if (s == null) return null;
      var sb = new StringBuilder();
      int cb = s.Length;
      char prevCh = '\0';
      for (int i = 0; i < cb; i++) {
        char ch = s[i];
        switch (ch) {
          case '<': sb.Append("&lt;"); break;
          case '>': sb.Append("&gt;"); break;
          case '"': sb.Append("&quot;"); break;
          case '&': sb.Append("&amp;"); break;
          case ' ': if (prevCh == ' ') sb.Append("&nbsp;"); else sb.Append(ch); break;
          case '\r': break;
          case '\n': sb.Append("<br>"); break;
          default:
            if (ch >= 160 && ch < 256) sb.Append("&#").Append(((int)ch).ToString(NumberFormatInfo.InvariantInfo)).Append(';');
            else sb.Append(ch);
            break;
        }
        prevCh = ch;
      }
      return sb.ToString();
    }

    // 4.8's HttpUtility.FormatPlainTextSpacesAsHtml.
    static string FormatPlainTextSpacesAsHtml(string s) {
      if (s == null) return null;
      var sb = new StringBuilder();
      foreach (char ch in s) {
        if (ch == ' ') sb.Append("&nbsp;");
        else sb.Append(ch);
      }
      return sb.ToString();
    }

    // ---- The request data (4.8's TraceContext DataSet), built when a traced request ends. ----

    const string NULLSTRING = "<null>";

    internal static object CreateRequestData(HttpContext context, TraceContext trace) {
      DataSet data = CreateMaster();

      DataRow row = data.Tables["Trace_Request"].NewRow();
      row["Trace_Time_of_Request"] = context.Timestamp.ToString("G");
      string url = context.Request.RawUrl;
      int loc = url.IndexOf("?", StringComparison.Ordinal);
      if (loc != -1) url = url.Substring(0, loc);
      row["Trace_Url"] = url;
      row["Trace_Request_Type"] = context.Request.HttpMethod;
      try { row["Trace_Request_Encoding"] = context.Request.ContentEncoding.EncodingName; } catch { }
      row["Trace_Status_Code"] = context.Response.StatusCode;
      try { row["Trace_Response_Encoding"] = context.Response.ContentEncoding.EncodingName; } catch { }
      data.Tables["Trace_Request"].Rows.Add(row);

      TraceMode mode = trace?.TraceMode ?? TraceMode.SortByTime;

      // Trace records with their times relative to the first and the previous record.
      if (trace != null) {
        DataTable info = data.Tables["Trace_Trace_Information"];
        var times = trace.RecordTimestamps;
        int i = 0;
        long first = -1, last = -1;
        foreach (TraceContextRecord record in trace.TraceRecords) {
          DataRow r = info.NewRow();
          r["Trace_Category"] = record.Category ?? string.Empty;
          r["Trace_Message"] = record.Message ?? string.Empty;
          r["Trace_Warning"] = record.IsWarning ? "yes" : "no";
          if (record.ErrorInfo != null) {
            r["ErrorInfoMessage"] = record.ErrorInfo.Message;
            r["ErrorInfoStack"] = record.ErrorInfo.StackTrace;
          }
          long t = i < times.Count ? times[i] : 0;
          if (first != -1) r["Trace_From_First"] = (double)(t - first) / Diagnostics.Stopwatch.Frequency;
          else first = t;
          if (last != -1) r["Trace_From_Last"] = (double)(t - last) / Diagnostics.Stopwatch.Frequency;
          last = t;
          info.Rows.Add(r);
          i++;
        }
      }
      data.Tables["Trace_Trace_Information"].DefaultView.Sort = mode == TraceMode.SortByCategory ? "Trace_Category" : "Trace_From_First";

      Try(() => AddCollection(data, "Trace_Headers_Collection", context.Request.Unvalidated.Headers));
      Try(() => AddCollection(data, "Trace_Response_Headers_Collection", context.Response.Headers));
      Try(() => AddCollection(data, "Trace_Form_Collection", context.Request.Unvalidated.Form));
      Try(() => AddCollection(data, "Trace_Querystring_Collection", context.Request.Unvalidated.QueryString));
      Try(() => AddCollection(data, "Trace_Server_Variables", context.Request.ServerVariables));

      // Application state.
      Try(() => {
        HttpApplicationState application = context.Application;
        application.Lock();
        try {
          foreach (string key in application.AllKeys) {
            DataRow r = data.Tables["Trace_Application_State"].NewRow();
            r["Trace_Application_Key"] = key ?? NULLSTRING;
            object value = application[key];
            r["Trace_Type"] = value != null ? value.GetType().ToString() : NULLSTRING;
            r["Trace_Value"] = value != null ? value.ToString() : NULLSTRING;
            data.Tables["Trace_Application_State"].Rows.Add(r);
          }
        }
        finally {
          application.UnLock();
        }
      });

      Try(() => AddCookies(data, "Trace_Request_Cookies_Collection", context.Request.Cookies));
      Try(() => AddCookies(data, "Trace_Response_Cookies_Collection", context.Response.Cookies));

      // Session state.
      Try(() => {
        HttpSessionState session = context.Session;
        if (session == null) return;
        try { data.Tables["Trace_Request"].Rows[0]["Trace_Session_Id"] = HttpUtility.UrlEncode(session.SessionID); } catch { }
        foreach (string key in session.Keys) {
          DataRow r = data.Tables["Trace_Session_State"].NewRow();
          r["Trace_Session_Key"] = key ?? NULLSTRING;
          object value = session[key];
          r["Trace_Type"] = value != null ? value.GetType().ToString() : NULLSTRING;
          r["Trace_Value"] = value != null ? value.ToString() : NULLSTRING;
          data.Tables["Trace_Session_State"].Rows.Add(r);
        }
      });

      return data;
    }

    static void Try(Action action) {
      try { action(); }
      catch { /* As in 4.8, a collection that can't be read is left out of the trace. */ }
    }

    static void AddCollection(DataSet data, string table, NameValueCollection collection) {
      if (collection == null) return;
      foreach (string key in collection.AllKeys) {
        DataRow r = data.Tables[table].NewRow();
        r["Trace_Name"] = key;
        r["Trace_Value"] = collection[key];
        data.Tables[table].Rows.Add(r);
      }
    }

    static void AddCookies(DataSet data, string table, HttpCookieCollection cookies) {
      for (int i = 0; i < cookies.Count; i++) {
        HttpCookie cookie = cookies[i];
        DataRow r = data.Tables[table].NewRow();
        r["Trace_Name"] = cookie.Name;
        if (cookie.Values.HasKeys()) {
          var sb = new StringBuilder();
          foreach (string key in cookie.Values) sb.Append('(').Append(key).Append('=').Append(cookie[key]).Append(")  ");
          r["Trace_Value"] = sb.ToString();
        }
        else {
          r["Trace_Value"] = cookie.Value;
        }
        r["Trace_Size"] = (cookie.Name?.Length ?? 0) + (cookie.Value?.Length ?? 0) + 1; // plus 1 for =
        data.Tables[table].Rows.Add(r);
      }
    }

    // 4.8's TraceContext.InitMaster schema.
    static DataSet CreateMaster() {
      var set = new DataSet { Locale = CultureInfo.InvariantCulture };
      Type str = typeof(string), i32 = typeof(int), dbl = typeof(double);
      DataTable t;

      t = set.Tables.Add("Trace_Request");
      t.Columns.Add("Trace_No", i32);
      t.Columns.Add("Trace_Time_of_Request", str);
      t.Columns.Add("Trace_Url", str);
      t.Columns.Add("Trace_Request_Type", str);
      t.Columns.Add("Trace_Status_Code", i32);
      t.Columns.Add("Trace_Session_Id", str);
      t.Columns.Add("Trace_Request_Encoding", str);
      t.Columns.Add("Trace_Response_Encoding", str);

      t = set.Tables.Add("Trace_Control_Tree");
      t.Columns.Add("Trace_Parent_Id", str);
      t.Columns.Add("Trace_Control_Id", str);
      t.Columns.Add("Trace_Type", str);
      t.Columns.Add("Trace_Render_Size", i32);
      t.Columns.Add("Trace_Viewstate_Size", i32);
      t.Columns.Add("Trace_Controlstate_Size", i32);

      t = set.Tables.Add("Trace_Session_State");
      t.Columns.Add("Trace_Session_Key", str);
      t.Columns.Add("Trace_Type", str);
      t.Columns.Add("Trace_Value", str);

      t = set.Tables.Add("Trace_Application_State");
      t.Columns.Add("Trace_Application_Key", str);
      t.Columns.Add("Trace_Type", str);
      t.Columns.Add("Trace_Value", str);

      foreach (var name in new[] { "Trace_Request_Cookies_Collection", "Trace_Response_Cookies_Collection" }) {
        t = set.Tables.Add(name);
        t.Columns.Add("Trace_Name", str);
        t.Columns.Add("Trace_Value", str);
        t.Columns.Add("Trace_Size", i32);
      }

      foreach (var name in new[] { "Trace_Headers_Collection", "Trace_Response_Headers_Collection", "Trace_Form_Collection", "Trace_Querystring_Collection" }) {
        t = set.Tables.Add(name);
        t.Columns.Add("Trace_Name", str);
        t.Columns.Add("Trace_Value", str);
      }

      t = set.Tables.Add("Trace_Trace_Information");
      t.Columns.Add("Trace_Category", str);
      t.Columns.Add("Trace_Warning", str);
      t.Columns.Add("Trace_Message", str);
      t.Columns.Add("Trace_From_First", dbl);
      t.Columns.Add("Trace_From_Last", dbl);
      t.Columns.Add("ErrorInfoMessage", str);
      t.Columns.Add("ErrorInfoStack", str);

      t = set.Tables.Add("Trace_Server_Variables");
      t.Columns.Add("Trace_Name", str);
      t.Columns.Add("Trace_Value", str);

      return set;
    }
  }

  // Messages from the .NET Framework System.Web resources (reference source System.Web.txt) used by trace.axd.
  internal static class TraceSR {
    internal const string Error_Formatter_CLR_Build = "Microsoft .NET Framework Version:";
    internal const string Error_Formatter_ASPNET_Build = "; ASP.NET Version:";
    internal const string Trace_Error_LocalOnly_Description = "The current trace settings prevent trace.axd from being viewed remotely (for security reasons).  It could, however, be viewed by browsers running on the local server machine.";
    internal const string Trace_Error_Enabled_Description = "Trace.axd is not enabled in the configuration file for this application.  Note: Trace is never enabled when <deployment retail=true />";

    static readonly Hashtable s_texts = new Hashtable {
      ["Trace_Request"] = "Request",
      ["Trace_Status_Code"] = "Status Code",
      ["Trace_Trace_Information"] = "Trace Information",
      ["Trace_Category"] = "Category",
      ["Trace_From_First"] = "From First(s)",
      ["Trace_Message"] = "Message",
      ["Trace_Warning"] = "Warning",
      ["Trace_From_Last"] = "From Last(s)",
      ["Trace_Control_Tree"] = "Control Tree",
      ["Trace_Control_Id"] = "Control UniqueID",
      ["Trace_Parent_Id"] = "Parent Id",
      ["Trace_Type"] = "Type",
      ["Trace_Viewstate_Size"] = "ViewState Size",
      ["Trace_Controlstate_Size"] = "ControlState Size",
      ["Trace_Render_Size"] = "Render Size",
      ["Trace_Session_State"] = "Session State",
      ["Trace_Application_State"] = "Application State",
      ["Trace_Request_Cookies_Collection"] = "Request Cookies Collection",
      ["Trace_Response_Cookies_Collection"] = "Response Cookies Collection",
      ["Trace_Headers_Collection"] = "Headers Collection",
      ["Trace_Response_Headers_Collection"] = "Response Headers Collection",
      ["Trace_Form_Collection"] = "Form Collection",
      ["Trace_Querystring_Collection"] = "Querystring Collection",
      ["Trace_Server_Variables"] = "Server Variables",
      ["Trace_Time_of_Request"] = "Time of Request",
      ["Trace_Url"] = "URL",
      ["Trace_Request_Type"] = "Request Type",
      ["Trace_Request_Encoding"] = "Request Encoding",
      ["Trace_Name"] = "Name",
      ["Trace_Value"] = "Value",
      ["Trace_Response_Encoding"] = "Response Encoding",
      ["Trace_Session_Id"] = "Session Id",
      ["Trace_No"] = "No.",
      ["Trace_Application_Key"] = "Application Key",
      ["Trace_Session_Key"] = "Session Key",
      ["Trace_Size"] = "Size",
      ["Trace_Request_Details"] = "Request Details",
      ["Trace_Application_Trace"] = "<h1>Application Trace</h1>",
      ["Trace_Clear_Current"] = "clear current trace",
      ["Trace_Physical_Directory"] = "Physical Directory:",
      ["Trace_Requests_This"] = "Requests to this Application",
      ["Trace_Remaining"] = "Remaining:",
      ["Trace_File"] = "File",
      ["Trace_Verb"] = "Verb",
      ["Trace_View_Details"] = "View Details",
      ["Trace_Render_Size_children"] = "Render Size Bytes (including children)",
      ["Trace_Viewstate_Size_Nochildren"] = "ViewState Size Bytes (excluding children)",
      ["Trace_Controlstate_Size_Nochildren"] = "ControlState Size Bytes (excluding children)",
      ["Trace_Page"] = "Page",
    };

    // 4.8's SR.GetString(name): the text for a resource name; a name with no text (a custom column) comes back as is.
    internal static string Get(string name) => s_texts[name] as string ?? name;
  }
}
