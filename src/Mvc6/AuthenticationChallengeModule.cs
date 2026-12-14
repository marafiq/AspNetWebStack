// MVC answers an unauthenticated request with 401 ([Authorize], HttpUnauthorizedResult). On 4.8 an authentication module turned
// that 401 into a sign-in: the FormsAuthentication module for <authentication mode="Forms">, OWIN's cookie middleware otherwise.
// Here OWIN is gone and the app sets up .NET 10 authentication in Program.cs (AddAuthentication().AddCookie(...)), so at
// EndRequest a 401 becomes that authentication's challenge: for cookies the redirect to LoginPath, or 401 for Ajax requests.
// It runs after the FormsAuthentication module, so a Forms app's 401 is already its 302 and is left alone; an app with no
// .NET 10 authentication (no default challenge scheme) keeps the plain 401.
using System.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.SystemWebAdapters;

internal sealed class AuthenticationChallengeModule : IHttpModule
{
    public void Init(HttpApplication app) => app.EndRequest += (sender, _) =>
    {
        var context = ((HttpApplication)sender!).Context;
        if (context.Response.StatusCode != 401) return;
        var core = context.AsAspNetCore();
        if (core.Response.HasStarted) return;
        var schemes = core.RequestServices.GetService<IAuthenticationSchemeProvider>();
        if (schemes?.GetDefaultChallengeSchemeAsync().GetAwaiter().GetResult() == null) return;
        context.Response.ClearContent();
        core.ChallengeAsync().GetAwaiter().GetResult();
    };

    public void Dispose() { }
}
