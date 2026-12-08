using OmidBank.Common.Requests;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.Branches.Request;

public record CreateBranchRequest : BaseRequest
{
    /// <summary>کد شعبه، دقیقاً همان‌طور که در سامانه‌های بانک است (مثلاً <c>001</c>)؛ بعد از ثبت تغییر نمی‌کند.</summary>
    public string Code { get; set; } = null!;

    public string Title { get; set; } = null!;
}
