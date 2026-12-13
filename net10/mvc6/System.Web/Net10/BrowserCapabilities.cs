namespace System.Web {
  // Browser capabilities for an overridden user agent (Web Pages' browser override), built on an ASP.NET Core request.
  public static class Net10BrowserCapabilities {
    public static HttpBrowserCapabilities FromUserAgent(string userAgent) {
      var core = new Microsoft.AspNetCore.Http.DefaultHttpContext { RequestServices = ((Microsoft.AspNetCore.Http.HttpContext)HttpContext.Current)?.RequestServices };
      core.Request.Headers.UserAgent = userAgent;
      HttpContext context = core;
      return context.Request.Browser;
    }
  }
}
