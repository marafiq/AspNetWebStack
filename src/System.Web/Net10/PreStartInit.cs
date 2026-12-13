// The host tells System.Web where it is in start-up, as 4.8's BuildManager tracked it.
using System.ComponentModel;
using System.Web.Hosting;

namespace System.Web.Net10
{
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static class PreStartInit
    {
        // Called by the host around the PreApplicationStart methods (0 = before, 1 = during, 2 = after).
        public static void SetStage(int stage) => System.Web.Compilation.BuildManager.PreStartInitStage = (System.Web.Compilation.PreStartInitStage)stage;
        // Membership and Roles create their default provider only after PreApplicationStart, as 4.8 did.
        internal static bool CanInitializeDefaultProvider =>
            !HostingEnvironment.IsHosted || System.Web.Compilation.BuildManager.PreStartInitStage == System.Web.Compilation.PreStartInitStage.AfterPreStartInit;
    }
}
