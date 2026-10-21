using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Application.Handler.Companies.Queries.GetBalanceDocuments;

public sealed record GetBalanceDocumentsQuery(long CompanyId, string? Month)
    : BaseQuery<BaseMessageResponse<IReadOnlyList<BalanceDocumentDto>>>;
