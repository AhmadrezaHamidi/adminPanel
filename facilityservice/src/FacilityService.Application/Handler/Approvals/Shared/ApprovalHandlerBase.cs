using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using FacilityService.Contracts.Common;
using FacilityService.Contracts.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.Handler.Approvals.Shared;

/// <summary>عضوهای مشترک Handlerهای این بخش (قبلاً در ApprovalHandlers).</summary>
public abstract class ApprovalHandlerBase(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time) : FacilityPanelHandlerBase(db, user, time)
{
    protected string ViewKey(ApprovalStage stage) => stage == ApprovalStage.Manager ? K.ManagerApprovalView : K.CreditApprovalView;

    protected static string DecideKey(ApprovalStage stage, bool approve) => (stage, approve) switch
    {
        (ApprovalStage.Manager, true) => K.ManagerApprovalApprove,
        (ApprovalStage.Manager, false) => K.ManagerApprovalReject,
        (ApprovalStage.Credit, true) => K.CreditApprovalApprove,
        _ => K.CreditApprovalReject,
    };

    /// <summary>
    /// بدون فیلتر وضعیت: مدیر شرکت فقط منتظر تصمیم؛ اعتبارات منتظر + تأییدشده/ردشده (برای «مرحلهٔ پس از تأیید»، مثل نمونهٔ پنل).
    /// </summary>
    protected static LoanRequestStatus[] DefaultStatuses(ApprovalStage stage) => stage switch
    {
        ApprovalStage.Manager => [LoanRequestStatus.PendingManager],
        _ => [LoanRequestStatus.PendingCredit, LoanRequestStatus.RejectedByCredit, LoanRequestStatus.Approved],
    };

    /// <summary>
    /// وضعیت‌هایی که فیلتر صف هر مرحله می‌پذیرد. فیلتر خارج از مرحله رد می‌شود تا کاربر شعبه با «stage=Credit&amp;status=1»
    /// درخواست‌های مرحلهٔ مدیر شرکت را نبیند (قاعدهٔ فرایندی ۱).
    /// </summary>
    protected static LoanRequestStatus[] StageStatuses(ApprovalStage stage) => stage switch
    {
        ApprovalStage.Manager => [LoanRequestStatus.PendingManager, LoanRequestStatus.RejectedByManager],
        // وضعیت‌های قدیمی دیجیتال فقط برای فیلتر داده‌های قبلی
        _ => [.. DefaultStatuses(stage), LoanRequestStatus.PendingDigital, LoanRequestStatus.RejectedByDigital],
    };
}
