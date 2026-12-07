using OmidBank.Common.Requests;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Branches.Request;

public record CreateBranchRequest : BaseRequest
{
    /// <summary>کد شعبه، دقیقاً همان‌طور که در سامانه‌های بانک است (مثلاً <c>001</c>)؛ بعد از ثبت تغییر نمی‌کند.</summary>
    public string Code { get; set; } = null!;

    public string Title { get; set; } = null!;
}

/// <summary>کد شعبه بعد از ساخت تغییر نمی‌کند؛ فقط نام.</summary>
public record UpdateBranchRequest : BaseRequest
{
    public Guid Id { get; set; }

    public string Title { get; set; } = null!;
}

public record BranchListRequest : PagedRequest
{
    public bool? IsActive { get; set; }
}
