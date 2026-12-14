using System.Web.Mvc;
using static AspNetMvc52.Utils.AppAcross;

namespace AspNetMvc52
{
    public class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new AppError());
        }
    }
}
