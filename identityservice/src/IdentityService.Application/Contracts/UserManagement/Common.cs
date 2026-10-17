using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using IdentityService.Domain.Authorization;
using OmidBank.Common.Interface;

namespace IdentityService.Application.Contracts.UserManagement;

// ─────────────────────────────────────────────────────────────────────────────
// قراردادهای مشترک ورودی/خروجی ماژول مدیریت کاربران پنل.
//
// قاعدهٔ کلی:
//   - هر چیزی که از Route می‌آید (Id) یا سرور تعیین می‌کند (Kind، کاربر جاری، Token)
//     با [JsonIgnore] از بدنهٔ درخواست و Swagger حذف شده؛ کنترلر آن را با `with` پر می‌کند.
//   - کاربر جاری (انجام‌دهندهٔ عملیات) در Command نیست؛ Handler آن را از ICurrentPanelUser می‌گیرد.
//   - رمز عبور، هش رمز و توکن هرگز در هیچ خروجی‌ای نیست.
//
// همهٔ Command/Queryها از BaseQuery<T> پروژه ارث می‌برند (مثل LoginQuery).
// ⚠ اگر BaseQuery خاصیتی مثل RequestInfo دارد که [JsonIgnore] نیست، روی آن بگذار تا در بدنه و Swagger نیاید.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>دامنهٔ یک انتساب یا override.</summary>
public sealed record ScopeInput
{
    /// <summary>0 = سراسری، 1 = شعبه، 2 = شرکت</summary>
    [Required]
    public AccessScopeType ScopeType { get; init; }

    /// <summary>کد شعبه (ScopeType = 1) یا شناسهٔ شرکت (ScopeType = 2). برای سراسری خالی.</summary>
    [StringLength(50)]
    public string? ScopeId { get; init; }
}

/// <summary>ورودی مشترک جستجوی صفحه‌بندی‌شده.</summary>
public abstract record PagedQuery<TResponse> : BaseQuery<TResponse>
{
    /// <summary>عبارت جستجو</summary>
    [StringLength(50)]
    public string? Term { get; init; }

    /// <summary>شمارهٔ صفحه (از ۱)</summary>
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    /// <summary>تعداد در هر صفحه (حداکثر ۱۰۰)</summary>
    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}

/// <summary>خروجی صفحه‌بندی‌شده.</summary>
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int TotalCount, int Page, int PageSize);

/// <summary>یک گزینهٔ ساده برای Dropdown.</summary>
public sealed record LookupItemDto(string Id, string Title);

/// <summary>کمک‌کار: تبدیل RowVersion به رشته و برعکس (برای کنترل هم‌زمانی در فرم‌های ویرایش).</summary>
public static class RowVersionConverter
{
    public static string? ToToken(byte[]? rowVersion) => rowVersion is null ? null : Convert.ToBase64String(rowVersion);

    public static byte[]? FromToken(string? token) => string.IsNullOrWhiteSpace(token) ? null : Convert.FromBase64String(token);
}
