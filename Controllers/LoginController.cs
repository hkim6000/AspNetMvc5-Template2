using System.Threading.Tasks;
using System.Web.Mvc;
using AspNetMvc52.Utils;
using static AspNetMvc52.Utils.AppAcross;

namespace AspNetMvc52.Controllers
{
    public class Login
    {
        public Task<UserTicketData> Check(string username, string password)
        {
            UserTicketData user = null;

            if (username == "admin" && password == "1234")
            {
                user = new UserTicketData
                {
                    UserId = "admin",
                    UserName = "Administrator",
                    Role = "Admin",
                    SiteId = "S1000",
                    SiteName = "Main Site"
                };
            }

            return Task.FromResult(user);
        }
    }

    public class LoginController : Controller
    {
        [HttpGet]
        public ActionResult Index()
        {
            if (Request.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SignIn(string username, string password, bool rememberMe = false)
        {
            Login login = new Login();
            UserTicketData user = await login.Check(username, password);

            if (user == null)
            {
                ViewBag.Error = "Invalid username or password.";
                ViewBag.UserName = username;
                return View("Index");
            }

            user.IpAddress = Request.UserHostAddress;
            AppAcross.SignIn(HttpContext, user, rememberMe);
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SignOut()
        {
            AppAcross.SignOut(HttpContext);
            return RedirectToAction("Index");
        }
    }
}
