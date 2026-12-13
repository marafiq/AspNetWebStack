using System.Web.Mvc;

namespace Contoso.Controllers
{
    // Protected only by <location path="Reports"> in Web.config, the way older apps lock a folder.
    public class ReportsController : Controller
    {
        public ActionResult Index() => Content("Reports for " + User.Identity.Name);
    }
}
