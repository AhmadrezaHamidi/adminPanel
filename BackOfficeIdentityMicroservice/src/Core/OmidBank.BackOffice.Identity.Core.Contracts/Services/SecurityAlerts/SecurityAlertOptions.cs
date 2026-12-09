using OmidBank.BackOffice.Identity.Core.Domain.SecurityEvents;

namespace OmidBank.BackOffice.Identity.Core.Contracts.Services.SecurityAlerts;

/// <summary>Section <c>SecurityAlerts</c>. A rule fires when <see cref="AlertRule.Threshold"/> events of its types happen within <see cref="Window"/>.</summary>
public sealed class SecurityAlertOptions
{
    public const string SectionName = "SecurityAlerts";

    public bool Enabled { get; set; } = true;
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(1);
    public TimeSpan Window { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>Security team's mobiles; empty = log and event only, no SMS.</summary>
    public List<string> Mobiles { get; set; } = [];

    public List<AlertRule> Rules { get; set; } =
    [
        new() { Name = "LoginFailedPerIp", Types = [ESecurityEventType.LoginFailed], By = EAlertGroup.Ip, Threshold = 20 },
        new() { Name = "LoginFailedPerUser", Types = [ESecurityEventType.LoginFailed, ESecurityEventType.OtpFailed], By = EAlertGroup.User, Threshold = 10 },
        new() { Name = "AccessDeniedPerIp", Types = [ESecurityEventType.AccessDenied], By = EAlertGroup.Ip, Threshold = 50 },
        new() { Name = "Lockout", Types = [ESecurityEventType.UserLocked, ESecurityEventType.OtpLocked, ESecurityEventType.IpLocked], By = EAlertGroup.None, Threshold = 1 },
        new() { Name = "DeviceMismatch", Types = [ESecurityEventType.DeviceMismatch], By = EAlertGroup.None, Threshold = 1 }
    ];
}

public sealed class AlertRule
{
    public string Name { get; set; } = string.Empty;
    public List<ESecurityEventType> Types { get; set; } = [];
    public EAlertGroup By { get; set; }
    public int Threshold { get; set; }
}

public enum EAlertGroup { None = 0, Ip = 1, User = 2 }
