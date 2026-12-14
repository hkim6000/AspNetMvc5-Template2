using System.Threading.Tasks;
using static AspNetMvc52.Utils.AppAcross;

namespace AspNetMvc52.Areas.Users.Classes
{
    public class UsersInfo
    {
        public string UserId { get; set; }
        public string UserName { get; set; }
        public string Role { get; set; }
        public string SiteId { get; set; }
        public string SiteName { get; set; }
        public string IpAddress { get; set; }
    }

    public class Users
    {
        private readonly UserTicketData User;

        public Users(UserTicketData user)
        {
            User = user;
        }

        public Task<UsersInfo> WhoAmI()
        {
            UsersInfo info = new UsersInfo
            {
                UserId = User.UserId,
                UserName = User.UserName,
                Role = User.Role,
                SiteId = User.SiteId,
                SiteName = User.SiteName,
                IpAddress = User.IpAddress
            };
            return Task.FromResult(info);
        }
    }
}
