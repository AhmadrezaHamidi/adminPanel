namespace FacilityManagement.Domain.Rules;

/// <summary>قاعده‌های «ثبت» تخصیص وام (LoanBatchEntity، US-D3 و US-D4).</summary>
public static class LoanBatchRules
{
    public static LoanBatchEntity Create(long companyId, string branchCode, int planId, AllocationMode mode, DateOnly baseDate,
        string? description, Registrar by, DateTime at) => new LoanBatchEntity
    {
        CompanyId = companyId,
        BranchCode = branchCode,
        PlanId = planId,
        Mode = mode,
        BaseDate = baseDate,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        Registrar = by,
        CreatedAt = at,
    };

    /// <summary>درخواست یک نفر در این ثبت (در انتظار تأیید مدیر شرکت).</summary>
    public static LoanRequestEntity AddRequest(this LoanBatchEntity batch, long personnelId, long amount, int paymentOrder, Registrar by, DateTime at)
    {
        var request = LoanRequestRules.Create(batch, personnelId, amount, paymentOrder, by, at);
        batch.Requests.Add(request);
        return request;
    }
}
