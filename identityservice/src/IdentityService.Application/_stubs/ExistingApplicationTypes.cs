// stub: انواع موجود لایهٔ Application پروژه که اینجا فقط برای کامپایل لازم‌اند (جزو تحویلی نیست).
// انواع Domain (UserModel، ActiveTokenModel، IUserRepository، IActiveTokenRepository، …) از base می‌آیند: src/IdentityService.Domain/_base
using MediatR;
using OmidBank.Common.Base.Shared;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Handler.Admin
{
    public sealed record GenerateCaptchaQuery : BaseQuery<BaseMessageResponse<object>>;
    public sealed record MainMenuQuery(string Token) : BaseQuery<BaseMessageResponse<object>>;
    public sealed record LogoutQuery(string Token) : BaseQuery<BaseMessageResponse<object>>;
}
