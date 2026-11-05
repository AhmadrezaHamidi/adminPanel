using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Companies.Queries.DownloadAgreementFile;

public sealed record DownloadAgreementFileQuery(long CompanyId) : BaseQuery<BaseMessageResponse<FileContentDto>>;
