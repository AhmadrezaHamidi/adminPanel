using System.Text.RegularExpressions;
using OmidBank.AdminPanel.Core.Domain.Applications;
using OmidBank.AdminPanel.Core.Domain.Applications.Exceptions;
using OmidBank.AdminPanel.Core.Domain.Common;
using OmidBank.AdminPanel.Core.Domain.PanelUsers.Events;
using OmidBank.AdminPanel.Core.Domain.PanelUsers.Exceptions;
using OmidBank.AdminPanel.Core.Domain.Roles;

namespace OmidBank.AdminPanel.Core.Domain.PanelUsers;

/// <summary>
/// کاربر پنل مدیریت. Owns its credentials (bcrypt hash, MustChangePassword), its identity (national code and
/// mobile, matched with Shahkar by the application before they are set) and its role/group memberships with the
/// data-scope rules. Sessions and login challenges are separate aggregates that refer to the user by id.
/// </summary>
public partial class PanelUser : AggregateRoot<long>, IHasDomainEvents
{
    public const int FullNameMaxLength = 100;
    public const int BranchCodeMaxLength = Domain.PanelUsers.BranchCode.MaxLength;
    public const int BranchNameMaxLength = 100;
    public const int CompanyIdMaxLength = Domain.PanelUsers.CompanyId.MaxLength;
    public const int UserCodeMaxLength = 20;

    /// <summary>Template: انتقال‌های مجاز چرخهٔ عمر کاربر.</summary>
    private static readonly StateMachine<EPanelUserStatus> Lifecycle = new StateMachine<EPanelUserStatus>()
        .Allow(EPanelUserStatus.Active, EPanelUserStatus.Inactive, EPanelUserStatus.Suspended, EPanelUserStatus.Locked)
        .Allow(EPanelUserStatus.Suspended, EPanelUserStatus.Active, EPanelUserStatus.Inactive, EPanelUserStatus.Locked)
        .Allow(EPanelUserStatus.Locked, EPanelUserStatus.Active, EPanelUserStatus.Inactive)
        .Allow(EPanelUserStatus.Inactive, EPanelUserStatus.Active);

    private readonly List<PanelUserRole> _roles = [];
    private readonly DomainEvents _events = new();
    private readonly List<PasswordHash> _passwordHistory = [];

    /// <summary>How many recent passwords (the current one included) may not be chosen again.</summary>
    public const int PasswordHistorySize = 5;

    /// <summary>Hashes of the previous passwords, newest first (at most <see cref="PasswordHistorySize"/> − 1).</summary>
    public IReadOnlyList<PasswordHash> PasswordHistory => _passwordHistory;

    /// <summary>The <see cref="Application"/> (BusinessId) this user is defined for; <c>null</c> = not set.</summary>
    public Guid? ApplicationId { get; private set; }

    /// <summary>Template: events raised since the last save (see <see cref="IHasDomainEvents"/>).</summary>
    public IReadOnlyList<IDomainEvent> DomainEvents => _events.Items;

    public void ClearDomainEvents() => _events.Clear();

    public UserName UserName { get; private set; } = default!;

    public string? FullName { get; private set; }

    public NationalCode NationalCode { get; private set; } = default!;

    /// <summary>Required: the second login step sends the code here (pentest WSTG-AUTH-06).</summary>
    public Msisdn Mobile { get; private set; } = default!;

    public Email? Email { get; private set; }

    /// <summary>کد کاربر.</summary>
    public string? UserCode { get; private set; }

    /// <summary>The branch whose companies a branch role sees.</summary>
    public BranchCode? BranchCode { get; private set; }

    public string? BranchName { get; private set; }

    /// <summary>Facility company id; only kept while the user has a company role.</summary>
    public CompanyId? CompanyId { get; private set; }

    public PasswordHash PasswordHash { get; private set; } = default!;

    /// <summary>Pentest WSTG-AUTH-03: after an admin creates the user or resets the password, no permission works until the user picks a new one.</summary>
    public bool MustChangePassword { get; private set; }

    public DateTime? PasswordChangedAt { get; private set; }

    public DateTime? LastLoginAt { get; private set; }

    public EPanelUserStatus Status { get; private set; }

