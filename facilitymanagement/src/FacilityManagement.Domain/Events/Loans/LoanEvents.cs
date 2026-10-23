namespace FacilityManagement.Domain.Events.Loans;

/// <summary>ثبت دستهٔ درخواست وام برای چند نفر (BatchId پیش از ذخیره هنوز ساخته نشده).</summary>
public sealed record LoanBatchSubmitted(long CompanyId, int PlanId, int Count, long Total, Registrar By, DateTime At) : DomainEvent;

/// <summary>افزودن یک نفر به دستهٔ موجود.</summary>
public sealed record LoanBatchMemberAdded(long BatchId, long CompanyId, long PersonnelId, long Amount, Registrar By, DateTime At) : DomainEvent;

/// <summary>تصمیم (تأیید/رد) یک مرحله: مدیر شرکت یا تأیید اعتبارات.</summary>
public sealed record LoanRequestStageDecided(long RequestId, long CompanyId, ApprovalStage Stage, bool Approved,
    LoanRequestStatus From, LoanRequestStatus To, string? ReasonTitle, Registrar By, DateTime At) : DomainEvent;

/// <summary>لغو درخواست با دلیل (US-D5).</summary>
public sealed record LoanRequestCancelled(long RequestId, long CompanyId, LoanRequestStatus From, string ReasonTitle, Registrar By, DateTime At) : DomainEvent;

/// <summary>حذف فرد از دسته قبل از تأیید اعتبارات (US-D4).</summary>
public sealed record LoanRequestRemovedFromBatch(long RequestId, long CompanyId, LoanRequestStatus From, Registrar By, DateTime At) : DomainEvent;

/// <summary>تغییر مرحلهٔ پس از تأیید.</summary>
public sealed record LoanPostStageChanged(long RequestId, long CompanyId, PostApprovalStage? From, PostApprovalStage To, Registrar By, DateTime At) : DomainEvent;
