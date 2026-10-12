using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using FacilityService.Application.Common;

namespace FacilityService.Application.AdminPanel.Contracts.Personnel;

// ══ تب «پرسنل شرکت» — US-E1..E3، US-D1 ══
// دامنه: شرکت هر پرسنل؛ منابع انسانی و مدیر فقط شرکت خودشان.
// پرسنل در انتظار/ردشده فقط برای ادمین، منابع انسانی و مدیر همان شرکت؛ تأییدشده برای همهٔ نقش‌های دارای دسترسی.

public enum PersonnelStatus : byte
{
    /// <summary>در انتظار تأیید مدیر شرکت</summary>
    PendingManager = 1,
    Approved = 2,
    Rejected = 3,
    Deleted = 4,
}

public sealed record SearchPersonnelQuery : FacilityPagedQuery<FacilityBaseMessageResponse<FacilityPagedResponse<PersonnelListItemDto>>>
{
    [JsonIgnore, BindNever] public long CompanyId { get; init; }
    public PersonnelStatus? Status { get; init; }
    public DateOnly? HireDateFrom { get; init; }
    public DateOnly? HireDateTo { get; init; }

    /// <summary>فقط پرسنل تأییدشده‌ای که هنوز درخواست وام فعال ندارند (فرم تخصیص وام).</summary>
    public bool OnlyAvailableForLoan { get; init; }
}

/// <param name="Priority">اولویت تخصیص؛ عدد کوچک‌تر = اولویت بالاتر. فهرست با همین مرتب می‌شود.</param>
/// <param name="IsLocked">در درخواست وام استفاده شده ← ویرایش و حذف مسدود</param>
public sealed record PersonnelListItemDto(
    long Id, int Priority, string FullName, string NationalCode, string Mobile, string PersonnelCode, DateOnly HireDate,
    PersonnelStatus Status, string? RejectReason, DateTime CreatedAt, DateTime? DecidedAt, RegistrarDto Registrar, bool IsLocked);

public sealed record GetPersonnelQuery(long Id) : FacilityBaseQuery<FacilityBaseMessageResponse<PersonnelDetailsDto>>;

public sealed record PersonnelDetailsDto(
    long Id, long CompanyId, int Priority, string FullName, string NationalCode, string Mobile, string PersonnelCode,
    DateOnly HireDate, PersonnelStatus Status, bool IsLocked, IReadOnlyList<PersonnelHistoryDto> History, string RowVersion);

/// <summary>US-E3: «وضعیت‌های تغییر یافته را به همراه تاریخ و ساعت مشاهده کند».</summary>
public sealed record PersonnelHistoryDto(PersonnelStatus? From, PersonnelStatus To, string? Reason, string? Description, RegistrarDto By, DateTime At);

public sealed record CreatePersonnelCommand : FacilityBaseCommand<FacilityBaseMessageResponse<PersonnelDetailsDto>>
{
    [JsonIgnore, BindNever] public long CompanyId { get; init; }

    /// <summary>فیلد ۲۴۱: ۳ تا ۶۰ حرف فارسی</summary>
    [Required, StringLength(60, MinimumLength = 3), RegularExpression(@"^[؀-ۿ‌\s]+$")]
    public string FullName { get; init; } = null!;

    /// <summary>فیلد ۲۴۲: کد ملی ۱۰ رقم</summary>
    [Required, RegularExpression(@"^\d{10}$")] public string NationalCode { get; init; } = null!;

    /// <summary>فیلد ۲۴۳: موبایل ۱۱ رقم با ۰۹</summary>
    [Required, RegularExpression(@"^09\d{9}$")] public string Mobile { get; init; } = null!;

    /// <summary>فیلد ۲۴۴: کد پرسنلی ۱ تا ۲۰؛ حرف، عدد، - _</summary>
    [Required, StringLength(20, MinimumLength = 1), RegularExpression(@"^[a-zA-Z0-9\-_]+$")]
    public string PersonnelCode { get; init; } = null!;

