// What System.Web's SessionStateModule needs from HttpApplication: whether global.asax handles Session_Start / Session_End (4.8
// hooks them to the module's Start / End events), and raising Session_End outside a request, as 4.8's HttpApplicationFactory.EndSession.
#nullable disable
using System.Web.Hosting;
using System.Web.SessionState;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SystemWebAdapters;
using Microsoft.AspNetCore.SystemWebAdapters.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.ObjectPool;

namespace System.Web;

public partial class HttpApplication
{
    internal bool HasSessionStartHandler => HasHandler(ApplicationEvent.SessionStart);

    internal bool HasSessionEndHandler => HasHandler(ApplicationEvent.SessionEnd);

    private bool HasHandler(ApplicationEvent appEvent)
        => (_events is not null && _events.ContainsKey(appEvent)) || (_appEvents is not null && _appEvents.ContainsKey(appEvent));

    // 4.8 runs Session_End on a pooled application instance with no request; HttpContext.Current is null and this.Session is the
    // ended session.
    internal static void EndSession(HttpSessionState session)
    {
        if (!HostingEnvironmentAccessor.TryGet(out var hosting) || hosting.Services.GetService<ObjectPool<HttpApplication>>() is not { } pool)
        {
            return;
        }

        var app = pool.Get();
        try
        {
            using var scope = hosting.Services.CreateScope();
            var context = new DefaultHttpContext { RequestServices = scope.ServiceProvider }.AsSystemWeb();
            context.Items[SessionStateHooks.SessionKey] = session;
            app.Context = context;
            app.InvokeEvent(ApplicationEvent.SessionEnd);
        }
        finally
        {
            pool.Return(app);
        }
    }
}
