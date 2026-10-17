// stub: کلاس‌های موجود پروژهٔ اصلی (D:\Projects\Identity\identityservice\src\IdentityService.Domain، base inventory)
// فقط برای کامپایل این ریپو. شکل و نام‌ها عیناً همان پروژهٔ اصلی است؛ به پروژهٔ اصلی کپی نشود.
// بیزنس پنل این کلاس‌ها را تغییر نمی‌دهد و فقط با فایل‌های partial جدا (*.Authorization.cs) به آن‌ها اضافه می‌کند.
// Navigationهایی که پنل لازم ندارد (Person.Users، Person.PersonDetails، …) اینجا نیامده‌اند.

namespace IdentityService.Domain.Entity
{
    public partial class PersonEntity
    {
        public int Id { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string MobileNumber { get; set; } = null!;
        public string? NationalCode { get; set; }
        public string NationalCardSeries { get; set; } = null!;
        public DateTime? BirthDate { get; set; }
        public bool? IsVerified { get; set; }
        public DateTime CreationTime { get; set; }
        public virtual PanelUserEntity? PanelUser { get; set; }
    }

    public partial class PanelUserEntity
    {
        public int Id { get; set; }
        public int PersonId { get; set; }
        public string UserName { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public string Email { get; set; } = null!;
        public bool IsActive { get; set; }
        public DateTime CreationTime { get; set; }
        public virtual ICollection<PanelUserRoleEntity> PanelUserRoles { get; set; } = new List<PanelUserRoleEntity>();
        public virtual PersonEntity Person { get; set; } = null!;
    }

    public partial class PanelUserRoleEntity
    {
        public int Id { get; set; }
        public int PanelUserId { get; set; }
        public int RoleId { get; set; }
        public virtual PanelUserEntity PanelUser { get; set; } = null!;
        public virtual RoleEntity Role { get; set; } = null!;
    }

    public partial class RoleEntity
    {
        public int Id { get; set; }
        public string Title { get; set; } = null!;
        public string PersianTitle { get; set; } = null!;
        public bool IsActive { get; set; }
        public string? Description { get; set; }
        public DateTime? CreatedAt { get; set; }
        public int? CreatedByPanelUserId { get; set; }
        /// <summary>نقش (0) یا گروه (1).</summary>
        public int Kind { get; set; }
        public virtual ICollection<PanelUserRoleEntity> PanelUserRoles { get; set; } = new List<PanelUserRoleEntity>();
        public virtual ICollection<RolePanelMenuEntity> RolePanelMenus { get; set; } = new List<RolePanelMenuEntity>();
    }

    public partial class PanelMenuEntity
    {
        public int Id { get; set; }
        public int? ParentId { get; set; }
        public string Title { get; set; } = null!;
        public string? EnTitle { get; set; }
        public string? Url { get; set; }
        public string? IconName { get; set; }
        public string? ActionName { get; set; }
        public string? ControllerName { get; set; }
        public bool IsRootMenu { get; set; }
        public bool IsInternalMenu { get; set; }
        public DateTime CreationTime { get; set; }
        public bool IsActive { get; set; }
        public string? Description { get; set; }
        public virtual ICollection<PanelMenuEntity> InverseParent { get; set; } = new List<PanelMenuEntity>();
        public virtual PanelMenuEntity? Parent { get; set; }
        public virtual ICollection<RolePanelMenuEntity> RolePanelMenus { get; set; } = new List<RolePanelMenuEntity>();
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
    /// <summary>Marker پروژهٔ اصلی؛ همهٔ Repositoryهای Domain از آن ارث می‌برند.</summary>
    public interface IBaseRepository
    {
    }
}
