// 4.8's HttpContext.RequiresSessionState and ReadOnlySessionState: the SessionStateBehavior set for the request (endpoint
// metadata or SetSessionStateBehavior), and for Default the handler's IRequiresSessionState / IReadOnlySessionState.
#nullable disable
using System.Web.SessionState;
using Microsoft.AspNetCore.SystemWebAdapters.Features;

namespace System.Web;

public partial class HttpContext
{
    private SessionStateBehavior SessionBehavior => Context.Features.Get<ISessionStateFeature>()?.Behavior ?? SessionStateBehavior.Default;

    internal bool RequiresSessionState => SessionBehavior switch
    {
        SessionStateBehavior.Required or SessionStateBehavior.ReadOnly => true,
        SessionStateBehavior.Disabled => false,
        _ => Handler is IRequiresSessionState,
    };

    internal bool ReadOnlySessionState => SessionBehavior switch
    {
        SessionStateBehavior.ReadOnly => true,
        SessionStateBehavior.Default => Handler is IReadOnlySessionState,
        _ => false,
    };
}
