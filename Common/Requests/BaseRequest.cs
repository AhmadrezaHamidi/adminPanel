using Microsoft.AspNetCore.Mvc.ModelBinding;
using Newtonsoft.Json;

namespace OmidBank.Common.Requests;

public record BaseRequest
{

    [BindNever]
    [JsonIgnore] public CurrentUserModel? CurrentUser { get; set; }

    [BindNever]
    [JsonIgnore] public RequestInfo RequestInfo { get; set; } = null!;

    [BindNever]
    [JsonIgnore]
    public bool IsLogin => CurrentUser != null;
}
