using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Request;

/// <summary>کد شعبه بعد از ساخت تغییر نمی‌کند؛ فقط نام.</summary>
public record UpdateBranchRequest : BaseRequest
{
    public Guid Id { get; set; }

    public string Title { get; set; } = null!;
}
