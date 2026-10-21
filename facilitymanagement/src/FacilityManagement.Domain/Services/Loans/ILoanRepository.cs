namespace FacilityManagement.Domain.Services.Loans;

/// <summary>ثبت‌های تخصیص وام و درخواست‌ها. پیاده‌سازی: Infrastructure/Repositories/Loans/LoanRepository.</summary>
public interface ILoanRepository
{
    IQueryable<LoanRequestEntity> Requests { get; }

    IQueryable<LoanBatchEntity> Batches { get; }

    /// <summary>درخواست‌های ردنشده/لغونشدهٔ شرکت با تاریخ مبنای ثبتشان (کسر از اعتبار طرح).</summary>
    Task<List<Allocation>> GetAllocationsAsync(long companyId, CancellationToken cancellationToken);

    /// <summary>
    /// تخصیص‌های ردنشده/لغونشدهٔ این افراد در شرکت، با تاریخ مبنای ثبتشان
    /// (برای هشدار «تخصیص مجدد در همان ماه»).
    /// </summary>
    Task<List<(long PersonnelId, long Amount, DateOnly BaseDate)>> GetPersonnelAllocationsAsync(
        long companyId, IReadOnlyList<long> personnelIds, CancellationToken cancellationToken);

    void Add(LoanBatchEntity batch);
}
