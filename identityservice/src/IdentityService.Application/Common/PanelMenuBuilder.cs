using IdentityService.Application.Contracts.Authentication;
using IdentityService.Domain.Authorization;

namespace IdentityService.Application.Common;

/// <summary>
/// ساخت درخت منوی قابل‌مشاهده (معیار پذیرش ۱: تب بدون دسترسی کاملاً مخفی، نه غیرفعال).
/// قواعد:
///   - منوی دارای RequiredPermission فقط وقتی دیده می‌شود که کاربر آن مجوز را در حداقل یک دامنه داشته باشد.
///   - منوی بدون RequiredPermission (یا با مجوز غیرفعال) دیده نمی‌شود ← پیش‌فرض بسته (fail-closed).
///     استثنا: منوی والد بدون مجوز (فقط گروه‌بندی) که حداقل یک فرزند قابل‌مشاهده دارد.
///   - والدی که هیچ فرزند قابل‌مشاهده ندارد و خودش مجوز ندارد حذف می‌شود.
/// </summary>
public static class PanelMenuBuilder
{
    public static IReadOnlyList<PanelMenuItemDto> Build(IReadOnlyList<PanelMenuRow> rows, EffectivePermissions permissions)
    {
        var byParent = rows.ToLookup(r => r.ParentId);
        var ids = rows.Select(r => r.Id).ToHashSet();

        // ریشه: بدون والد، یا والدش غیرفعال/ناموجود است (منوی یتیم زیر والد غیرفعال نمایش داده نمی‌شود)
        return BuildLevel(byParent[null], byParent, permissions, depth: 0);

        static IReadOnlyList<PanelMenuItemDto> BuildLevel(IEnumerable<PanelMenuRow> level,
            ILookup<int?, PanelMenuRow> byParent, EffectivePermissions permissions, int depth)
        {
            if (depth > 10) return [];   // جلوگیری از حلقه در داده‌های خراب

            var result = new List<PanelMenuItemDto>();
            foreach (var row in level.OrderBy(r => r.SortOrder).ThenBy(r => r.Id))
            {
                var children = BuildLevel(byParent[row.Id], byParent, permissions, depth + 1);
                var allowedItself = row.RequiredPermissionKey is not null && row.RequiredPermissionIsActive &&
                                    permissions.HasAnywhere(row.RequiredPermissionKey);
                var groupOnly = row.RequiredPermissionKey is null && children.Count > 0;

                if (allowedItself || groupOnly)
                    result.Add(new PanelMenuItemDto(row.Id, row.Title, row.EnTitle, row.Url, row.IconName,
                        row.RequiredPermissionKey, children));
            }
            return result;
        }
    }
}
