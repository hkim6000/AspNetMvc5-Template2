using System.Threading.Tasks;
using System.Web.Mvc;
using AspNetMvc52.Controllers;

namespace AspNetMvc52.Areas.Users.Controllers
{
    public class UsersController : AreaBase
    {
        [HttpGet]
        public ActionResult Index()
        {
            return PartialView();
        }

        [HttpPost]
        public async Task<ActionResult> WhoAmI()
        {
            Classes.Users users = new Classes.Users(CurrentUser);
            Classes.UsersInfo result = await users.WhoAmI();
            return Ok(result);
        }
    }
}
