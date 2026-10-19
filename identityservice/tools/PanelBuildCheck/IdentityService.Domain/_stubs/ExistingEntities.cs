// stub: کلاس‌های موجود پروژه که اینجا فقط برای کامپایل لازم‌اند
namespace IdentityService.Domain.Entity
{
    /// <summary>همان ستون‌های PersonEntity پروژه (بدون ناوبری به جدول‌های دیگر).</summary>
    public partial class PersonEntity
    {
        public int Id { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? NationalCode { get; set; }
        public string MobileNumber { get; set; } = null!;
        public DateTime? BirthDate { get; set; }
        public string NationalCardSeries { get; set; } = null!;
        public DateTime CreationTime { get; set; }
        public bool? IsVerified { get; set; }
        public virtual PanelUserEntity? PanelUser { get; set; }
    }
    public partial class RolePanelMenuEntity
    {
        public int Id { get; set; }
        public int RoleId { get; set; }
        public int PanelMenuId { get; set; }
        public virtual PanelMenuEntity PanelMenu { get; set; } = null!;
        public virtual RoleEntity Role { get; set; } = null!;
    }
}

namespace IdentityService.Domain.IRepositories
{
    /// <summary>stub: interface خالی پایهٔ Repositoryهای پروژه.</summary>
    public interface IBaseRepository { }
}
