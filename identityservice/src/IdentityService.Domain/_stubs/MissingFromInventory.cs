// stub: نوع‌هایی که Domain اصلی به آن‌ها ارجاع می‌دهد ولی در base inventory نیامده‌اند (احتمالاً اسکن آن‌ها را نگرفته).
// ⚠ مسیر و شکل واقعی را تأیید کن؛ به پروژهٔ اصلی کپی نشود.

namespace IdentityService.Domain.Models
{
    /// <summary>UserModel.RoleMenuModels — نقش و آدرس منو از SP ورود.</summary>
    public class RoleMenuModel
    {
        public int RoleId { get; set; }
        public string RoleTitle { get; set; }
        public string MenuUrl { get; set; }
    }
}
