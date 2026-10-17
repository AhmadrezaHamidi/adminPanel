# تغییرات ActiveTokenModel و ActiveTokenStatus

کد کامل `ActiveTokenModel` در گفتگو نبود؛ این‌ها را به کلاس فعلی اضافه کن.

```csharp
public enum ActiveTokenStatus
{
    Active,
    Used,
    Expired,
    Revoked,   // [جدید] ابطال دستی، تغییر دسترسی، Logout
}
```

```csharp
// داخل ActiveTokenModel
public int? PanelUserId { get; private set; }          // [جدید]
public Guid? SessionId { get; private set; }           // [جدید] کلید Redis: session:{SessionId}
public int? PermissionVersion { get; private set; }    // [جدید] نسخهٔ دسترسی هنگام ورود
public DateTime? RevokedAt { get; private set; }       // [جدید]
public string? RevokeReason { get; private set; }      // [جدید] Logout / PermissionChanged / AdminRevoked / UserDeactivated

// [جدید] factory مخصوص کاربر پنل (CreateToken فعلی برای مشتری می‌ماند)
public static ActiveTokenModel CreatePanelSession(int panelUserId, Guid sessionId, int permissionVersion,
    string token, string? deviceInfo, string? version, string? ip, long expiresAtUnixMs) { ... }

// [جدید]
public void Revoke(string reason, DateTime now)
{
    if (Status != ActiveTokenStatus.Active) return;
    Status = ActiveTokenStatus.Revoked;
    RevokedAt = now;
    RevokeReason = reason;
}
```

**نکته:** در `LoginHandler` فعلی `mobileNumber: user.MobileNumber` برای کاربر پنل پاس داده می‌شود. با `CreatePanelSession` دیگر لازم نیست.
