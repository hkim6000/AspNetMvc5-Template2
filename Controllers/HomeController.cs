using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using static AspNetMvc52.Utils.AppAcross;

namespace AspNetMvc52.Controllers
{
    public class AppPage
    {
        public string PageName { get; set; }
        public string Area { get; set; }
        public string Controller { get; set; }
        public string Action { get; set; }
    }

    public class Home
    {
        private readonly UserTicketData User;

        public Home(UserTicketData user)
        {
            User = user;
        }

        public Task<List<AppPage>> GetPages()
        {
            return Task.FromResult(PageList(User));
        }

        public static List<AppPage> PageList(UserTicketData user)
        {
            List<AppPage> pages = new List<AppPage>();
            if (user == null) return pages;

            pages.Add(new AppPage { PageName = "Sales", Area = "Sales", Controller = "Sales", Action = "Index" });

            if (user.Roles().Contains("Admin"))
            {
                pages.Add(new AppPage { PageName = "Users", Area = "Users", Controller = "Users", Action = "Index" });
            }

            return pages;
        }

        public static bool CanOpen(UserTicketData user, string area)
        {
            return PageList(user).Any(p => string.Equals(p.Area, area, StringComparison.OrdinalIgnoreCase));
        }
    }

    public class HomeController : AreaBase
    {
        [HttpGet]
        public async Task<ActionResult> Index()
        {
            Home home = new Home(CurrentUser);
            List<AppPage> pages = await home.GetPages();
            return View(pages);
        }
    }
}
