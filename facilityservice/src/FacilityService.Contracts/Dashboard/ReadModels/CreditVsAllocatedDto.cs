using System.ComponentModel.DataAnnotations;

namespace FacilityService.Contracts.Dashboard.ReadModels;

public sealed record CreditVsAllocatedDto(string GroupId, string GroupTitle, long CreatedCredit, long Allocated);
