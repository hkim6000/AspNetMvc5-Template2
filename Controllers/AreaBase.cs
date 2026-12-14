using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;
using AspNetMvc52.Utils;
using static AspNetMvc52.Utils.AppAcross;

namespace AspNetMvc52.Controllers
{
    [AppAuthorize]
    public abstract class AreaBase : Controller
    {
        protected UserTicketData CurrentUser
        {
            get { return AppAcross.CurrentUser(); }
        }

        protected ActionResult Ok(object data = null)
        {
            return AppAcross.Json(true, data, string.Empty);
        }

        protected ActionResult Fail(string msg)
        {
            return AppAcross.Json(false, null, msg);
        }

        protected override void OnAuthorization(AuthorizationContext filterContext)
        {
            base.OnAuthorization(filterContext);

            HttpRequestBase request = filterContext.HttpContext.Request;
            if (request.HttpMethod != "POST") return;
            if (!request.IsAuthenticated) return;

            HttpCookie cookie = request.Cookies[AntiForgeryConfig.CookieName];
            try
            {
                AntiForgery.Validate(cookie == null ? null : cookie.Value, request.Headers["RequestVerificationToken"]);
            }
            catch (HttpAntiForgeryException)
            {
                filterContext.Result = Fail("Request check failed. Reload the page.");
            }
        }
    }
}