    public IReadOnlyCollection<PanelUserRole> Roles => _roles;

    public bool IsActive => Status == EPanelUserStatus.Active;

    private PanelUser()
    {
    }

    /// <summary>Created by an admin with a temporary password, which the user must change at the first login.</summary>
    public static PanelUser Register(
        UserName userName,
        NationalCode nationalCode,
        Msisdn mobile,
        PanelUserDetails profile,
        PlainPassword temporaryPassword,
        IPasswordHasher hasher,
        DateTime now)
    {
        ArgumentNullException.ThrowIfNull(userName);
        ArgumentNullException.ThrowIfNull(nationalCode);
        ArgumentNullException.ThrowIfNull(mobile);
        ArgumentNullException.ThrowIfNull(temporaryPassword);
        ArgumentNullException.ThrowIfNull(hasher);

        var user = new PanelUser
        {
            UserName = userName,
            NationalCode = nationalCode,
            Mobile = mobile,
            PasswordHash = hasher.Hash(temporaryPassword),
            MustChangePassword = true,
            Status = EPanelUserStatus.Active,
            CreatedAt = now,
            ModifiedAt = now
        };
        user.ApplyProfile(profile);
        return user;
    }

    internal static PanelUser Reconstitute(
        long id,
        Guid businessId,
        UserName userName,
        string? fullName,
        NationalCode nationalCode,
        Msisdn mobile,
        Email? email,
        string? userCode,
        BranchCode? branchCode,
        string? branchName,
        CompanyId? companyId,
        PasswordHash passwordHash,
        bool mustChangePassword,
        DateTime? passwordChangedAt,
        DateTime? lastLoginAt,
        EPanelUserStatus status,
        DateTime createdAt,
        DateTime modifiedAt,
        IEnumerable<PanelUserRole> roles,
        IEnumerable<PasswordHash>? passwordHistory = null,
        Guid? applicationId = null)
    {
        ArgumentNullException.ThrowIfNull(roles);

        var user = new PanelUser
        {
            Id = id,
            BusinessId = BusinessIds.Require(businessId),
            UserName = userName,
            FullName = fullName,
            NationalCode = nationalCode,
            Mobile = mobile,
            Email = email,
            UserCode = userCode,
            BranchCode = branchCode,
            BranchName = branchName,
            CompanyId = companyId,
            PasswordHash = passwordHash,
            MustChangePassword = mustChangePassword,
            PasswordChangedAt = passwordChangedAt,
            LastLoginAt = lastLoginAt,
            Status = status,
            CreatedAt = createdAt,
            ModifiedAt = modifiedAt
        };
        user._roles.AddRange(roles);
        if (passwordHistory is not null)
            user._passwordHistory.AddRange(passwordHistory);
        user.ApplicationId = applicationId;
        return user;
    }

    // ── profile and identity ─────────────────────────────────────────────────

    /// <summary>
    /// Domain fix 2: the new profile must still fit the user's roles. A user with a branch role cannot lose the branch
    /// code here; otherwise the broken rule would only show up later, at login (<see cref="ResolveScope"/>).
    /// <paramref name="currentRoles"/> are the roles this user has now.
    /// </summary>
    public void ChangeProfile(PanelUserDetails profile, IReadOnlyCollection<Role> currentRoles, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(currentRoles);

        var branchCode = Domain.PanelUsers.BranchCode.OfOptional(profile.BranchCode);
        // Inactive roles and expired memberships are left out, as in ResolveScope: they give no access, so they need no scope.
        var activeIds = ActiveRoleIdsAt(now);
        EnsureScopes([.. currentRoles.Where(role => role.Kind == ERoleKind.Role && role.IsActive && activeIds.Contains(role.BusinessId))],
            CompanyId, branchCode);

        ApplyProfile(profile);
        ModifiedAt = now;
    }

    /// <summary>The application matches the pair with Shahkar before it calls this.</summary>
    public void ChangeIdentity(NationalCode nationalCode, Msisdn mobile, DateTime now)
    {
        NationalCode = nationalCode ?? throw new ArgumentNullException(nameof(nationalCode));
        Mobile = mobile ?? throw new ArgumentNullException(nameof(mobile));
        ModifiedAt = now;
    }

