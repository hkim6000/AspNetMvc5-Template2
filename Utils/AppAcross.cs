using System;
using System.Linq;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web;
using System.Web.Hosting;
using System.Web.Mvc;
using System.Web.Security;
using AspNetMvc52.Controllers;
using Newtonsoft.Json;

namespace AspNetMvc52.Utils
{
    public class AppAcross
    {
        public static readonly string AppName = typeof(AppAcross).Assembly.GetName().Name;
        public static readonly string CookieName = BuildCookieName();
        public static string ErrorPrefix = "Error:";

        public const int TimeoutMinutes = 30;
        public const int RememberDays = 14;
        private const string UserKey = "AppUser";

        public static string RemoveErrorPrefix(string message)
        {
            return (message ?? string.Empty).Replace(ErrorPrefix, string.Empty);
        }

        public static ContentResult Json(bool ok, object data, string msg)
        {
            return new ContentResult
            {
                Content = JsonConvert.SerializeObject(new { ok = ok, data = data, msg = msg ?? string.Empty }),
                ContentType = "application/json",
                ContentEncoding = Encoding.UTF8
            };
        }

        public static UserTicketData CurrentUser()
        {
            HttpContext context = HttpContext.Current;
            if (context == null) return null;
            return context.Items[UserKey] as UserTicketData;
        }

        public static void SignIn(HttpContextBase context, UserTicketData user, bool remember)
        {
            DateTime now = DateTime.Now;
            DateTime expires = remember ? now.AddDays(RememberDays) : now.AddMinutes(TimeoutMinutes);
            FormsAuthenticationTicket ticket = new FormsAuthenticationTicket(
                1, user.UserId, now, expires, remember, JsonConvert.SerializeObject(user), "/");
            WriteCookie(context, ticket);
        }

        public static void SignOut(HttpContextBase context)
        {
            context.Items.Remove(UserKey);
            RemoveCookie(context);
        }

        public static void Authenticate(HttpContextBase context)
        {
            HttpCookie cookie = context.Request.Cookies[CookieName];
            if (cookie == null || string.IsNullOrEmpty(cookie.Value)) return;

            FormsAuthenticationTicket ticket = null;
            UserTicketData user = null;
            try
            {
                ticket = FormsAuthentication.Decrypt(cookie.Value);
                if (ticket != null && !ticket.Expired)
                {
                    user = JsonConvert.DeserializeObject<UserTicketData>(ticket.UserData);
                }
            }
            catch
            {
                user = null;
            }

            if (user == null || string.IsNullOrEmpty(user.UserId))
            {
                RemoveCookie(context);
                return;
            }

            GenericPrincipal principal = new GenericPrincipal(new GenericIdentity(user.UserId, "AppCookie"), user.Roles());
            context.User = principal;
            Thread.CurrentPrincipal = principal;
            context.Items[UserKey] = user;

            FormsAuthenticationTicket renewed = FormsAuthentication.RenewTicketIfOld(ticket);
            if (renewed != null && renewed != ticket)
            {
                WriteCookie(context, renewed);
            }
        }

        private static string BuildCookieName()
        {
            string folder = (HostingEnvironment.ApplicationVirtualPath ?? "/").Trim('/');
            string raw = folder.Length == 0 ? AppName : AppName + "_" + folder;
            StringBuilder sb = new StringBuilder(".");
            foreach (char c in raw)
            {
                sb.Append(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_');
            }
            return sb.ToString();
        }

        private static void WriteCookie(HttpContextBase context, FormsAuthenticationTicket ticket)
        {
            HttpCookie cookie = new HttpCookie(CookieName, FormsAuthentication.Encrypt(ticket))
            {
                Path = "/",
                HttpOnly = true,
                Secure = context.Request.IsSecureConnection,
                SameSite = SameSiteMode.Lax
            };
            if (ticket.IsPersistent) cookie.Expires = ticket.Expiration;
            context.Response.Cookies.Set(cookie);
        }

        private static void RemoveCookie(HttpContextBase context)
        {
            HttpCookie cookie = new HttpCookie(CookieName, string.Empty)
            {
                Path = "/",
                HttpOnly = true,
                Secure = context.Request.IsSecureConnection,
                SameSite = SameSiteMode.Lax,
                Expires = DateTime.Now.AddYears(-1)
            };
            context.Response.Cookies.Set(cookie);
        }

        public class UserTicketData
        {
            public string UserId { get; set; }
            public string UserName { get; set; }
            public string Role { get; set; }
            public string SiteId { get; set; }
            public string SiteName { get; set; }
            public string IpAddress { get; set; }

            public string[] Roles()
            {
                return (Role ?? string.Empty)
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(r => r.Trim())
                    .Where(r => r.Length > 0)
                    .ToArray();
            }
        }

        public class AppAuthorize : AuthorizeAttribute
        {
            public override void OnAuthorization(AuthorizationContext filterContext)
            {
                base.OnAuthorization(filterContext);
                if (filterContext.Result != null) return;
                if (!filterContext.HttpContext.Request.IsAuthenticated) return;

                string area = filterContext.RouteData.DataTokens["area"] as string;
                if (string.IsNullOrEmpty(area)) return;

                if (!Home.CanOpen(CurrentUser(), area))
                {
                    HandleUnauthorizedRequest(filterContext);
                }
            }

            protected override void HandleUnauthorizedRequest(AuthorizationContext filterContext)
            {
                HttpContextBase http = filterContext.HttpContext;
                bool signedIn = http.Request.IsAuthenticated;

                if (http.Request.IsAjaxRequest())
                {
                    http.Response.StatusCode = signedIn ? 403 : 401;
                    http.Response.TrySkipIisCustomErrors = true;
                    filterContext.Result = Json(false, null, signedIn ? "Not allowed." : "Signed out.");
                }
                else
                {
                    filterContext.Result = new RedirectResult(UrlHelper.GenerateContentUrl(signedIn ? "~/" : "~/Login", http));
                }
            }
        }

        public class AppError : HandleErrorAttribute
        {
            public override void OnException(ExceptionContext filterContext)
            {
                if (filterContext.ExceptionHandled) return;

                HttpContextBase http = filterContext.HttpContext;
                if (http.Request.IsAjaxRequest())
                {
                    string msg = http.IsDebuggingEnabled ? filterContext.Exception.Message : "Server error.";
                    http.Response.Clear();
                    http.Response.StatusCode = 200;
                    http.Response.TrySkipIisCustomErrors = true;
                    filterContext.Result = Json(false, null, msg);
                    filterContext.ExceptionHandled = true;
                    return;
                }

                base.OnException(filterContext);
            }
        }
    }
}
