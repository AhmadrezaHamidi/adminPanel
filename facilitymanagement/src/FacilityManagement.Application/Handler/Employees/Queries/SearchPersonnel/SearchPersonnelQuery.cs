using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Employees.Queries.SearchPersonnel;

public sealed record SearchPersonnelQuery : FacilityPagedQuery<BaseMessageResponse<FacilityPagedResponse<PersonnelListItemDto>>>
{
    [JsonIgnore, BindNever] public long CompanyId { get; init; }
    public PersonnelStatus? Status { get; init; }
    public DateOnly? HireDateFrom { get; init; }
    public DateOnly? HireDateTo { get; init; }

    /// <summary>فقط پرسنل تأییدشده‌ای که هنوز درخواست وام فعال ندارند (فرم تخصیص وام).</summary>
    public bool OnlyAvailableForLoan { get; init; }
}
