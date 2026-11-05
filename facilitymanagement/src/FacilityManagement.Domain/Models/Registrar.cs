namespace FacilityManagement.Domain.Models;

/// <summary>
/// «ثبت‌کننده / تصمیم‌گیرنده»: نام و کد کاربر + نام و کد شعبه در لحظهٔ عملیات (عکس فوری، نه کلید خارجی).
/// روی ستون‌های Registrar/EditedBy/By به‌صورت JSON ذخیره می‌شود.
/// </summary>
public sealed record Registrar(int PanelUserId, string UserName, string? UserCode, string? BranchName, string? BranchCode);
