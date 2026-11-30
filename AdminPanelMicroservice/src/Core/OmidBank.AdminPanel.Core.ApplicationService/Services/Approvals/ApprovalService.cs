using Microsoft.Extensions.Options;
using OmidBank.Common.Data.Abstraction;
using OmidBank.Common.Models.Read.Results;
using OmidBank.AdminPanel.Core.ApplicationService.Services.Common;
using OmidBank.AdminPanel.Core.Contracts.DAL;
using OmidBank.AdminPanel.Core.Contracts.DAL.Approvals;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Options;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Response;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Models;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.AdminPanel.Core.Domain.Approvals;
using OmidBank.AdminPanel.Core.Domain.Common.Exceptions;
using OmidBank.AdminPanel.Core.Domain.SecurityEvents;
using OmidBank.AdminPanel.Resource.Globals.Errors;

namespace OmidBank.AdminPanel.Core.ApplicationService.Services.Approvals;

/// <summary>
/// Maker-checker عمومی: یک ادمین درخواست می‌دهد، ادمین دیگر تأیید یا رد می‌کند. عملیات فقط بعد از تأیید و با
/// <see cref="IApprovalHandler"/> هم‌نام اجرا می‌شود؛ تأیید و اجرا با هم ذخیره می‌شوند (اگر اجرا خطا بدهد هیچ‌کدام ذخیره نمی‌شود).
/// </summary>
public class ApprovalService(
    IApprovalRequestsCommandRepository approvals,
    IEnumerable<IApprovalHandler> handlers,
    IRequestContext requestContext,
    ISecurityEventLog securityLog,
    IOptions<ApprovalOptions> options,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IApprovalService
{
    private const int DueBatchSize = 100;

    private readonly Dictionary<string, IApprovalHandler> handlerByOperation =
        handlers.ToDictionary(h => h.Operation, StringComparer.Ordinal);

    public async Task<Result<ApprovalResponse>> Submit(SubmitApprovalRequest request, CancellationToken ct)
    {
        if (requestContext.CurrentUserId is not { } actor)
            return ServiceResults.Unauthorized<ApprovalResponse>();

        var operation = request.Operation?.Trim() ?? string.Empty;
        if (!handlerByOperation.ContainsKey(operation))
            return HandlerMissing();

        ApprovalRequest approval;
        try
        {
            approval = ApprovalRequest.Submit(operation, request.TargetId, request.Payload, actor, options.Value.Lifetime, Now());
        }
        catch (BusinessException exception)
        {
            return Failed(exception);
        }

        await approvals.InsertAsync(approval, ct);
        await securityLog.AddAsync(ESecurityEventType.ApprovalSubmitted, true, request.TargetId, null, operation, ct);
        return await SaveAsync(approval, null, ct);
    }

    public Task<Result<ApprovalResponse>> Approve(Guid id, CancellationToken ct) =>
        Decide(id, async (approval, actor, now) =>
        {
            if (!handlerByOperation.TryGetValue(approval.Operation, out var handler))
                return (HandlerMissing(), null);

            approval.Approve(actor, now);
            var output = await handler.ApplyAsync(approval, now, ct);
            approval.MarkApplied(now);
            await securityLog.AddAsync(ESecurityEventType.ApprovalDecided, true, approval.TargetId, null,
                $"{approval.Operation}: {EApprovalStatus.Applied}", ct);
            return (null, output);
        }, ct);

    public Task<Result<ApprovalResponse>> Reject(ApprovalDecisionRequest request, CancellationToken ct) =>
        Decide(request.Id, async (approval, actor, now) =>
        {
            approval.Reject(actor, request.Reason, now);
            await securityLog.AddAsync(ESecurityEventType.ApprovalDecided, false, approval.TargetId, null,
                $"{approval.Operation}: {EApprovalStatus.Rejected}", ct);
            return (null, null);
        }, ct);

    public Task<Result<ApprovalResponse>> Cancel(Guid id, CancellationToken ct) =>
        Decide(id, async (approval, actor, now) =>
        {
            approval.Cancel(actor, now);
            await securityLog.AddAsync(ESecurityEventType.ApprovalDecided, false, approval.TargetId, null,
                $"{approval.Operation}: {EApprovalStatus.Cancelled}", ct);
            return (null, null);
        }, ct);

    public async Task<Result<ApprovalResponse>> Get(Guid id, CancellationToken ct)
    {
        var approval = await approvals.RetrieveAsync(id, ct);
        return approval is null ? NotFound() : ServiceResults.Success(ApprovalResponse.From(approval));
    }

    public async Task<Result<PagedResponse<ApprovalResponse>>> List(ApprovalListRequest request, CancellationToken ct)
    {
        var page = Math.Max(request.Page, 1);
        var size = Math.Clamp(request.PageSize, 1, PagedRequest.MaxPageSize);
        var (items, total) = await approvals.ListAsync(request.Status, (page - 1) * size, size, ct);
        return ServiceResults.Success(new PagedResponse<ApprovalResponse>
        {
            Items = items.Select(m => ApprovalResponse.From(m)).ToList(),
            Total = total,
            Page = page,
            PageSize = size,
        });
    }

    public async Task<int> ExpireDueAsync(CancellationToken ct)
    {
        var now = Now();
        var expired = 0;
        foreach (var approval in await approvals.RetrievePendingDueAsync(now, DueBatchSize, ct))
        {
            if (!approval.ExpireIfDue(now))
                continue;

            await approvals.UpdateAsync(approval, ct);
            expired++;
        }

        if (expired > 0)
            await unitOfWork.SaveChangesAsync(ct);
        return expired;
    }

    /// <summary>درخواست را بار می‌کند، تصمیم را اعمال و ذخیره می‌کند. <paramref name="decide"/> خطا یا خروجی handler را برمی‌گرداند.</summary>
    private async Task<Result<ApprovalResponse>> Decide(
        Guid id,
        Func<ApprovalRequest, Guid, DateTime, Task<(Result<ApprovalResponse>? Failure, string? Output)>> decide,
        CancellationToken ct)
    {
        if (requestContext.CurrentUserId is not { } actor)
            return ServiceResults.Unauthorized<ApprovalResponse>();

        var approval = await approvals.RetrieveAsync(id, ct);
        if (approval is null)
            return NotFound();

        string? output;
        try
        {
            var (failure, result) = await decide(approval, actor, Now());
            if (failure is not null)
                return failure;
            output = result;
        }
        catch (BusinessException exception)
        {
            // Nothing is saved: the scoped context ends with the request, so a half-applied change is dropped.
            return Failed(exception);
        }

        await approvals.UpdateAsync(approval, ct);
        return await SaveAsync(approval, output, ct);
    }

    private async Task<Result<ApprovalResponse>> SaveAsync(ApprovalRequest approval, string? output, CancellationToken ct)
    {
        try
        {
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (ConcurrencyConflictException)
        {
            return ServiceResults.Conflict<ApprovalResponse>();
        }

        return ServiceResults.Success(ApprovalResponse.From(approval, output));
    }

    private DateTime Now() => timeProvider.GetLocalNow().DateTime;

    private static Result<ApprovalResponse> NotFound() =>
        ServiceResults.NotFound<ApprovalResponse>(AdminPanelErrorCodes.ApprovalNotFound, AdminPanelErrorMessages.ApprovalNotFound);

    private static Result<ApprovalResponse> HandlerMissing() =>
        ServiceResults.Failure<ApprovalResponse>(EErrorCategory.Validation, AdminPanelErrorCodes.RequestInvalid,
            AdminPanelErrorMessages.ApprovalHandlerMissing);

    private static Result<ApprovalResponse> Failed(BusinessException exception) =>
        ServiceResults.Failed<ApprovalResponse>(exception, AdminPanelErrorCodes.ApprovalRejected);
}
