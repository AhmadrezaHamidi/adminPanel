using System.Globalization;

namespace FacilityManagement.Domain.Entity;

/// <summary>یک طرح قابل انتخاب = یک ردیف جدول «درصد قابل استفاده» (نوع عقد × نرخ × مدت).</summary>
public partial class SchemePlanEntity
{
    public int Id { get; set; }

    public int SchemeId { get; set; }

    public ContractType ContractType { get; set; }

    public decimal Rate { get; set; }

    public int TermMonths { get; set; }

    public decimal UsablePercent { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>عنوان نوع عقد؛ ستون نیست.</summary>
    public string ContractTitle => ContractType == ContractType.QardHasan ? "قرض‌الحسنه" : "مرابحه";

    /// <summary>عنوان نمایشی طرح، مثل «قرض‌الحسنه ۴٪ — ۱۲ ماهه»؛ ستون نیست.</summary>
    public string Title =>
        $"{ContractTitle} {PersianText.Digits(Rate.ToString("0.##", CultureInfo.InvariantCulture))}٪ — {PersianText.Number(TermMonths)} ماهه";
}
