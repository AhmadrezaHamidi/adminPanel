using System.Linq.Expressions;

namespace FacilityManagement.Application.Authorization;

/// <summary>دامنهٔ منبع هدف: شرکت هم کد شعبه دارد هم شناسهٔ خودش.</summary>
public readonly record struct FacilityResource(string? BranchCode, string? CompanyId)
{
    public static FacilityResource None => new FacilityResource(null, null);

    public static FacilityResource OfCompany(string branchCode, string companyId) => new FacilityResource(branchCode, companyId);
}

/// <summary>
/// ارزیابی مجوز در Facility با همان مدل Identity (PanelAccess): کلیدهای نقش‌های فعال کاربر و یک دامنه برای همه —
/// سراسری، شعبهٔ خودش یا شرکت خودش.
/// </summary>
public sealed class PanelPermissions
{
    public PanelPermissions(PanelAccess access)
    {
        Access = access;
    }

    public PanelAccess Access { get; }

    /// <summary>این کلید را روی این منبع دارد؟</summary>
    public bool Can(string key, FacilityResource resource) => Access.Can(key, resource.BranchCode, resource.CompanyId);

    /// <summary>این کلید را (در دامنهٔ خودش) دارد؟ (چک اولیهٔ Attribute و دکمه‌ها)</summary>
    public bool HasAnywhere(string key) => Access.Has(key);

    /// <summary>دامنه‌های مجاز یک کلید برای فیلتر Query قبل از صفحه‌بندی.</summary>
    public FacilityScopeFilter ScopeFor(string key)
    {
        if (!Access.Has(key)) return FacilityScopeFilter.Nothing;
        var none = Array.Empty<string>();
        switch (Access.ScopeType)
        {
            case PanelScopeType.Global:
                return new FacilityScopeFilter(true, none, none);
            case PanelScopeType.Branch:
                return Access.ScopeId == null ? FacilityScopeFilter.Nothing : new FacilityScopeFilter(false, new[] { Access.ScopeId }, none);
            case PanelScopeType.Company:
                return Access.ScopeId == null ? FacilityScopeFilter.Nothing : new FacilityScopeFilter(false, none, new[] { Access.ScopeId });
            default:
                return FacilityScopeFilter.Nothing;
        }
    }
}

/// <summary>فیلتر دامنه برای لیست‌ها (معیار پذیرش ۴ و ۵: حتی با دستکاری URL دادهٔ دیگران نیاید).</summary>
public sealed record FacilityScopeFilter(bool All, IReadOnlyList<string> BranchCodes, IReadOnlyList<string> CompanyIds)
{
    public static FacilityScopeFilter Nothing { get; } = new FacilityScopeFilter(false, Array.Empty<string>(), Array.Empty<string>());

    public bool IsEmpty => !All && BranchCodes.Count == 0 && CompanyIds.Count == 0;

    /// <summary>
    /// اعمال روی Query دیتابیس. branchCode و companyId باید ستون باشند (نه محاسبه در حافظه) تا EF ترجمه کند.
    /// مثال: filter.Apply(companies, c => c.BranchCode, c => c.Id.ToString())
    /// </summary>
    public IQueryable<T> Apply<T>(IQueryable<T> query, Expression<Func<T, string?>> branchCode, Expression<Func<T, string?>> companyId)
    {
        if (IsEmpty) return query.Where(_ => false);
        if (All) return query;

        var p = branchCode.Parameters[0];
        var company = new ReplaceParameter(companyId.Parameters[0], p).Visit(companyId.Body)!;
        var body = Expression.OrElse(In(branchCode.Body, BranchCodes), In(company, CompanyIds));
        return query.Where(Expression.Lambda<Func<T, bool>>(body, p));
    }

    private static Expression In(Expression value, IReadOnlyList<string> list)
    {
        if (list.Count == 0) return Expression.Constant(false);
        var contains = typeof(Enumerable).GetMethods()
            .First(m => m.Name == nameof(Enumerable.Contains) && m.GetParameters().Length == 2)
            .MakeGenericMethod(typeof(string));
        return Expression.Call(contains, Expression.Constant(list.ToList()), value);
    }

    private sealed class ReplaceParameter : ExpressionVisitor
    {
        private readonly ParameterExpression _from;
        private readonly ParameterExpression _to;

        public ReplaceParameter(ParameterExpression from, ParameterExpression to)
        {
            _from = from;
            _to = to;
        }

        protected override Expression VisitParameter(ParameterExpression node) => node == _from ? _to : base.VisitParameter(node);
    }
}
