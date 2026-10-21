using FacilityManagement.Domain.Services.Companies;
using Microsoft.EntityFrameworkCore;
using static OmidBank.Common.Enums;

namespace FacilityManagement.Application.Handler.Internal.Queries.InternalCompanyLookup;

/// <summary>سرویس‌به‌سرویس: بدون کاربر پنل و بدون دامنه (همهٔ شرکت‌های حذف‌نشده).</summary>
public sealed class InternalCompanyLookupQueryHandler : IBaseHandler<InternalCompanyLookupQuery, BaseMessageResponse<IReadOnlyList<FacilityLookupItemDto>>>
{
    private readonly ICompanyRepository _companyRepository;

    public InternalCompanyLookupQueryHandler(ICompanyRepository companyRepository)
    {
        _companyRepository = companyRepository;
    }

    public async Task<BaseMessageResponse<IReadOnlyList<FacilityLookupItemDto>>> Handle(InternalCompanyLookupQuery request, CancellationToken ct)
    {
        var q = _companyRepository.Companies.Where(c => c.DeletedAt == null);
        var term = request.Term?.Trim();
        if (!string.IsNullOrEmpty(term)) q = q.Where(c => c.Name.Contains(term) || c.NationalId.Contains(term));
        var items = await q.OrderBy(c => c.Name).Take(50).Select(c => new { c.Id, c.Name }).ToListAsync(ct);
        IReadOnlyList<FacilityLookupItemDto> data = items.Select(c => new FacilityLookupItemDto(c.Id, c.Name)).ToList();
        return MessageResponse.GenerateMessageResponse<IReadOnlyList<FacilityLookupItemDto>>(EResponseStatusCode.DoneSuccessfully, data);
    }
}
