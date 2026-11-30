using Microsoft.Extensions.Options;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using OmidBank.Common.Data.Abstraction;
using OmidBank.AdminPanel.Core.ApplicationService.Services.Approvals;
using OmidBank.AdminPanel.Core.Contracts.DAL.Approvals;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Options;
using OmidBank.AdminPanel.Core.Contracts.Services.Approvals.Request;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Abstractions;
using OmidBank.AdminPanel.Core.Contracts.Services.SecurityEvents.Abstractions;
using OmidBank.AdminPanel.Core.Domain.Approvals;
using OmidBank.AdminPanel.Core.Domain.Approvals.Exceptions;
using OmidBank.AdminPanel.Core.Domain.SecurityEvents;
using OmidBank.AdminPanel.Resource.Globals.Errors;
using OmidBank.AdminPanel.UnitTest.TestData;

namespace OmidBank.AdminPanel.UnitTest.Template;

/// <summary>Template: generic maker-checker service; the operation runs only after a second admin approves.</summary>
public class ApprovalServiceTests
{
    private const string Operation = "test.operation";
    private static readonly Guid Maker = Guid.NewGuid();
    private static readonly Guid Checker = Guid.NewGuid();

    private readonly IApprovalRequestsCommandRepository approvals = Substitute.For<IApprovalRequestsCommandRepository>();
    private readonly IApprovalHandler handler = Substitute.For<IApprovalHandler>();
    private readonly IRequestContext requestContext = Substitute.For<IRequestContext>();
    private readonly ISecurityEventLog securityLog = Substitute.For<ISecurityEventLog>();
    private readonly IUnitOfWork unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly ApprovalService service;

    public ApprovalServiceTests()
    {
        handler.Operation.Returns(Operation);
        service = new ApprovalService(approvals, [handler], requestContext, securityLog,
            Options.Create(new ApprovalOptions()), unitOfWork, new FixedTime(Make.Now));
    }

    private ApprovalRequest Pending()
    {
        var request = ApprovalRequest.Submit(Operation, Guid.NewGuid(), null, Maker, TimeSpan.FromDays(2), Make.Now.AddHours(-1));
        approvals.RetrieveAsync(request.BusinessId, Arg.Any<CancellationToken>()).Returns(request);
        return request;
    }

    private void SignedIn(Guid userId) => requestContext.CurrentUserId.Returns(userId);

    [Fact]
    public async Task submit_stores_a_pending_request_and_does_not_run_the_operation()
    {
        SignedIn(Maker);

        var result = await service.Submit(new SubmitApprovalRequest { Operation = Operation, TargetId = Guid.NewGuid() }, default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Status.Should().Be(EApprovalStatus.Pending);
        result.Data.RequestedBy.Should().Be(Maker);
        await approvals.Received(1).InsertAsync(Arg.Any<ApprovalRequest>(), Arg.Any<CancellationToken>());
        await handler.DidNotReceiveWithAnyArgs().ApplyAsync(default!, default, default);
        await securityLog.Received(1).AddAsync(ESecurityEventType.ApprovalSubmitted, true, Arg.Any<Guid?>(), Arg.Any<string?>(), Operation, Arg.Any<CancellationToken>());
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task submit_refuses_an_operation_without_a_handler()
    {
        SignedIn(Maker);

        var result = await service.Submit(new SubmitApprovalRequest { Operation = "unknown.operation" }, default);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Message.Should().Be(AdminPanelErrorMessages.ApprovalHandlerMissing);
        await approvals.DidNotReceiveWithAnyArgs().InsertAsync(default!, default);
    }

    [Fact]
    public async Task approve_runs_the_handler_then_marks_the_request_applied()
    {
        var request = Pending();
        handler.ApplyAsync(request, Make.Now, Arg.Any<CancellationToken>()).Returns("one-time output");
        SignedIn(Checker);

        var result = await service.Approve(request.BusinessId, default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Status.Should().Be(EApprovalStatus.Applied);
        result.Data.DecidedBy.Should().Be(Checker);
        result.Data.AppliedAt.Should().Be(Make.Now);
        result.Data.Output.Should().Be("one-time output");
        await handler.Received(1).ApplyAsync(request, Make.Now, Arg.Any<CancellationToken>());
        await approvals.Received(1).UpdateAsync(request, Arg.Any<CancellationToken>());
        await unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task the_requester_cannot_approve_and_nothing_runs()
    {
        var request = Pending();
        SignedIn(Maker);

        var result = await service.Approve(request.BusinessId, default);

        result.IsSuccess.Should().BeFalse();
        request.Status.Should().Be(EApprovalStatus.Pending);
        await handler.DidNotReceiveWithAnyArgs().ApplyAsync(default!, default, default);
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task a_failing_handler_saves_nothing()
    {
        var request = Pending();
        handler.ApplyAsync(request, Arg.Any<DateTime>(), Arg.Any<CancellationToken>()).ThrowsAsync(new ApprovalTargetNotFoundException());
        SignedIn(Checker);

        var result = await service.Approve(request.BusinessId, default);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Code.Should().Be(AdminPanelErrorCodes.ApprovalRejected);
        request.Status.Should().NotBe(EApprovalStatus.Applied);
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task approve_refuses_when_the_handler_was_removed_after_submit()
    {
        var request = ApprovalRequest.Submit("removed.operation", null, null, Maker, TimeSpan.FromDays(1), Make.Now);
        approvals.RetrieveAsync(request.BusinessId, Arg.Any<CancellationToken>()).Returns(request);
        SignedIn(Checker);

        var result = await service.Approve(request.BusinessId, default);

        result.IsSuccess.Should().BeFalse();
        request.Status.Should().Be(EApprovalStatus.Pending);
        await unitOfWork.DidNotReceiveWithAnyArgs().SaveChangesAsync(default);
    }

    [Fact]
    public async Task reject_never_runs_the_operation()
    {
        var request = Pending();
        SignedIn(Checker);

        var result = await service.Reject(new ApprovalDecisionRequest { Id = request.BusinessId, Reason = "not needed" }, default);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Status.Should().Be(EApprovalStatus.Rejected);
        await handler.DidNotReceiveWithAnyArgs().ApplyAsync(default!, default, default);
        await securityLog.Received(1).AddAsync(ESecurityEventType.ApprovalDecided, Arg.Is(false), Arg.Any<Guid?>(), Arg.Any<string?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task only_the_requester_can_cancel()
    {
        var request = Pending();
        SignedIn(Checker);

        (await service.Cancel(request.BusinessId, default)).IsSuccess.Should().BeFalse();

        SignedIn(Maker);
        var result = await service.Cancel(request.BusinessId, default);
        result.IsSuccess.Should().BeTrue();
        result.Data!.Status.Should().Be(EApprovalStatus.Cancelled);
    }

    [Fact]
    public async Task an_unknown_request_is_not_found()
    {
        SignedIn(Checker);

        var result = await service.Approve(Guid.NewGuid(), default);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Code.Should().Be(AdminPanelErrorCodes.ApprovalNotFound);
    }

    [Fact]
    public async Task an_anonymous_caller_cannot_decide()
    {
        var request = Pending();
        requestContext.CurrentUserId.Returns((Guid?)null);

        var result = await service.Approve(request.BusinessId, default);

        result.IsSuccess.Should().BeFalse();
        result.Error!.Code.Should().Be(AdminPanelErrorCodes.Unauthorized);
    }

    private sealed class FixedTime(DateTime now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new DateTimeOffset(now).ToUniversalTime();

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Local;
    }
}
