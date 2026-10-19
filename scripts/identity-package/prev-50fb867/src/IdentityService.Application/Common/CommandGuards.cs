using IdentityService.Application.Contracts.UserManagement;
using IdentityService.Domain.Authorization;
using IdentityService.Domain.Entity;
using IdentityService.Domain.IRepositories;

namespace IdentityService.Application.Common;

public static class RowVersionGuard
{
    /// <summary>
    /// RowVersion ارسالی فرم با مقدار فعلی رکورد یکی است؟
    /// اگر رکورد هنوز RowVersion ندارد (مثلاً قبل از اجرای 02) چک انجام نمی‌شود.
    /// </summary>
    public static bool Matches(byte[]? current, string? token)
    {
        if (current is null || current.Length == 0) return true;
        byte[]? sent;
        try { sent = RowVersionConverter.FromToken(token); }
        catch (FormatException) { return false; }
        return sent is not null && current.AsSpan().SequenceEqual(sent);
    }
}

/// <summary>
/// حفاظت از آخرین ادمین: بعد از تغییر باید حداقل یک کاربر فعال دیگر مجوز سراسری
/// «انتساب نقش» (admin.users.assign) داشته باشد؛ وگرنه هیچ‌کس نمی‌تواند دسترسی بدهد.
/// </summary>
public sealed class LastAdminGuard(IPanelUserRepository users)
{
    public const string GuardKey = AdminPermissionKeys.UsersAssign;

    public static bool HoldsGlobally(PanelUserEntity user) =>
        user.IsActive && EffectivePermissions.Build(user).Can(GuardKey, ResourceScope.None);

    /// <summary>true یعنی این تغییر آخرین ادمین را از بین می‌برد و باید رد شود.</summary>
    public async Task<bool> WouldRemoveLastAdminAsync(int userId, bool heldBefore, bool holdsAfter, CancellationToken ct)
    {
        if (!heldBefore || holdsAfter) return false;
        return await users.CountActiveGlobalHoldersAsync(GuardKey, userId, ct) == 0;
    }

    public const string Message = "این تغییر آخرین مدیر دارای مجوز «انتساب نقش» را حذف می‌کند و مجاز نیست.";
}