    /// <summary>Pentest WSTG-AUTH-08: the seeded <c>admin</c> is renamed after deploy.</summary>
    public void Rename(UserName userName, DateTime now)
    {
        UserName = userName ?? throw new ArgumentNullException(nameof(userName));
        ModifiedAt = now;
    }

    /// <summary>
    /// Domain fix 9: <c>true</c> only when the status really changed; the same status again is a no-op, so the caller
    /// skips the security event, ending sessions and ModifiedAt.
    /// </summary>
    public bool Activate(DateTime now) => MoveTo(EPanelUserStatus.Active, now);

    public bool Deactivate(DateTime now) => MoveTo(EPanelUserStatus.Inactive, now);

    /// <summary>Template (چرخهٔ عمر): تعلیق موقت؛ فقط از Active. ورود ممنوع تا ادمین دوباره فعال کند.</summary>
    public bool Suspend(DateTime now) => MoveTo(EPanelUserStatus.Suspended, now);

    /// <summary>Template (چرخهٔ عمر): قفل امنیتی؛ از Active یا Suspended. باز کردن = <see cref="Activate"/>.</summary>
    public bool Lock(DateTime now) => MoveTo(EPanelUserStatus.Locked, now);

    /// <summary>
    /// Template: کاربر فعالی که از <paramref name="maxIdle"/> پیش (از آخرین ورود، یا از ساخت اگر هرگز وارد نشده) وارد
    /// نشده، تعلیق می‌شود. برای job دوره‌ای؛ <c>true</c> یعنی همین الان تعلیق شد.
    /// </summary>
    public bool SuspendIfDormant(TimeSpan maxIdle, DateTime now) =>
        Status == EPanelUserStatus.Active && now - (LastLoginAt ?? CreatedAt) >= maxIdle && Suspend(now);

    /// <summary>
    /// Template (سیاست رمز): اگر رمز طبق <paramref name="policy"/> منقضی شده باشد، کاربر در ورود بعدی باید رمز را عوض
    /// کند. <c>true</c> یعنی همین الان لازم شد.
    /// </summary>
    public bool RequirePasswordChangeIfExpired(PasswordPolicy policy, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(policy);
        if (MustChangePassword || !policy.IsExpired(PasswordChangedAt ?? CreatedAt, now))
            return false;

        MustChangePassword = true;
        ModifiedAt = now;
        return true;
    }

    /// <summary>همان وضعیت = بدون تغییر (<c>false</c>)؛ انتقال غیرمجاز <c>StateTransitionInvalidException</c>.</summary>
    private bool MoveTo(EPanelUserStatus to, DateTime now)
    {
        if (Status == to)
            return false;

        Lifecycle.EnsureCanMove(Status, to);
        Status = to;
        ModifiedAt = now;
        IDomainEvent? raised = to switch
        {
            EPanelUserStatus.Inactive => new PanelUserDeactivated(BusinessId, now),
            EPanelUserStatus.Suspended => new PanelUserSuspended(BusinessId, now),
            EPanelUserStatus.Locked => new PanelUserLocked(BusinessId, now),
            _ => null
        };
        if (raised is not null)
            _events.Raise(raised);
        return true;
    }

    // ── credentials ──────────────────────────────────────────────────────────

    public void EnsureCanLogIn()
    {
        switch (Status)
        {
            case EPanelUserStatus.Active:
                return;
            case EPanelUserStatus.Suspended:
                throw new PanelUserSuspendedException();
            case EPanelUserStatus.Locked:
                throw new PanelUserLockedException();
            default:
                throw new PanelUserInactiveException();
        }
    }

    public bool VerifyPassword(string? password, IPasswordHasher hasher) => hasher.Verify(password, PasswordHash);

    /// <summary>After a successful login with an old SHA hash: store the same password as bcrypt.</summary>
    public void UpgradePasswordHash(string password, IPasswordHasher hasher, DateTime now)
    {
        if (!hasher.NeedsRehash(PasswordHash) || !hasher.Verify(password, PasswordHash))
            return;

        PasswordHash = hasher.Hash(PlainPassword.Existing(password));
        ModifiedAt = now;
    }

