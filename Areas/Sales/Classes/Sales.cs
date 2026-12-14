using System;
using System.Threading.Tasks;
using static AspNetMvc52.Utils.AppAcross;

namespace AspNetMvc52.Areas.Sales.Classes
{
    public class SalesHello
    {
        public string Message { get; set; }
        public string SiteName { get; set; }
        public string Time { get; set; }
    }

    public class Sales
    {
        private readonly UserTicketData User;

        public Sales(UserTicketData user)
        {
            User = user;
        }

        public Task<SalesHello> Hello(string name)
        {
            string who = string.IsNullOrWhiteSpace(name) ? User.UserName : name.Trim();
            SalesHello result = new SalesHello
            {
                Message = "Hello, " + who,
                SiteName = User.SiteName,
                Time = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };
            return Task.FromResult(result);
        }
    }
}
