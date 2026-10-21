namespace FacilityManagement.Domain.Rules;

/// <summary>قاعده‌های طرح قابل انتخاب (SchemePlanEntity).</summary>
public static class SchemePlanRules
{
    public static SchemePlanEntity Create(int schemeId, ContractType contractType, decimal rate, int termMonths, decimal usablePercent) =>
        new SchemePlanEntity
        {
            SchemeId = schemeId,
            ContractType = contractType,
            Rate = rate,
            TermMonths = termMonths,
            UsablePercent = usablePercent,
            IsActive = true,
        };

    public static bool Matches(this SchemePlanEntity plan, ContractType type, decimal rate, int term) =>
        plan.ContractType == type && plan.Rate == rate && plan.TermMonths == term;

    public static void Activate(this SchemePlanEntity plan, decimal usablePercent)
    {
        plan.UsablePercent = usablePercent;
        plan.IsActive = true;
    }

    public static void Deactivate(this SchemePlanEntity plan) => plan.IsActive = false;

    /// <summary>فقط طرح قرض‌الحسنه، وقتی نرخ ثابت اطلاعات پایه عوض می‌شود.</summary>
    internal static void ChangeRate(this SchemePlanEntity plan, decimal rate) => plan.Rate = rate;
}