    /// <summary>فیلد ۲۴۵: ۱۳۵۰/۰۱/۰۱ تا امروز (تاریخ آینده ممنوع)</summary>
    [Required] public DateOnly HireDate { get; init; }

    /// <summary>فیلد ۲۴۶: ۱ تا ۹۹۹</summary>
    [Range(1, 999)] public int Priority { get; init; } = 1;
}

/// <summary>ویرایش؛ برای فرد ردشده یعنی «اصلاح و ارسال دوباره» (وضعیت ← در انتظار تأیید مدیر).</summary>
public sealed record UpdatePersonnelCommand : FacilityBaseCommand<FacilityBaseMessageResponse<PersonnelDetailsDto>>
{
    [JsonIgnore, BindNever] public long Id { get; init; }
    [Required, StringLength(60, MinimumLength = 3), RegularExpression(@"^[؀-ۿ‌\s]+$")] public string FullName { get; init; } = null!;
    [Required, RegularExpression(@"^\d{10}$")] public string NationalCode { get; init; } = null!;
    [Required, RegularExpression(@"^09\d{9}$")] public string Mobile { get; init; } = null!;
    [Required, StringLength(20, MinimumLength = 1), RegularExpression(@"^[a-zA-Z0-9\-_]+$")] public string PersonnelCode { get; init; } = null!;
    [Required] public DateOnly HireDate { get; init; }
    [Range(1, 999)] public int Priority { get; init; } = 1;
    [Required] public string RowVersion { get; init; } = null!;
}

/// <summary>حذف: توضیح (فیلد ۱۳۱، ۵ تا ۵۰۰) و فایل (فیلد ۱۳۳، pdf/jpg/png تا ۵ مگابایت) الزامی.</summary>
public sealed record DeletePersonnelCommand : FacilityBaseCommand<FacilityBaseMessageResponse<bool>>
{
    [JsonIgnore, BindNever] public long Id { get; init; }
    [Required, StringLength(500, MinimumLength = 5)] public string Description { get; init; } = null!;
    [JsonIgnore, BindNever] public FileUpload? File { get; init; }
}

/// <summary>فایل نمونهٔ اکسل. ستون‌ها: نام و نام خانوادگی، کد ملی، موبایل، کد پرسنلی، تاریخ استخدام، اولویت تخصیص.</summary>
public sealed record GetPersonnelImportTemplateQuery : FacilityBaseQuery<FacilityBaseMessageResponse<FileUpload>>;

/// <summary>US-E2 بارگذاری گروهی (فیلد ۲۴۰: xlsx, xls, csv تا ۱۰ مگابایت). جایگزین BulkUserImport/UploadExel.</summary>
public sealed record ImportPersonnelCommand : FacilityBaseCommand<FacilityBaseMessageResponse<PersonnelImportResultDto>>
{
    [JsonIgnore, BindNever] public long CompanyId { get; init; }
    [JsonIgnore, BindNever] public FileUpload? File { get; init; }
}

public sealed record PersonnelImportResultDto(long BatchId, int TotalRows, int Accepted, int Rejected, IReadOnlyList<PersonnelImportErrorDto> Errors);

public sealed record PersonnelImportErrorDto(int Row, string Column, string Message);

public sealed record GetPersonnelImportQuery(long BatchId) : FacilityBaseQuery<FacilityBaseMessageResponse<PersonnelImportResultDto>>;

/// <summary>US-D1: تأیید/رد تکی یا گروهی افراد معرفی‌شده توسط مدیر شرکت؛ همه در یک تراکنش.</summary>
public sealed record DecidePersonnelCommand : FacilityBaseCommand<FacilityBaseMessageResponse<int>>
{
    [Required, MinLength(1), MaxLength(500)] public IReadOnlyList<long> PersonnelIds { get; init; } = [];
    [Required] public DecisionType Decision { get; init; }

    /// <summary>از «دلایل رد پرسنل»؛ برای رد الزامی ⚠ سند برای رد پرسنل «توضیح اختیاری» گفته</summary>
    public int? ReasonId { get; init; }

    [StringLength(1000)] public string? Description { get; init; }
}
