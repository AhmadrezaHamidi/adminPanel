using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Abstractions;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Request;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Response;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.CQS.Branches;

public sealed record ListBranchesQuery(BranchListRequest Request) : IRequest<Result<PagedResponse<BranchResponse>>>;
