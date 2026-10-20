using static OmidBank.Common.Enums;

namespace OmidBank.Common.Base.Shared;

public class BaseMessageResponse<T>
{
    public bool IsSuccess { get; set; }
    public EResponseStatusCode StatusCode { get; set; }
    public string Message { get; set; }
    public T Data { get; set; }
}
