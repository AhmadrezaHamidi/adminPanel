using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Application.Handler.Companies.Queries.DownloadAgreementFile;

public sealed record DownloadAgreementFileQuery(long CompanyId) : BaseQuery<BaseMessageResponse<FileLinkDto>>;
