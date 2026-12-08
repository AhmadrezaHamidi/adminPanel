using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Request;

public record BranchListRequest : PagedRequest
{
    public bool? IsActive { get; set; }
}