    /// <summary>«تغییر رمز من»: the current password is required; the new one must differ.</summary>
    public void ChangePassword(string? currentPassword, PlainPassword newPassword, IPasswordHasher hasher, DateTime now)
    {
        if (!hasher.Verify(currentPassword, PasswordHash))
            throw new PasswordCurrentWrongException();

        SetNewPassword(newPassword, hasher, now);
    }

    /// <summary>
    /// First login after an admin set the password: the password step of the login already checked the old one,
    /// so only the new one is given (POST Authentication/LoginChangePassword).
    /// </summary>
    public void ReplaceTemporaryPassword(PlainPassword newPassword, IPasswordHasher hasher, DateTime now)
    {
        if (!MustChangePassword)
            throw new PasswordChangeNotRequiredException();

        SetNewPassword(newPassword, hasher, now);
    }

    /// <summary>Admin reset: the user must pick a new password at the next login.</summary>
    public void ResetPassword(PlainPassword temporaryPassword, IPasswordHasher hasher, DateTime now)
    {
        RememberCurrentPassword();
        PasswordHash = hasher.Hash(temporaryPassword);
        MustChangePassword = true;
        PasswordChangedAt = now;
        ModifiedAt = now;
        _events.Raise(new PasswordChanged(BusinessId, now));
    }

    public void RecordLogin(DateTime now)
    {
        LastLoginAt = now;
        ModifiedAt = now;
    }

    // ── roles and groups ─────────────────────────────────────────────────────

    /// <summary>
    /// User form: replaces the user's roles (groups stay). At least one active role; a global role is enough,
    /// otherwise every role has the same scope and the user has the branch or the company it needs.
    /// </summary>
    public void AssignRoles(IReadOnlyCollection<Role> roles, string? companyId, DateTime now, DateTime? until = null)
    {
        ArgumentNullException.ThrowIfNull(roles);
        if (roles.Count == 0)
            throw new PanelUserRolesRequiredException();
        if (roles.Any(role => role.Kind != ERoleKind.Role))
            throw new RoleKindMismatchException();
        if (roles.Any(role => !role.IsActive))
            throw new RoleInactiveException();
        ValidityPeriod.Of(now, until); // check the end before anything changes

        var company = Domain.PanelUsers.CompanyId.OfOptional(companyId);
        EnsureScopes(roles, company);

        _roles.RemoveAll(membership => membership.RoleKind == ERoleKind.Role);
        foreach (var role in roles.DistinctBy(role => role.BusinessId))
            _roles.Add(PanelUserRole.Join(role, now, until));

        CompanyId = roles.Any(role => role.Scope == ERoleScope.Company) && roles.All(role => role.Scope != ERoleScope.Global)
            ? company
            : null;
        ModifiedAt = now;
        _events.Raise(new RolesChanged(BusinessId, now));
    }

    /// <summary>
    /// Role/group form adds this user. A role must fit the scope of the user's current roles
    /// (<paramref name="currentRoles"/>, the roles this user already has). <paramref name="until"/> ends the membership
    /// (temporary access); joining again renews the end date of an existing membership.
    /// </summary>
    public void Join(Role role, IReadOnlyCollection<Role> currentRoles, DateTime now, DateTime? until = null)
    {
        ArgumentNullException.ThrowIfNull(role);
        var existing = _roles.Find(membership => membership.RoleId == role.BusinessId);
        if (existing is not null)
        {
            if (existing.RenewUntil(now, until))
            {
                ModifiedAt = now;
                _events.Raise(new RolesChanged(BusinessId, now));
            }
            return;
        }

        // Domain fix 3: the same rule as AssignRoles; nobody joins a role or group that is switched off.
        if (!role.IsActive)
            throw new RoleInactiveException();

        if (role.Kind == ERoleKind.Role)
            EnsureScopes([.. currentRoles.Where(current => current.Kind == ERoleKind.Role), role], CompanyId);

        _roles.Add(PanelUserRole.Join(role, now, until));
        ModifiedAt = now;
        _events.Raise(new RolesChanged(BusinessId, now));
    }

    public void Leave(Guid roleId, DateTime now)
    {
        if (_roles.RemoveAll(membership => membership.RoleId == roleId) == 0)
            return;

        ModifiedAt = now;
        _events.Raise(new RolesChanged(BusinessId, now));
    }

