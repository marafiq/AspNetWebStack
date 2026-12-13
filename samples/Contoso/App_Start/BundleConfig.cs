using System.Web.Optimization;

namespace Contoso
{
    public class BundleConfig
    {
        public static void RegisterBundles(BundleCollection bundles)
        {
            bundles.Add(new ScriptBundle("~/bundles/jquery").Include(
                "~/Scripts/jquery-{version}.js",
                "~/Scripts/jquery.unobtrusive-ajax.js"));
            bundles.Add(new StyleBundle("~/Content/css").Include("~/Content/site.css"));
            BundleTable.EnableOptimizations = true;
        }
    }
}
