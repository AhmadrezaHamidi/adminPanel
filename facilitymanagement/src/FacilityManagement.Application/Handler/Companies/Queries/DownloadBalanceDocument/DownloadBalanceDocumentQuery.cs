using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Companies.Queries.DownloadBalanceDocument;

public sealed record DownloadBalanceDocumentQuery(long CompanyId, long DocumentId) : BaseQuery<BaseMessageResponse<FileContentDto>>;