    /// <summary>Sets the user's application; an inactive application takes no new users.</summary>
    public void AssignApplication(Application application, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(application);
        if (ApplicationId == application.BusinessId)
            return;
        if (!application.IsActive)
            throw new ApplicationInactiveException();

        ApplicationId = application.BusinessId;
        ModifiedAt = now;
    }

    public bool IsMemberOf(Guid roleId) => _roles.Any(membership => membership.RoleId == roleId);

    /// <summary>The roles and groups that give access at <paramref name="now"/> (expired memberships left out).</summary>
    public IReadOnlyList<Guid> ActiveRoleIdsAt(DateTime now) =>
        [.. _roles.Where(membership => membership.IsActiveAt(now)).Select(membership => membership.RoleId)];

    /// <summary>
    /// The data scope from the user's active roles that grant permissions (<paramref name="keyedRoles"/>); old roles
    /// with no permission are ignored, because their default scope is global. Inconsistent data closes access.
    /// </summary>
    public AccessScope ResolveScope(IReadOnlyCollection<Role> keyedRoles)
    {
        var scopes = keyedRoles.Select(role => role.Scope).Distinct().ToList();
        if (scopes.Count == 0 || scopes.Contains(ERoleScope.Global))
            return AccessScope.Global;
        if (scopes.Count != 1)
            throw new AccessScopeInconsistentException();

        var scopeId = scopes[0] == ERoleScope.Branch ? BranchCode?.Value : CompanyId?.Value;
        if (scopeId is null)
            throw new AccessScopeInconsistentException();

        return new AccessScope(scopes[0], scopeId);
    }

    private void EnsureScopes(IReadOnlyCollection<Role> roles, CompanyId? companyId) =>
        EnsureScopes(roles, companyId, BranchCode);

    private static void EnsureScopes(IReadOnlyCollection<Role> roles, CompanyId? companyId, BranchCode? branchCode)
    {
        if (roles.Any(role => role.Scope == ERoleScope.Global))
            return;

        var scopes = roles.Select(role => role.Scope).Distinct().ToList();
        if (scopes.Count > 1)
            throw new RoleScopesMixedException();
        if (scopes.Count == 1 && scopes[0] == ERoleScope.Branch && branchCode is null)
            throw new BranchRequiredForRoleException();
        if (scopes.Count == 1 && scopes[0] == ERoleScope.Company && companyId is null)
            throw new CompanyRequiredForRoleException();
    }

    private void SetNewPassword(PlainPassword newPassword, IPasswordHasher hasher, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(newPassword);
        // The current password and the previous ones in the history (the last 5 together) cannot come back.
        if (hasher.Verify(newPassword.Value, PasswordHash) || _passwordHistory.Any(old => hasher.Verify(newPassword.Value, old)))
            throw new PasswordReusedException();

        RememberCurrentPassword();
        PasswordHash = hasher.Hash(newPassword);
        MustChangePassword = false;
        PasswordChangedAt = now;
        ModifiedAt = now;
        _events.Raise(new PasswordChanged(BusinessId, now));
    }

    private void RememberCurrentPassword()
    {
        _passwordHistory.Insert(0, PasswordHash);
        if (_passwordHistory.Count > PasswordHistorySize - 1)
            _passwordHistory.RemoveRange(PasswordHistorySize - 1, _passwordHistory.Count - (PasswordHistorySize - 1));
    }

    private void ApplyProfile(PanelUserDetails profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        FullName = TextRules.Optional(profile.FullName, FullNameMaxLength, () => new FullNameTooLongException());
        Email = Email.OfOptional(profile.Email);
        UserCode = TextRules.Clean(profile.UserCode) is { } code
            ? UserCodePattern().IsMatch(code) ? code : throw new UserCodeInvalidException()
            : null;
        BranchCode = Domain.PanelUsers.BranchCode.OfOptional(profile.BranchCode);
        BranchName = TextRules.Optional(profile.BranchName, BranchNameMaxLength, () => new BranchNameTooLongException());
    }

    [GeneratedRegex("^[A-Za-z0-9]{3,20}$")]
    private static partial Regex UserCodePattern();
}
