using System;
using System.Web.Mvc;
using Contoso.Models;

namespace Contoso.Controllers
{
    public class HomeController : Controller
    {
        // App_GlobalResources lookups, as resource-driven validation messages and labels use them.
        public ActionResult Resource(string culture = "")
        {
            var c = string.IsNullOrEmpty(culture) ? System.Globalization.CultureInfo.InvariantCulture : new System.Globalization.CultureInfo(culture);
            return Content((string)HttpContext.GetGlobalResourceObject("Strings", "Hello", c));
        }

        // Breadcrumb from System.Web.SiteMap, as MVC 5 apps (and MvcSiteMapProvider) build it.
        public ActionResult Crumbs()
        {
            var parts = new System.Collections.Generic.List<string>();
            for (var n = System.Web.SiteMap.Provider.FindSiteMapNode("/Home/Resource"); n != null; n = n.ParentNode) parts.Insert(0, n.Title);
            return Content(string.Join(" > ", parts) + " | children: " + System.Web.SiteMap.RootNode.ChildNodes.Count);
        }

        public ActionResult Index()
        {
            ViewBag.Title = "Home";
            return View(new Person { Name = "Ada", Age = 36 });
        }

        public ActionResult Product(int id)
        {
            return Content("Product " + id + ", link back: " + Url.Action("Index", "Home") + ", self: " + Url.RouteUrl("Product", new { id = id + 1 }));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Greet(Person person)
        {
            if (!ModelState.IsValid)
            {
                return PartialView("_Errors");
            }
            return PartialView("_Greeting", person);
        }

        public ActionResult Data(int count = 3)
        {
            var items = new object[count];
            for (int i = 0; i < count; i++) items[i] = new { Id = i, Name = "Item " + i };
            return Json(new { count, items }, JsonRequestBehavior.AllowGet);
        }

        [ChildActionOnly]
        public ActionResult Clock()
        {
            return PartialView("_Clock", new DateTime(2026, 12, 13, 9, 30, 0));
        }

        public ActionResult Boom()
        {
            throw new InvalidOperationException("boom");
        }

        [OutputCache(Duration = 60, VaryByParam = "id")]
        public ActionResult Cached(int id = 0)
        {
            return Content("Cached " + id + " at " + DateTime.UtcNow.Ticks);
        }

        [OutputCache(CacheProfile = "Short")]
        public ActionResult Profiled()
        {
            return Content("Profiled at " + DateTime.UtcNow.Ticks);
        }

        // Request validation: HTML in Title is refused, Body is [AllowHtml], and [ValidateInput(false)] turns it off.
        [HttpPost]
        public ActionResult Comment(Comment c)
        {
            return Content("Comment " + c.Title + " | " + c.Body);
        }

        [HttpPost, ValidateInput(false)]
        public ActionResult RawComment(Comment c)
        {
            return Content("Raw " + c.Title);
        }

        public ActionResult Search(string q)
        {
            return Content("Search " + Request.QueryString["q"]);
        }

        [Authorize]
        public ActionResult Secret()
        {
            return Content("Secret for " + User.Identity.Name + " (" + User.Identity.AuthenticationType + ")");
        }

        [Authorize(Roles = "Admin")]
        public ActionResult Admin()
        {
            return Content("Admin area for " + User.Identity.Name);
        }

        // Roles come from <roleManager>: RoleManagerModule wraps the user in a RolePrincipal.
        [Authorize(Roles = "Editors")]
        public ActionResult Editors()
        {
            return Content("Editors area for " + User.Identity.Name + " (" + User.GetType().Name + ", roles: " + string.Join(",", System.Web.Security.Roles.GetRolesForUser()) + ")");
        }

        public ActionResult Go()
        {
            return RedirectToAction("Product", new { id = 7 });
        }
    }
}
