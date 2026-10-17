using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;

namespace IdentityService.Application.Common;

/// <summary>تبدیل ورودی انتساب‌ها به (نقش، دامنه) + اعتبارسنجی و ضد ارتقا.</summary>
public sealed class AssignmentResolver(IPanelRoleRepository roles)
{
    public sealed record Result(IReadOnlyList<(RoleEntity Role, AccessScope Scope)> Assignments, string? Error);

    /// <param name="alreadyAssigned">انتساب‌های فعلی کاربر؛ ضد ارتقا فقط روی انتساب‌های جدید چک می‌شود.</param>
    public async Task<Result> ResolveAsync(IReadOnlyList<RoleAssignmentInput> input, EffectivePermissions actor,
        IReadOnlyCollection<(int RoleId, AccessScope Scope)> alreadyAssigned, CancellationToken ct)
    {
        var ids = input.Select(a => a.RoleId).Distinct().ToList();
        var loaded = (await roles.GetByIdsAsync(ids, ct)).ToDictionary(r => r.Id);
        if (loaded.Count != ids.Count)
            return new([], "بعضی از نقش‌های انتخاب‌شده وجود ندارند.");

        var result = new List<(RoleEntity, AccessScope)>();
        foreach (var item in input)
        {
            var role = loaded[item.RoleId];
            AccessScope scope;
            try
            {
                scope = AccessScope.From(item.Scope.ScopeType, item.Scope.ScopeId);
                role.EnsureAssignableWith(scope);
            }
            catch (IdentityDomainException ex)
            {
                return new([], ex.Message);
            }

            if (result.Any(r => r.Item1.Id == role.Id && r.Item2 == scope))
                return new([], $"نقش «{role.PersianTitle}» با دامنهٔ {scope} دو بار انتخاب شده است.");

            if (!alreadyAssigned.Contains((role.Id, scope)))
            {
                var keys = role.RolePermissions.Where(rp => rp.Permission.IsActive).Select(rp => rp.Permission.Key);
                var denied = GrantGuard.FindUngrantable(actor, keys, scope);
                if (denied is not null)
                    return new([], $"شما مجوز «{denied}» را در دامنهٔ {scope} ندارید و نمی‌توانید نقش «{role.PersianTitle}» را بدهید.");
            }

            result.Add((role, scope));
        }

        return new(result, null);
    }
}
