using Microsoft.AspNetCore.Mvc.ModelBinding;
using Newtonsoft.Json;

namespace OmidBank.Common.Requests;

public class RequestInfo
{
    [BindNever] [JsonIgnore] public string Token { get; set; } = string.Empty;
    [BindNever] [JsonIgnore] public string APIKey { get; set; } = string.Empty;
    [BindNever] [JsonIgnore] public string Version { get; set; } = string.Empty;
    [BindNever] [JsonIgnore] public string IP { get; set; } = string.Empty;
    [BindNever] [JsonIgnore] public string MobileNumber { get; set; } = string.Empty;
    [BindNever] [JsonIgnore] public string DeviceInfo { get; set; } = string.Empty;
    [BindNever] [JsonIgnore] public string UserAgent { get; set; } = string.Empty;
    [BindNever] [JsonIgnore] public string UserTokenId { get; set; } = string.Empty;
    [BindNever] [JsonIgnore] public AppEnum AppId { get; set; }
    [BindNever] [JsonIgnore] public DeviceTypeEnum DeviceTypeId { get; set; }
    [BindNever] [JsonIgnore] public DateTime RequestTime { get; set; }
    [BindNever] [JsonIgnore] public string RequestUrl { get; set; } = string.Empty;
    [BindNever] [JsonIgnore] public LanguageTypeEnum Language { get; set; }
    [BindNever] [JsonIgnore] public int? ServiceStatus { get; set; }
    [BindNever] [JsonIgnore] public object? ResponseModel { get; set; }
    [BindNever] [JsonIgnore] public string? ApiKeyInternal { get; set; }
    [BindNever] [JsonIgnore] public string? NationalCode { get; set; }
    [BindNever] [JsonIgnore] public string? AccessToken { get; set; }
}
