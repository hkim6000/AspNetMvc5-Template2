using System.Threading.Tasks;
using System.Web.Mvc;
using AspNetMvc52.Controllers;

namespace AspNetMvc52.Areas.Sales.Controllers
{
    public class SalesController : AreaBase
    {
        [HttpGet]
        public ActionResult Index()
        {
            return PartialView();
        }

        [HttpPost]
        public async Task<ActionResult> Hello(string name)
        {
            Classes.Sales sales = new Classes.Sales(CurrentUser);
            Classes.SalesHello result = await sales.Hello(name);
            return Ok(result);
        }
    }
}
