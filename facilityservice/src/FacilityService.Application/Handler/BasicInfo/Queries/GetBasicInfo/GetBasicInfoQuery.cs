using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityService.Application.Handler.BasicInfo.Queries.GetBasicInfo;

public sealed record GetBasicInfoQuery(int SchemeId) : BaseQuery<BaseMessageResponse<BasicInfoDto>>;
