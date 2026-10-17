// stub: انواع موجود پروژه که اینجا فقط برای کامپایل لازم‌اند (جزو تحویلی نیست)
using MediatR;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Domain.Models
{
    public class RoleMenuModel { public int RoleId { get; set; } public string RoleTitle { get; set; } public string MenuUrl { get; set; } }
    public class PanelUserLoginModel
    {
        public int Id { get; set; }
        public string UserName { get; set; }
        public string Password { get; set; }
        public string MobileNumber { get; set; }
        public List<RoleMenuModel> RoleMenuModels { get; set; } = new();
    }
    public class ActiveTokenModel
    {
        public static ActiveTokenModel CreateToken(string token, string mobileNumber, string deviceInfo, string version, string ip, long timeStamp) => new();
    }
}

namespace IdentityService.Domain.IRepositories
{
    public interface IUserRepository
    {
        Task<IdentityService.Domain.Models.PanelUserLoginModel> CheckPanelUserByUserNameAsync(string userName, CancellationToken cancellationToken);
    }
    public interface IActiveTokenRepository
    {
        Task InsertTokenAsync(IdentityService.Domain.Models.ActiveTokenModel token, CancellationToken cancellationToken);
    }
}

namespace IdentityService.Application.Handler.Admin
{
    public sealed record GenerateCaptchaQuery : BaseQuery<BaseMessageResponse<object>>;
    public sealed record MainMenuQuery(string Token) : BaseQuery<BaseMessageResponse<object>>;
    public sealed record LogoutQuery(string Token) : BaseQuery<BaseMessageResponse<object>>;
}
