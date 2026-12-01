using OmidBank.Common.Requests;
using OmidBank.AdminPanel.Core.Contracts.Services.Common.Request;

namespace OmidBank.AdminPanel.Core.Contracts.Services.Applications.Request;

public record CreateApplicationRequest : BaseRequest
{
    /// <summary>کلید ثابت و یکتا، مثل <c>facility</c> (حروف کوچک انگلیسی، رقم، <c>. _ -</c>).</summary>
    public string ApplicationName { get; set; } = null!;

    public string Title { get; set; } = null!;
}

/// <summary>ApplicationName بعد از ساخت تغییر نمی‌کند؛ فقط عنوان.</summary>
public record UpdateApplicationRequest : BaseRequest
{
    public Guid Id { get; set; }

    public string Title { get; set; } = null!;
}

public record ApplicationListRequest : PagedRequest
{
    public bool? IsActive { get; set; }
}
