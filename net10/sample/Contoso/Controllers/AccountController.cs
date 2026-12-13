using System;
using System.Web;
using System.Web.Mvc;
using System.Web.Security;

namespace Contoso.Controllers
{
    // The classic forms-login controller most MVC 5 apps carry: issue a ticket with roles in UserData, honour ReturnUrl.
    public class AccountController : Controller
    {
        [AllowAnonymous]
        public ActionResult Login(string returnUrl)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost, AllowAnonymous]
        public ActionResult Login(string userName, string password, string returnUrl)
        {
            if (!(userName == "ada" && password == "lovelace") && !(userName == "bob" && password == "builder"))
            {
                ModelState.AddModelError("", "Wrong user name or password.");
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }
            var roles = userName == "ada" ? "Admin" : "";
            var ticket = new FormsAuthenticationTicket(2, userName, DateTime.Now, DateTime.Now.Add(FormsAuthentication.Timeout), false, roles, FormsAuthentication.FormsCookiePath);
            var cookie = new HttpCookie(FormsAuthentication.FormsCookieName, FormsAuthentication.Encrypt(ticket)) { HttpOnly = true };
            Response.Cookies.Add(cookie);
            if (Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        // Membership.ValidateUser through the <membership> provider, then the plain SetAuthCookie.
        [HttpPost, AllowAnonymous]
        public ActionResult MemberLogin(string userName, string password)
        {
            if (!Membership.ValidateUser(userName, password)) return new HttpStatusCodeResult(401);
            FormsAuthentication.SetAuthCookie(userName, false);
            return Content("Signed in " + Membership.GetUser(userName).Email);
        }

        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            return RedirectToAction("Index", "Home");
        }
    }
}
