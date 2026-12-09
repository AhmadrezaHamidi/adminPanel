using System.Text.RegularExpressions;
using OmidBank.BackOffice.Identity.Core.Domain.Applications;
using OmidBank.BackOffice.Identity.Core.Domain.Applications.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.Common;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Events;
using OmidBank.BackOffice.Identity.Core.Domain.PanelUsers.Exceptions;
using OmidBank.BackOffice.Identity.Core.Domain.Roles;
using OmidBank.Common.Text;

namespace OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

/// <summary>
/// کاربر پنل مدیریت (Aggregate Root). مالک اطلاعات ورود (هش bcrypt و MustChangePassword)، هویت (کد ملی و موبایل که
/// لایه Application پیش از ثبت با شاهکار تطبیق می‌دهد) و عضویت در نقش‌ها و گروه‌ها همراه با قواعد محدوده داده است.
/// نشست‌ها و challengeهای ورود Aggregateهای جدا هستند و با شناسه به کاربر اشاره می‌کنند.
/// <para>
/// قواعد ثابت:
/// <list type="bullet">
/// <item>کاربر با رمز موقت ساخته می‌شود و تا عوض کردن آن <see cref="MustChangePassword"/> است (WSTG-AUTH-03).</item>
/// <item>رمز جدید نباید با رمز فعلی یکی باشد.</item>
/// <item>دست‌کم یک نقش فعال در فرم کاربر؛ عضو شدن در نقش یا گروه غیرفعال ممنوع است.</item>
/// <item>یک نقش سراسری کافی است؛ وگرنه همه نقش‌ها یک محدوده دارند و کاربر کد شعبه یا شناسه شرکت لازم را دارد.
/// این قاعده در تغییر نقش‌ها، عضویت و تغییر پروفایل حفظ می‌شود.</item>
/// <item><see cref="CompanyId"/> فقط تا وقتی کاربر نقش شرکتی (و نه سراسری) دارد نگه داشته می‌شود.</item>
/// </list>
/// </para>
/// </summary>
public partial class PanelUser : AggregateRoot<Guid>, IHasDomainEvents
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

    /// <summary>The <see cref="Application"/> (Id) this user is defined for; <c>null</c> = not set.</summary>
    public Guid? ApplicationId { get; private set; }

    /// <summary>Template: events raised since the last save (see <see cref="IHasDomainEvents"/>).</summary>
    public IReadOnlyList<IDomainEvent> DomainEvents => _events.Items;

    public void ClearDomainEvents() => _events.Clear();

    /// <summary>نام کاربری ورود؛ یکتا بدون حساسیت به حروف.</summary>
    public UserName UserName { get; private set; } = default!;

    /// <summary>نام و نام خانوادگی؛ حداکثر <see cref="FullNameMaxLength"/> کاراکتر.</summary>
    public string? FullName { get; private set; }

    /// <summary>کد ملی؛ همراه با موبایل با شاهکار تطبیق داده می‌شود.</summary>
    public NationalCode NationalCode { get; private set; } = default!;

    /// <summary>اجباری: مرحله دوم ورود کد را به این شماره می‌فرستد (پنتست WSTG-AUTH-06).</summary>
    public Msisdn Mobile { get; private set; } = default!;

    /// <summary>ایمیل اختیاری.</summary>
    public Email? Email { get; private set; }

    /// <summary>کد کاربر؛ ۳ تا ۲۰ حرف لاتین یا رقم.</summary>
    public string? UserCode { get; private set; }

    /// <summary>شعبه‌ای که نقش با محدوده شعبه شرکت‌های آن را می‌بیند.</summary>
    public BranchCode? BranchCode { get; private set; }

    /// <summary>نام شعبه، فقط برای نمایش.</summary>
    public string? BranchName { get; private set; }

    /// <summary>شناسه شرکت در Facility؛ فقط تا وقتی کاربر نقش شرکتی دارد نگه داشته می‌شود.</summary>
    public CompanyId? CompanyId { get; private set; }

    /// <summary>هش bcrypt رمز.</summary>
    public PasswordHash PasswordHash { get; private set; } = default!;

    /// <summary>پنتست WSTG-AUTH-03: بعد از ساخت کاربر یا ریست رمز توسط ادمین، تا کاربر رمز جدید انتخاب نکند هیچ دسترسی‌ای کار نمی‌کند.</summary>
    public bool MustChangePassword { get; private set; }

    /// <summary>آخرین تغییر یا ریست رمز.</summary>
    public DateTime? PasswordChangedAt { get; private set; }

    /// <summary>پایان اعتبار رمز موقت (ریست یا ساخت توسط ادمین)؛ <c>null</c> یعنی انقضا ندارد. با انتخاب رمز جدید پاک می‌شود.</summary>
    public DateTime? TemporaryPasswordExpiresAt { get; private set; }

    /// <summary>آخرین تغییر کد ملی یا موبایل و ادمینی که آن را انجام داد؛ ریست رمز توسط همان ادمین تا <see cref="IdentityChangeResetLock"/> رد می‌شود.</summary>
    public DateTime? IdentityChangedAt { get; private set; }

    public Guid? IdentityChangedBy { get; private set; }

    public static readonly TimeSpan IdentityChangeResetLock = TimeSpan.FromHours(24);

    /// <summary>آخرین ورود کامل (بعد از کد پیامکی).</summary>
    public DateTime? LastLoginAt { get; private set; }

    public EPanelUserStatus Status { get; private set; }

    /// <summary>عضویت‌ها در نقش‌ها و گروه‌ها؛ فقط از متدهای همین کلاس تغییر می‌کند.</summary>
    public IReadOnlyCollection<PanelUserRole> Roles => _roles;

    public bool IsActive => Status == EPanelUserStatus.Active;

    private PanelUser()
    {
    }

    /// <summary>ساخت کاربر توسط ادمین با رمز موقت که کاربر باید در اولین ورود عوض کند. کاربر فعال ساخته می‌شود و نقش‌ها جدا با <see cref="AssignRoles"/> داده می‌شوند.</summary>
    public static PanelUser Register(
        UserName userName,
        NationalCode nationalCode,
        Msisdn mobile,
        PanelUserDetails profile,
        PlainPassword temporaryPassword,
        IPasswordHasher hasher,
        DateTime now,
        TimeSpan? temporaryPasswordLifetime = null)
    {
        ArgumentNullException.ThrowIfNull(userName);
        ArgumentNullException.ThrowIfNull(nationalCode);
        ArgumentNullException.ThrowIfNull(mobile);
        ArgumentNullException.ThrowIfNull(temporaryPassword);
        ArgumentNullException.ThrowIfNull(hasher);
        EnsureNotUserName(temporaryPassword, userName);

        var user = new PanelUser
        {
            UserName = userName,
            NationalCode = nationalCode,
            Mobile = mobile,
            PasswordHash = hasher.Hash(temporaryPassword),
            MustChangePassword = true,
            TemporaryPasswordExpiresAt = now + temporaryPasswordLifetime,
            Status = EPanelUserStatus.Active,
            CreatedAt = now,
            ModifiedAt = now
        };
        user.ApplyProfile(profile);
        return user;
    }

    /// <summary>بازسازی از دیتابیس بدون اعتبارسنجی دوباره. Domain fix 10: <c>internal</c> است تا فقط لایه EF و تست‌ها (InternalsVisibleTo) آن را صدا بزنند و لایه Application نتواند قواعد ساخت را دور بزند.</summary>
    internal static PanelUser Reconstitute(
        Guid id,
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
        Guid? applicationId = null,
        DateTime? temporaryPasswordExpiresAt = null,
        DateTime? identityChangedAt = null,
        Guid? identityChangedBy = null)
    {
        ArgumentNullException.ThrowIfNull(roles);

        var user = new PanelUser
        {
            Id = BusinessIds.Require(id),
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
            TemporaryPasswordExpiresAt = temporaryPasswordExpiresAt,
            IdentityChangedAt = identityChangedAt,
            IdentityChangedBy = identityChangedBy,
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
    /// ویرایش فیلدهای غیرهویتی. Domain fix 2: پروفایل جدید هم باید با نقش‌های کاربر جور باشد؛ کاربری که نقش شعبه‌ای
    /// دارد اینجا کد شعبه‌اش را از دست نمی‌دهد، وگرنه قاعده شکسته تازه هنگام ورود (<see cref="ResolveScope"/>) دیده
    /// می‌شد. <paramref name="currentRoles"/> نقش‌هایی است که کاربر الان دارد؛ فقط نقش‌های فعالی که عضوشان است حساب
    /// می‌شوند (مثل <see cref="ResolveScope"/>، نقش غیرفعال دسترسی نمی‌دهد پس محدوده هم نمی‌خواهد).
    /// </summary>
    public void ChangeProfile(PanelUserDetails profile, IReadOnlyCollection<Role> currentRoles, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(currentRoles);

        var branchCode = Domain.PanelUsers.BranchCode.OfOptional(profile.BranchCode);
        // نقش‌های غیرفعال و عضویت‌های منقضی کنار گذاشته می‌شوند، مثل ResolveScope: دسترسی نمی‌دهند، پس محدوده هم لازم ندارند.
        var activeIds = ActiveRoleIdsAt(now);
        EnsureScopes([.. currentRoles.Where(role => role.Kind == ERoleKind.Role && role.IsActive && activeIds.Contains(role.Id))],
            CompanyId, branchCode);

        ApplyProfile(profile);
        ModifiedAt = now;
    }

    /// <summary>تغییر کد ملی و موبایل؛ لایه Application پیش از صدا زدن، این جفت را با شاهکار تطبیق می‌دهد.</summary>
    public void ChangeIdentity(NationalCode nationalCode, Msisdn mobile, DateTime now, Guid? changedBy = null)
    {
        var oldMobile = Mobile;
        NationalCode = nationalCode ?? throw new ArgumentNullException(nameof(nationalCode));
        Mobile = mobile ?? throw new ArgumentNullException(nameof(mobile));
        IdentityChangedAt = now;
        IdentityChangedBy = changedBy;
        // A temporary password sent to the old mobile is no longer valid for the new owner of the number.
        if (MustChangePassword)
            TemporaryPasswordExpiresAt = now;
        ModifiedAt = now;

        // Only a real change of the number is announced; a change of the national code alone is not.
        if (oldMobile is not null && oldMobile != mobile)
            _events.Raise(new MobileChanged(Id, now, oldMobile.Value));
    }

    /// <summary>تغییر نام کاربری؛ پنتست WSTG-AUTH-08: کاربر seed شده <c>admin</c> بعد از استقرار تغییر نام داده می‌شود.</summary>
    public void Rename(UserName userName, DateTime now)
    {
        UserName = userName ?? throw new ArgumentNullException(nameof(userName));
        ModifiedAt = now;
    }

    /// <summary>
    /// فعال‌سازی. Domain fix 9: فقط وقتی وضعیت واقعاً عوض شد <c>true</c> برمی‌گرداند؛ تکرار همان وضعیت کاری نمی‌کند تا
    /// فراخواننده رویداد امنیتی، بستن نشست‌ها و ModifiedAt را تکرار نکند.
    /// </summary>
    public bool Activate(DateTime now) => MoveTo(EPanelUserStatus.Active, now);

    /// <summary>غیرفعال‌سازی؛ ورود ممنوع می‌شود و لایه Application نشست‌های باز را می‌بندد؛ مثل <see cref="Activate"/>، <c>true</c> فقط وقتی وضعیت واقعاً عوض شد.</summary>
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
            EPanelUserStatus.Inactive => new PanelUserDeactivated(Id, now),
            EPanelUserStatus.Suspended => new PanelUserSuspended(Id, now),
            EPanelUserStatus.Locked => new PanelUserLocked(Id, now),
            _ => null
        };
        if (raised is not null)
            _events.Raise(raised);
        return true;
    }

    // ── credentials ──────────────────────────────────────────────────────────

    /// <summary>کاربر غیرفعال <see cref="PanelUserInactiveException"/> می‌گیرد.</summary>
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

    /// <summary>بررسی رمز وارد‌شده با هش bcrypt ذخیره‌شده.</summary>
    public bool VerifyPassword(string? password, IPasswordHasher hasher) => hasher.Verify(password, PasswordHash);

    /// <summary>«تغییر رمز من»: رمز فعلی لازم است و رمز جدید باید با آن فرق کند. <see cref="MustChangePassword"/> برداشته می‌شود.</summary>
    public void ChangePassword(string? currentPassword, PlainPassword newPassword, IPasswordHasher hasher, DateTime now)
    {
        if (!hasher.Verify(currentPassword, PasswordHash))
            throw new PasswordCurrentWrongException();

        SetNewPassword(newPassword, hasher, now);
    }

    /// <summary>
    /// اولین ورود بعد از تعیین رمز توسط ادمین: مرحله رمزِ ورود، رمز قبلی را بررسی کرده، پس فقط رمز جدید داده می‌شود
    /// (POST Authentication/LoginChangePassword). اگر کاربر رمز موقت نداشته باشد <see cref="PasswordChangeNotRequiredException"/>.
    /// </summary>
    public void ReplaceTemporaryPassword(PlainPassword newPassword, IPasswordHasher hasher, DateTime now)
    {
        if (!MustChangePassword)
            throw new PasswordChangeNotRequiredException();

        SetNewPassword(newPassword, hasher, now);
    }

    /// <summary>ریست رمز توسط ادمین: کاربر باید در ورود بعدی رمز جدید انتخاب کند. بستن نشست‌ها با لایه Application است.</summary>
    public void ResetPassword(PlainPassword temporaryPassword, IPasswordHasher hasher, DateTime now,
        TimeSpan? temporaryPasswordLifetime = null)
    {
        EnsureNotUserName(temporaryPassword, UserName);
        RememberCurrentPassword();
        PasswordHash = hasher.Hash(temporaryPassword);
        MustChangePassword = true;
        TemporaryPasswordExpiresAt = now + temporaryPasswordLifetime;
        PasswordChangedAt = now;
        ModifiedAt = now;
        _events.Raise(new PasswordChanged(Id, now));
    }

    /// <summary>رمز موقت منقضی شده است (ورود با آن رد می‌شود و ادمین باید دوباره ریست کند).</summary>
    public bool IsTemporaryPasswordExpired(DateTime now) =>
        MustChangePassword && TemporaryPasswordExpiresAt is { } expires && expires <= now;

    /// <summary>همان ادمینی که به‌تازگی موبایل/کد ملی را عوض کرده نباید رمز را ریست کند.</summary>
    public bool IdentityChangedRecentlyBy(Guid adminId, DateTime now) =>
        IdentityChangedBy == adminId && IdentityChangedAt is { } at && now - at < IdentityChangeResetLock;

    /// <summary>ثبت زمان ورود کامل؛ از <c>IPanelSessionPolicy.Open</c> صدا زده می‌شود.</summary>
    public void RecordLogin(DateTime now)
    {
        LastLoginAt = now;
        ModifiedAt = now;
    }

    // ── roles and groups ─────────────────────────────────────────────────────

    /// <summary>
    /// فرم کاربر: نقش‌های کاربر را جایگزین می‌کند (گروه‌ها می‌مانند). دست‌کم یک نقش، همه از نوع نقش و فعال؛ یک نقش
    /// سراسری کافی است، وگرنه همه نقش‌ها یک محدوده دارند و کاربر شعبه یا شرکت لازم را دارد.
    /// <see cref="CompanyId"/> فقط برای نقش شرکتیِ غیرسراسری نگه داشته و در غیر این صورت پاک می‌شود.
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
        foreach (var role in roles.DistinctBy(role => role.Id))
            _roles.Add(PanelUserRole.Join(role, now, until));

        CompanyId = roles.Any(role => role.Scope == ERoleScope.Company) && roles.All(role => role.Scope != ERoleScope.Global)
            ? company
            : null;
        ModifiedAt = now;
        _events.Raise(new RolesChanged(Id, now));
    }

    /// <summary>
    /// فرم نقش یا گروه این کاربر را اضافه می‌کند. نقش یا گروه غیرفعال رد می‌شود و نقش باید با محدوده نقش‌های فعلی کاربر
    /// (<paramref name="currentRoles"/>) جور باشد؛ گروه در قاعده محدوده حساب نمی‌شود. <paramref name="until"/> پایان عضویت است
    /// (دسترسی موقت)؛ اگر قبلاً عضو است فقط تاریخ پایان تمدید می‌شود.
    /// </summary>
    public void Join(Role role, IReadOnlyCollection<Role> currentRoles, DateTime now, DateTime? until = null)
    {
        ArgumentNullException.ThrowIfNull(role);
        var existing = _roles.Find(membership => membership.RoleId == role.Id);
        if (existing is not null)
        {
            if (existing.RenewUntil(now, until))
            {
                ModifiedAt = now;
                _events.Raise(new RolesChanged(Id, now));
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
        _events.Raise(new RolesChanged(Id, now));
    }

    /// <summary>خروج از نقش یا گروه؛ اگر عضو نباشد کاری نمی‌کند.</summary>
    public void Leave(Guid roleId, DateTime now)
    {
        if (_roles.RemoveAll(membership => membership.RoleId == roleId) == 0)
            return;

        ModifiedAt = now;
        _events.Raise(new RolesChanged(Id, now));
    }

    /// <summary>Sets the user's application; an inactive application takes no new users.</summary>
    public void AssignApplication(Application application, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(application);
        if (ApplicationId == application.Id)
            return;
        if (!application.IsActive)
            throw new ApplicationInactiveException();

        ApplicationId = application.Id;
        ModifiedAt = now;
    }

    /// <summary>آیا کاربر عضو این نقش یا گروه است.</summary>
    public bool IsMemberOf(Guid roleId) => _roles.Any(membership => membership.RoleId == roleId);

    /// <summary>The roles and groups that give access at <paramref name="now"/> (expired memberships left out).</summary>
    public IReadOnlyList<Guid> ActiveRoleIdsAt(DateTime now) =>
        [.. _roles.Where(membership => membership.IsActiveAt(now)).Select(membership => membership.RoleId)];

    /// <summary>
    /// محدوده داده از نقش‌های فعال کاربر که دسترسی می‌دهند (<paramref name="keyedRoles"/>)؛ نقش‌های قدیمی بدون دسترسی
    /// نادیده گرفته می‌شوند چون محدوده پیش‌فرضشان سراسری است و دسترسی را گسترده می‌کرد. داده ناسازگار (چند محدوده،
    /// یا نبودن کد شعبه/شناسه شرکت) <see cref="AccessScopeInconsistentException"/> می‌دهد و دسترسی بسته می‌شود.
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

    /// <summary>قاعده محدوده با کد شعبه فعلی کاربر.</summary>
    private void EnsureScopes(IReadOnlyCollection<Role> roles, CompanyId? companyId) =>
        EnsureScopes(roles, companyId, BranchCode);

    /// <summary>
    /// قاعده محدوده: اگر نقش سراسری هست، قبول. وگرنه محدوده‌های مختلف <see cref="RoleScopesMixedException"/>؛ محدوده
    /// شعبه بدون کد شعبه و محدوده شرکت بدون شناسه شرکت رد می‌شوند. فهرست خالی هم قبول است (نقشی نیست).
    /// </summary>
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

    /// <summary>رمز جدید نباید همان رمز فعلی باشد؛ بعد از تغییر، <see cref="MustChangePassword"/> برداشته می‌شود.</summary>
    private void SetNewPassword(PlainPassword newPassword, IPasswordHasher hasher, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(newPassword);
        EnsureNotUserName(newPassword, UserName);
        // The current password and the previous ones in the history (the last 5 together) cannot come back.
        if (hasher.Verify(newPassword.Value, PasswordHash) || _passwordHistory.Any(old => hasher.Verify(newPassword.Value, old)))
            throw new PasswordReusedException();

        RememberCurrentPassword();
        PasswordHash = hasher.Hash(newPassword);
        MustChangePassword = false;
        TemporaryPasswordExpiresAt = null;
        PasswordChangedAt = now;
        ModifiedAt = now;
        _events.Raise(new PasswordChanged(Id, now));
    }

    /// <summary>QA AUT-17: a password that contains the user name (any case) is the first thing an attacker tries.</summary>
    private static void EnsureNotUserName(PlainPassword password, UserName userName)
    {
        if (password.Value.Contains(userName.Value, StringComparison.OrdinalIgnoreCase))
            throw new PasswordContainsUserNameException();
    }

    private void RememberCurrentPassword()
    {
        _passwordHistory.Insert(0, PasswordHash);
        if (_passwordHistory.Count > PasswordHistorySize - 1)
            _passwordHistory.RemoveRange(PasswordHistorySize - 1, _passwordHistory.Count - (PasswordHistorySize - 1));
    }

    /// <summary>اعتبارسنجی و اعمال فیلدهای پروفایل؛ متن خالی <c>null</c> می‌شود.</summary>
    private void ApplyProfile(PanelUserDetails profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        FullName = TextRules.Optional(PlainText.Ensure(profile.FullName), FullNameMaxLength, () => new FullNameTooLongException());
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
