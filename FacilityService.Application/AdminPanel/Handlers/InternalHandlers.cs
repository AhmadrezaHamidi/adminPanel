using FacilityService.Application.AdminPanel.Contracts;
using FacilityService.Application.AdminPanel.Contracts.Internal;
using FacilityService.Application.AdminPanel.Data;
using FacilityService.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Application.AdminPanel.Handlers;

/// <summary>Lookup همهٔ شرکت‌ها برای Identity (انتساب نقش مدیر شرکت و منابع انسانی). کاربر پنل ندارد؛ کنترلر با X-Api-Key محافظت می‌شود.</summary>
public sealed class InternalHandlers(IFacilityPanelDbContext db)
    : IRequestHandler<InternalCompanyLookupQuery, FacilityBaseMessageResponse<IReadOnlyList<FacilityLookupItemDto>>>
{
    public async Task<FacilityBaseMessageResponse<IReadOnlyList<FacilityLookupItemDto>>> Handle(InternalCompanyLookupQuery request, CancellationToken ct)
    {
        var q = db.Companies.Where(c => c.DeletedAt == null);
        var term = request.Term?.Trim();
        if (!string.IsNullOrEmpty(term)) q = q.Where(c => c.Name.Contains(term) || c.NationalId.Contains(term));
        var items = await q.OrderBy(c => c.Name).Take(50).Select(c => new { c.Id, c.Name }).ToListAsync(ct);
        return MessageResponse.GenerateMessageResponse<IReadOnlyList<FacilityLookupItemDto>>(200,
            items.Select(c => new FacilityLookupItemDto(c.Id.ToString(), c.Name)).ToList(), null);
    }
}
