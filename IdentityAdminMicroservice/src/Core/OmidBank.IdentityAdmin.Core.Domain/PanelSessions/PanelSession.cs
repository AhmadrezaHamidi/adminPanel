using OmidBank.IdentityAdmin.Core.Domain.Common;
using OmidBank.IdentityAdmin.Core.Domain.PanelSessions.Exceptions;

namespace OmidBank.IdentityAdmin.Core.Domain.PanelSessions;

/// <summary>
/// One login of a panel user (one access token). Replaces the Redis keys TosanUserSessionId, SessionDevice and
/// PanelSessions of the old Identity: a token works only while its session is active, not expired, and used
/// from the device that logged in (pentest WSTG-SESS-07).
/// </summary>
public class PanelSession : AggregateRoot<long>
{
    public const int IpAddressMaxLength = 45;

    public Guid PanelUserId { get; private set; }

    public TokenHash TokenHash { get; private set; } = default!;

    public DeviceFingerprint Device { get; private set; } = default!;

    public string? IpAddress { get; private set; }

    public DateTime StartedAt { get; private set; }

    public DateTime ExpiresAt { get; private set; }

    public EPanelSessionStatus Status { get; private set; }

    public DateTime? EndedAt { get; private set; }

    public ESessionEndReason? EndReason { get; private set; }

    private PanelSession()
    {
    }

    public static PanelSession Start(
        Guid panelUserId,
        TokenHash tokenHash,
        DeviceFingerprint device,
        string? ipAddress,
        TimeSpan lifetime,
        DateTime now)
    {
        ArgumentNullException.ThrowIfNull(tokenHash);
        ArgumentNullException.ThrowIfNull(device);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(lifetime, TimeSpan.Zero);

        return new PanelSession
        {
            PanelUserId = BusinessIds.Require(panelUserId),
            TokenHash = tokenHash,
            Device = device,
            IpAddress = ipAddress is { Length: > IpAddressMaxLength } ip ? ip[..IpAddressMaxLength] : ipAddress,
            StartedAt = now,
            ExpiresAt = now.Add(lifetime),
            Status = EPanelSessionStatus.Active,
            CreatedAt = now,
            ModifiedAt = now
        };
    }

    public static PanelSession Reconstitute(
        long id,
        Guid businessId,
        Guid panelUserId,
        TokenHash tokenHash,
        DeviceFingerprint device,
        string? ipAddress,
        DateTime startedAt,
        DateTime expiresAt,
        EPanelSessionStatus status,
        DateTime? endedAt,
        ESessionEndReason? endReason,
        DateTime createdAt,
        DateTime modifiedAt) =>
        new()
        {
            Id = id,
            BusinessId = BusinessIds.Require(businessId),
            PanelUserId = panelUserId,
            TokenHash = tokenHash,
            Device = device,
            IpAddress = ipAddress,
            StartedAt = startedAt,
            ExpiresAt = expiresAt,
            Status = status,
            EndedAt = endedAt,
            EndReason = endReason,
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt
        };

    public bool IsActiveAt(DateTime now) => Status == EPanelSessionStatus.Active && now < ExpiresAt;

    /// <summary>Every request: the session is active, not expired, and used from the same device.</summary>
    public void EnsureUsableFrom(DeviceFingerprint device, DateTime now)
    {
        if (Status != EPanelSessionStatus.Active)
            throw new PanelSessionRevokedException();
        if (now >= ExpiresAt)
            throw new PanelSessionExpiredException();
        if (device != Device)
            throw new PanelSessionDeviceMismatchException();
    }

    /// <summary>A no-op for a session that already ended, so the first reason is kept.</summary>
    public bool End(ESessionEndReason reason, DateTime now)
    {
        if (Status != EPanelSessionStatus.Active)
            return false;

        Status = EPanelSessionStatus.Ended;
        EndReason = reason;
        EndedAt = now;
        ModifiedAt = now;
        return true;
    }
}
