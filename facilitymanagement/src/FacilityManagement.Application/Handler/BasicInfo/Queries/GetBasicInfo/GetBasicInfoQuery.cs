using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.BasicInfo.Queries.GetBasicInfo;

public sealed record GetBasicInfoQuery(int SchemeId) : BaseQuery<BaseMessageResponse<BasicInfoDto>>;
