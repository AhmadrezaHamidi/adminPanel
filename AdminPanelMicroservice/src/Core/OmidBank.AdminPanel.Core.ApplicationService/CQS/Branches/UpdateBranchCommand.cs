using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.Contracts.Services.Branches.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Branches.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Branches.Response;

namespace OmidBank.AdminPanel.Core.ApplicationService.CQS.Branches;

public sealed record UpdateBranchCommand(UpdateBranchRequest Request) : IRequest<Result<BranchResponse>>;
