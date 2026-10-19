using IdentityService.Application.Contracts.Authentication;
using IdentityService.Domain.Authorization;

namespace IdentityService.Application.Common;

/// <summary>
/// منوی کاربر از همان ردیف‌های PanelMenu: فقط ردیف‌های نمایشی (IsInternalMenu = 0).
/// تب با کلید فقط وقتی دیده می‌شود که کاربر آن کلید را دارد (معیار دسترسی ۱: تب غیرمجاز کاملاً مخفی).
/// ردیف بدون کلید فقط وقتی دیده می‌شود که حداقل یک زیرمنوی دیدنی دارد.
/// </summary>
public static class PanelMenuBuilder
{
    public static IReadOnlyList<PanelMenuItemDto> Build(IReadOnlyList<PanelMenuRow> rows, EffectivePermissions permissions)
    {
        var visibleRows = rows.Where(r => !r.IsInternalMenu).ToList();
        var byParent = visibleRows.ToLookup(r => r.ParentId);
        return BuildLevel(byParent[null], byParent, permissions, depth: 0);

        static IReadOnlyList<PanelMenuItemDto> BuildLevel(IEnumerable<PanelMenuRow> level,
            ILookup<int?, PanelMenuRow> byParent, EffectivePermissions permissions, int depth)
        {
            if (depth > 10) return [];   // جلوگیری از حلقه در داده‌های خراب

            var result = new List<PanelMenuItemDto>();
            foreach (var row in level.OrderBy(r => r.Id))
            {
                var children = BuildLevel(byParent[row.Id], byParent, permissions, depth + 1);
                var allowedItself = row.PermissionKey is not null && permissions.HasAnywhere(row.PermissionKey);
                var groupOnly = row.PermissionKey is null && children.Count > 0;
                if (allowedItself || groupOnly)
                    result.Add(new PanelMenuItemDto(row.Id, row.Title, row.EnTitle, row.Url, row.IconName,
                        row.PermissionKey, children));
            }
            return result;
        }
    }
}
