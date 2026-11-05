namespace OmidBank.Common.Interface;

/// <summary>Request metadata the base controller copies onto every query/command.</summary>
public class RequestInfo
{
    public string Token { get; set; }
    public string MobileNumber { get; set; }
    public string DeviceInfo { get; set; }
    public string Version { get; set; }
    public string AppId { get; set; }
    public string IP { get; set; }
    public string RequestUrl { get; set; }
    public int ServiceStatus { get; set; }
}
