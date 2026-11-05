using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Loans.Shared;

/// <summary>عضوهای مشترک Handlerهای این بخش (قبلاً در LoanHandlers).</summary>
public abstract class LoanHandlerBase : FacilityPanelHandlerBase
{
    protected LoanHandlerBase(FacilityHandlerServices services) : base(services)
    {
    }

    /// <summary>فقط پرسنل تأییدشدهٔ همین شرکت که درخواست باز ندارند.</summary>
    protected async Task<Dictionary<long, PersonnelEntity>> EligiblePersonnelAsync(long companyId, IReadOnlyList<long> ids, CancellationToken ct)
    {
        var people = await PersonnelRepository.Personnel.Where(p => ids.Contains(p.Id) && p.CompanyId == companyId).ToDictionaryAsync(p => p.Id, ct);
        if (ids.Any(id => !people.TryGetValue(id, out var p) || p.Status != PersonnelStatus.Approved))
            throw Invalid("فقط پرسنل فعال همین شرکت قابل انتخاب است.");
        var open = await LoanRepository.Requests.Where(l => ids.Contains(l.PersonnelId) && LoanRequestRules.OpenStatuses.Contains(l.Status))
            .Select(l => l.PersonnelId).FirstOrDefaultAsync(ct);
        if (open != 0) throw Invalid($"برای «{people[open].FullName}» درخواست باز وجود دارد.");
        return people;
    }

    protected async Task<LoanBatchDto> BatchDtoAsync(LoanBatchEntity batch, CancellationToken ct) =>
        new(batch.Id, batch.CompanyId, batch.PlanId, batch.Mode,
            batch.Requests.Where(r => r.Status != LoanRequestStatus.Cancelled).Sum(r => r.Amount),
            await LoanItemsAsync(batch.Requests.ToList(), ct));
}
