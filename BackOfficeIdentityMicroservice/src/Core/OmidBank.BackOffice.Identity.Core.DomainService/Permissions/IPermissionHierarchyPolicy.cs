namespace OmidBank.BackOffice.Identity.Core.DomainService.Permissions;

/// <summary>
/// Domain fix 6: درخت دسترسی‌ها (منو) حلقه ندارد. <c>Permission</c> فقط والد خودش را می‌بیند و می‌تواند A→A را رد
/// کند؛ A→B→A به بقیه دسترسی‌ها نیاز دارد و اینجا بررسی می‌شود.
/// </summary>
public interface IPermissionHierarchyPolicy
{
    /// <summary>
    /// اگر <paramref name="parentId"/> خودِ <paramref name="permissionId"/> یا یکی از نوادگانش باشد
    /// <c>PermissionParentCycleException</c> می‌دهد. <paramref name="parents"/> نگاشت هر دسترسی ذخیره‌شده به والدش است.
    /// </summary>
    void EnsureParentAllowed(Guid permissionId, Guid? parentId, IReadOnlyDictionary<Guid, Guid?> parents);
}
