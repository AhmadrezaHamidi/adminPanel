using System.Security.Cryptography;
using System.Text.RegularExpressions;
using IdentityService.Application.Services.SecurityEvents;
using IdentityService.Domain.Entity;
using IdentityService.Domain.Entity.UserManagement.SecurityEvents;
using IdentityService.Domain.Models.User;
using IdentityService.Domain.Services.UserManagementPanel;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using OmidBank.Common.Cache;
using OmidBank.Common.InternalThirdParty.ShahkarService;
using OmidBank.Common.InternalThirdParty.ShahkarService.Request;
using static OmidBank.Common.Enums;
using static OmidBank.Common.InternalThirdParty.ShahkarService.ShahkarServiceProvider;

namespace IdentityService.Application.Handler.Admin.UserManagementPanel;

// ══════════════════════════════════════════════════════════════════════════
// تب ۴ — «مدیریت کاربران» پنل ادمین (فرم «تعریف کاربر» سند، جدول ۶.۹):
// نام کاربری، رمز، نام و نام خانوادگی، کد کاربر، نام و کد شعبه، نقش.
//
// رمز با bcrypt هش می‌شود (PanelUserRules.HashPassword، پنتست CRYP-03). هش‌های قدیمی هنوز با
// Cryptography.Verify قبول می‌شوند و بعد از اولین ورود موفق به bcrypt تبدیل می‌شوند (LoginHandler).
//
// Person: PanelUser.PersonId الزامی و Person.MobileNumber یکتا و NOT NULL است و فرم سند موبایل ندارد.
// قبلاً اگر Person با موبایل خالی ساخته می‌شد، کاربر دوم روی UX_Person_MobileNumber خطا می‌داد.
// حالا: اگر موبایل داده شود همان Person (اگر کاربر پنل ندارد) یا Person جدید؛ اگر داده نشود
// یک شناسهٔ یکتای «P» + ۱۰ رقم (هرگز با موبایل واقعی 09… یکی نمی‌شود). ایمیل هم بین کاربران فعال
// یکتاست (UK_PanelUser_Email)؛ اگر داده نشود «نام‌کاربری@panel.local».
// ══════════════════════════════════════════════════════════════════════════

public sealed record PanelUserRoleItem(int RoleId, string PersianTitle, byte AllowedScopeType);

public sealed record PanelUserListItem(
    int Id,
    string UserName,
    string? Email,
    int PersonId,
    bool IsActive,
    DateTime CreationTime,
    string? FullName,
    string? UserCode,
    string? BranchCode,
    string? BranchName,
    string? CompanyId,
    List<PanelUserRoleItem> Roles,
    string? NationalCode = null,
    string? MobileNumber = null);

internal static class PanelUserMapping
{
    public static PanelUserListItem ToItem(PanelUserEntity u) => new(
        u.Id, u.UserName, u.Email, u.PersonId, u.IsActive, u.CreationTime,
        u.Person is null ? null : $"{u.Person.FirstName} {u.Person.LastName}".Trim(),
        u.UserCode, u.BranchCode, u.BranchName, u.CompanyId,
        u.PanelUserRoles
            .Where(r => r.Role is not null)
            .Select(r => new PanelUserRoleItem(r.RoleId, r.Role.PersianTitle, r.Role.AllowedScopeType))
            .ToList(),
        u.Person?.NationalCode,
        u.Person?.MobileNumber is { } m && m.StartsWith("09") ? m : null); // «P…» شناسهٔ جایگزین است، موبایل نیست
}

// ── گرید ────────────────────────────────────────────────────────────────────
public sealed class SearchPanelUsersQueryHandler
    : IBaseHandler<SearchPanelUsersQuery, BaseMessageResponse<PagedResult<PanelUserListItem>>>
{
    private readonly IPanelAccessControlRepository _repository;

    public SearchPanelUsersQueryHandler(IPanelAccessControlRepository repository) => _repository = repository;

    public async Task<BaseMessageResponse<PagedResult<PanelUserListItem>>> Handle(
        SearchPanelUsersQuery query, CancellationToken cancellationToken)
    {
        var (items, total) = await _repository.SearchPanelUsersAsync(query.Term, query.Page, query.PageSize, cancellationToken);

        var response = MessageResponse.GenerateMessageResponse<PagedResult<PanelUserListItem>>(EResponseStatusCode.DoneSuccessfully);
        response.Data = new PagedResult<PanelUserListItem>(
            items.Select(PanelUserMapping.ToItem).ToList(),
            total, query.Page <= 0 ? 1 : query.Page, query.PageSize <= 0 ? 20 : query.PageSize);
        return response;
    }
}

public sealed record SearchPanelUsersQuery(string? Term, int Page = 1, int PageSize = 20)
    : BaseQuery<BaseMessageResponse<PagedResult<PanelUserListItem>>>;

// ── جزئیات ──────────────────────────────────────────────────────────────────
public sealed class GetPanelUserQueryHandler : IBaseHandler<GetPanelUserQuery, BaseMessageResponse<PanelUserListItem>>
{
    private readonly IPanelAccessControlRepository _repository;

    public GetPanelUserQueryHandler(IPanelAccessControlRepository repository) => _repository = repository;

    public async Task<BaseMessageResponse<PanelUserListItem>> Handle(GetPanelUserQuery query, CancellationToken cancellationToken)
    {
        var user = await _repository.GetPanelUserWithRolesAsync(query.Id, cancellationToken);
        if (user is null)
            return MessageResponse.GenerateMessageResponse<PanelUserListItem>(EResponseStatusCode.NotFound);

        var response = MessageResponse.GenerateMessageResponse<PanelUserListItem>(EResponseStatusCode.DoneSuccessfully);
        response.Data = PanelUserMapping.ToItem(user);
        return response;
    }
}

public sealed record GetPanelUserQuery(int Id) : BaseQuery<BaseMessageResponse<PanelUserListItem>>;

// ── فعال / غیرفعال ─────────────────────────────────────────────────────────
public sealed class SetPanelUserActiveCommandHandler : IBaseHandler<SetPanelUserActiveCommand, BaseMessageResponse<bool>>
{
    private readonly IPanelAccessControlRepository _repository;

    private readonly ISecurityEventLogger _securityEvents;

    public SetPanelUserActiveCommandHandler(IPanelAccessControlRepository repository, ISecurityEventLogger securityEvents)
    {
        _repository = repository;
        _securityEvents = securityEvents;
    }

    public async Task<BaseMessageResponse<bool>> Handle(SetPanelUserActiveCommand command, CancellationToken cancellationToken)
    {
        var updated = await _repository.SetPanelUserActiveAsync(command.Id, command.IsActive, cancellationToken);
        if (!updated)
            return MessageResponse.GenerateMessageResponse<bool>(EResponseStatusCode.NotFound);

        await _securityEvents.LogAsync(PanelSecurityEventType.UserStatusChanged, true, command.Id,
            reason: command.IsActive ? "فعال شد" : "غیرفعال شد");

        var response = MessageResponse.GenerateMessageResponse<bool>(EResponseStatusCode.DoneSuccessfully);
        response.Data = true;
        return response;
    }
}

public sealed record SetPanelUserActiveCommand(int Id, bool IsActive) : BaseCommand<BaseMessageResponse<bool>>;

// ── قواعد مشترک تعریف/ویرایش ────────────────────────────────────────────────
internal static class PanelUserRules
{
    private static readonly Regex UserNamePattern = new("^[A-Za-z0-9._-]{3,50}$", RegexOptions.Compiled);
    private static readonly Regex UserCodePattern = new("^[A-Za-z0-9]{3,20}$", RegexOptions.Compiled);
    private static readonly Regex MobilePattern = new("^09[0-9]{9}$", RegexOptions.Compiled);
    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    public const string PlaceholderEmailDomain = "@panel.local";

    public static BaseMessageResponse<T> Fail<T>(EResponseStatusCode code, string message)
    {
        var response = MessageResponse.GenerateMessageResponse<T>(code);
        response.Message = message;
        return response;
    }

    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public static bool ValidUserName(string? v) => v is not null && UserNamePattern.IsMatch(v);

    /// <summary>پنتست WSTG-AUTH-08: نام‌های پیش‌فرض/قابل حدس (admin، root، ...) برای هیچ کاربری مجاز نیست.
    /// مقایسه بدون حروف بزرگ/کوچک و بدون . - _ (پس Admin، ADMIN و super_admin هم رد می‌شوند).</summary>
    private static readonly HashSet<string> ReservedUserNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin", "administrator", "superadmin", "superuser", "root", "sa", "sysadmin", "system",
        "adminpanel", "paneladmin", "webadmin", "test", "user", "guest", "manager", "operator", "support",
    };

    public static bool IsReservedUserName(string? v)
        => v is not null && ReservedUserNames.Contains(v.Replace(".", "").Replace("-", "").Replace("_", ""));

    public const string ReservedUserNameMessage = "این نام کاربری پیش‌فرض و قابل حدس است؛ نام دیگری انتخاب کنید.";

    public static bool ValidUserCode(string? v) => v is null || UserCodePattern.IsMatch(v);
    public static bool ValidMobile(string? v) => v is null || MobilePattern.IsMatch(v);
    public static bool ValidRequiredMobile(string? v) => v is not null && MobilePattern.IsMatch(v);

    /// <summary>کد ملی ۱۰ رقمی با رقم کنترل (همهٔ ارقام یکسان رد می‌شود).</summary>
    public static bool ValidNationalCode(string? v)
    {
        if (v is null || v.Length != 10 || !v.All(char.IsAsciiDigit) || v.Distinct().Count() == 1) return false;
        var sum = 0;
        for (var i = 0; i < 9; i++) sum += (v[i] - '0') * (10 - i);
        var remainder = sum % 11;
        var check = v[9] - '0';
        return remainder < 2 ? check == remainder : check == 11 - remainder;
    }

    public const string NationalCodeMessage = "کد ملی باید ۱۰ رقم و معتبر باشد.";
    public const string RequiredMobileMessage = "شمارهٔ موبایل لازم است و باید ۱۱ رقم و با ۰۹ شروع شود.";

    /// <summary>تطبیق موبایل و کد ملی با شاهکار، مثل ثبت‌نام: null ← InternalServerError، response != 200 ← ShahkarError؛ تطبیق داشت ← null.</summary>
    public static async Task<BaseMessageResponse<T>?> CheckShahkarAsync<T>(ShahkarServiceProvider shahkarServiceProvider,
        string mobileNumber, string nationalCode, CancellationToken cancellationToken)
    {
        var checkIsMached = await shahkarServiceProvider.ValidateIdentityByShahkar(new ShahkarRequestViewModel()
        {
            MobileNumber = mobileNumber,
            NationalId = nationalCode,
        }, cancellationToken);
        if (checkIsMached != null)
        {
            if (checkIsMached.Data.response == 200)
                return null;
            return MessageResponse.GenerateMessageResponse<T>(EResponseStatusCode.ShahkarError);
        }
        return MessageResponse.GenerateMessageResponse<T>(EResponseStatusCode.InternalServerError);
    }
    public static bool ValidEmail(string? v) => v is null || (v.Length <= 100 && EmailPattern.IsMatch(v));

    /// <summary>حداقل ۸ نویسه، حرف و رقم.</summary>
    public static bool ValidPassword(string? v) =>
        v is not null && v.Length is >= 8 and <= 64 && v.Any(char.IsLetter) && v.Any(char.IsDigit);

    public static (string? First, string? Last) SplitName(string? fullName)
    {
        var name = Clean(fullName);
        if (name is null) return (null, null);
        var parts = name.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        return (Truncate(parts[0], 50), parts.Length > 1 ? Truncate(parts[1].Trim(), 50) : null);
    }

    private static string Truncate(string v, int max) => v.Length <= max ? v : v[..max];

    /// <summary>هش رمز پنل با bcrypt (cost 12)؛ پنتست WSTG-CRYP-03. خروجی ۶۰ نویسه است و در ستون PasswordHash (۱۰۰) جا می‌شود.</summary>
    public static string HashPassword(string password) => BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);

    /// <summary>هش bcrypt ($2...) یا هش قدیمی (Cryptography.Verify)، تا کاربر یک بار وارد شود و هشش bcrypt شود.</summary>
    public static bool VerifyPassword(string password, string? hash)
    {
        if (string.IsNullOrEmpty(password)) return false;
        if (string.IsNullOrEmpty(hash))
        {
            BCrypt.Net.BCrypt.Verify(password, DummyHash); // زمان پاسخ برای کاربر ناموجود هم مثل کاربر واقعی باشد
            return false;
        }
        return IsBcrypt(hash) ? BCrypt.Net.BCrypt.Verify(password, hash)
                              : OmidBank.Common.Helper.Hashing.Cryptography.Verify(password, hash);
    }

    public static bool IsBcrypt(string? hash) => hash?.StartsWith("$2") == true;

    private static readonly string DummyHash = BCrypt.Net.BCrypt.HashPassword("dummy-password", workFactor: 12);

    /// <summary>
    /// نقش‌ها: حداقل یکی، همه موجود، فعال و از نوع «نقش». دامنه مثل PanelAccessProvider:
    /// اگر نقش سراسری هست کافی است؛ وگرنه همهٔ نقش‌ها یک نوع دامنه و شعبه/شرکت کاربر پر.
    /// </summary>
    public static async Task<string?> ValidateRolesAsync(IPanelAccessControlRepository repository, List<int>? roleIds,
        string? branchCode, string? companyId, CancellationToken cancellationToken)
    {
        if (roleIds is null || roleIds.Count == 0) return "نقش کاربر را انتخاب کنید.";
        var ids = roleIds.Distinct().ToList();
        var roles = await repository.GetRolesByIdsAsync(ids, cancellationToken);
        if (roles.Count != ids.Count || roles.Any(r => r.Kind != PanelRoleKind.Role))
            return "نقش انتخاب‌شده وجود ندارد.";
        if (roles.Any(r => !r.IsActive))
            return "نقش انتخاب‌شده غیرفعال است.";

        if (roles.Any(r => r.AllowedScopeType == 0)) return null;
        var scopes = roles.Select(r => r.AllowedScopeType).Distinct().ToList();
        if (scopes.Count != 1)
            return "نقش‌های شعبه و شرکت را نمی‌توان با هم به یک کاربر داد.";
        if (scopes[0] == 1 && branchCode is null)
            return "برای نقش شعبه، کد شعبه لازم است.";
        if (scopes[0] == 2 && companyId is null)
            return "برای نقش شرکت، شرکت را انتخاب کنید.";
        return null;
    }

    /// <summary>شرکت فقط برای نقش شرکت نگه داشته می‌شود؛ وگرنه خالی (دامنهٔ دیگری ندارد).</summary>
    public static async Task<string?> CompanyForRolesAsync(IPanelAccessControlRepository repository, List<int> roleIds,
        string? companyId, CancellationToken cancellationToken)
    {
        var roles = await repository.GetRolesByIdsAsync(roleIds.Distinct().ToList(), cancellationToken);
        return roles.Any(r => r.AllowedScopeType == 2) && roles.All(r => r.AllowedScopeType != 0) ? companyId : null;
    }
}

// ── تعریف کاربر ─────────────────────────────────────────────────────────────
public sealed class CreatePanelUserCommandHandler : IBaseHandler<CreatePanelUserCommand, BaseMessageResponse<int>>
{
    private readonly IPanelAccessControlRepository _repository;
    private readonly IConfiguration _configuration;
    private readonly IRedisCacheManager _redisCacheManager;
    private readonly IOptions<ShahkarProviderOptions> _shahkarOptions;
    private readonly HttpClient _httpClient;

    public CreatePanelUserCommandHandler(IPanelAccessControlRepository repository, IConfiguration configuration,
        IRedisCacheManager redisCacheManager, IOptions<ShahkarProviderOptions> shahkarOptions, HttpClient httpClient)
    {
        _repository = repository;
        _configuration = configuration;
        _redisCacheManager = redisCacheManager;
        _shahkarOptions = shahkarOptions;
        _httpClient = httpClient;
    }

    public async Task<BaseMessageResponse<int>> Handle(CreatePanelUserCommand command, CancellationToken cancellationToken)
    {
        var userName = PanelUserRules.Clean(command.UserName);
        var userCode = PanelUserRules.Clean(command.UserCode);
        var branchCode = PanelUserRules.Clean(command.BranchCode);
        var branchName = PanelUserRules.Clean(command.BranchName);
        var companyId = PanelUserRules.Clean(command.CompanyId);
        var mobile = PanelUserRules.Clean(command.MobileNumber);
        var nationalCode = PanelUserRules.Clean(command.NationalCode);
        var email = PanelUserRules.Clean(command.Email);

        if (!PanelUserRules.ValidUserName(userName))
            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, "نام کاربری ۳ تا ۵۰ نویسهٔ لاتین، رقم، نقطه، خط تیره یا زیرخط باشد.");
        if (PanelUserRules.IsReservedUserName(userName))
            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, PanelUserRules.ReservedUserNameMessage);
        if (!PanelUserRules.ValidPassword(command.Password))
            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, "رمز عبور حداقل ۸ نویسه و شامل حرف و رقم باشد.");
        if (PanelUserRules.Clean(command.FullName) is null)
            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, "نام و نام خانوادگی کاربر را وارد کنید.");
        if (!PanelUserRules.ValidUserCode(userCode))
            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, "کد کاربر ۳ تا ۲۰ حرف لاتین یا رقم باشد.");
        if (!PanelUserRules.ValidNationalCode(nationalCode))
            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, PanelUserRules.NationalCodeMessage);
        if (!PanelUserRules.ValidRequiredMobile(mobile))
            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, PanelUserRules.RequiredMobileMessage);
        if (!PanelUserRules.ValidEmail(email))
            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, "ایمیل معتبر نیست.");

        var roleError = await PanelUserRules.ValidateRolesAsync(_repository, command.RoleIds, branchCode, companyId, cancellationToken);
        if (roleError is not null)
            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, roleError);

        if (await _repository.PanelUserNameExistsAsync(userName!, cancellationToken))
            return PanelUserRules.Fail<int>(EResponseStatusCode.DuplicateKey, "این نام کاربری قبلاً ثبت شده است.");
        if (userCode is not null && await _repository.PanelUserCodeExistsAsync(userCode, null, cancellationToken))
            return PanelUserRules.Fail<int>(EResponseStatusCode.DuplicateKey, "این کد کاربر قبلاً ثبت شده است.");

        email ??= userName + PanelUserRules.PlaceholderEmailDomain;
        if (await _repository.PanelUserEmailExistsAsync(email, null, cancellationToken))
            return PanelUserRules.Fail<int>(EResponseStatusCode.DuplicateKey, "این ایمیل برای کاربر فعال دیگری ثبت شده است.");

        var (firstName, lastName) = PanelUserRules.SplitName(command.FullName);
        var now = DateTime.Now;

        // Person: موجود (با همین موبایل و بدون کاربر پنل) یا جدید
        PersonEntity? newPerson = null;
        int? existingPersonId = null;
        if (mobile is not null)
        {
            var person = await _repository.GetPersonByMobileAsync(mobile, cancellationToken);
            if (person?.PanelUser is not null)
                return PanelUserRules.Fail<int>(EResponseStatusCode.DuplicateKey, "برای این شمارهٔ موبایل قبلاً کاربر پنل تعریف شده است.");
            if (person?.NationalCode is { Length: > 0 } personNationalCode && personNationalCode != nationalCode)
                return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, "این شمارهٔ موبایل با کد ملی دیگری ثبت شده است.");
            existingPersonId = person?.Id;
        }
        else
        {
            mobile = await NewPlaceholderMobileAsync(cancellationToken);
            if (mobile is null)
                return PanelUserRules.Fail<int>(EResponseStatusCode.InternalServerError, "ساخت شناسهٔ کاربر انجام نشد؛ دوباره تلاش کنید.");
        }

        var shahkarError = await PanelUserRules.CheckShahkarAsync<int>(new ShahkarServiceProvider(_configuration, _redisCacheManager, _shahkarOptions, _httpClient),
            mobile!, nationalCode!, cancellationToken);
        if (shahkarError is not null)
            return shahkarError;

        if (existingPersonId is null)
            newPerson = new PersonEntity
            {
                FirstName = firstName,
                LastName = lastName,
                NationalCode = nationalCode,
                MobileNumber = mobile,
                CreationTime = now,
            };

        var roleIds = command.RoleIds!.Distinct().ToList();
        var user = new PanelUserEntity
        {
            UserName = userName!,
            PasswordHash = PanelUserRules.HashPassword(command.Password),
            Email = email,
            IsActive = true,
            CreationTime = now,
            UserCode = userCode,
            BranchCode = branchCode,
            BranchName = branchName,
            CompanyId = await PanelUserRules.CompanyForRolesAsync(_repository, roleIds, companyId, cancellationToken),
            MustChangePassword = true, // رمزی که ادمین می‌دهد باید عوض شود
        };

        var response = MessageResponse.GenerateMessageResponse<int>(EResponseStatusCode.DoneSuccessfully);
        response.Data = await _repository.AddPanelUserAsync(newPerson, existingPersonId, user, roleIds, cancellationToken, nationalCode);
        return response;
    }

    /// <summary>«P» + ۱۰ رقم تصادفی (طول ستون ۱۱)؛ با موبایل واقعی (09…) تداخل ندارد.</summary>
    private async Task<string?> NewPlaceholderMobileAsync(CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var candidate = "P" + RandomNumberGenerator.GetInt32(0, 1_000_000_000).ToString("D9") + RandomNumberGenerator.GetInt32(0, 10);
            if (!await _repository.MobileNumberExistsAsync(candidate, cancellationToken))
                return candidate;
        }
        return null;
    }
}

public sealed record CreatePanelUserCommand(
    string UserName,
    string Password,
    string FullName,
    string? UserCode,
    string? BranchCode,
    string? BranchName,
    string? CompanyId,
    string? MobileNumber,
    string? Email,
    List<int>? RoleIds,
    string? NationalCode = null) : BaseCommand<BaseMessageResponse<int>>;

// ── ویرایش مشخصات ──────────────────────────────────────────────────────────
public sealed class UpdatePanelUserCommandHandler : IBaseHandler<UpdatePanelUserCommand, BaseMessageResponse<PanelUserListItem>>
{
    private readonly IPanelAccessControlRepository _repository;
    private readonly IConfiguration _configuration;
    private readonly IRedisCacheManager _redisCacheManager;
    private readonly IOptions<ShahkarProviderOptions> _shahkarOptions;
    private readonly HttpClient _httpClient;

    public UpdatePanelUserCommandHandler(IPanelAccessControlRepository repository, IConfiguration configuration,
        IRedisCacheManager redisCacheManager, IOptions<ShahkarProviderOptions> shahkarOptions, HttpClient httpClient)
    {
        _repository = repository;
        _configuration = configuration;
        _redisCacheManager = redisCacheManager;
        _shahkarOptions = shahkarOptions;
        _httpClient = httpClient;
    }

    public async Task<BaseMessageResponse<PanelUserListItem>> Handle(UpdatePanelUserCommand command, CancellationToken cancellationToken)
    {
        var current = await _repository.GetPanelUserWithRolesAsync(command.Id, cancellationToken);
        if (current is null)
            return MessageResponse.GenerateMessageResponse<PanelUserListItem>(EResponseStatusCode.NotFound);

        var userCode = PanelUserRules.Clean(command.UserCode);
        var branchCode = PanelUserRules.Clean(command.BranchCode);
        var email = PanelUserRules.Clean(command.Email);

        // تغییر نام کاربری (اختیاری؛ پنتست WSTG-AUTH-08: عوض کردن نام پیش‌فرض «admin» بدون SQL دستی)
        var newUserName = PanelUserRules.Clean(command.UserName);
        if (newUserName is not null && newUserName != current.UserName)
        {
            if (!PanelUserRules.ValidUserName(newUserName))
                return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, "نام کاربری ۳ تا ۵۰ نویسهٔ لاتین، رقم، نقطه، خط تیره یا زیرخط باشد.");
            if (PanelUserRules.IsReservedUserName(newUserName))
                return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, PanelUserRules.ReservedUserNameMessage);
            if (await _repository.PanelUserNameExistsAsync(newUserName, cancellationToken))
                return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.DuplicateKey, "این نام کاربری قبلاً ثبت شده است.");
        }
        else newUserName = null;

        if (PanelUserRules.Clean(command.FullName) is null)
            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, "نام و نام خانوادگی کاربر را وارد کنید.");
        if (!PanelUserRules.ValidUserCode(userCode))
            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, "کد کاربر ۳ تا ۲۰ حرف لاتین یا رقم باشد.");
        if (!PanelUserRules.ValidEmail(email))
            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, "ایمیل معتبر نیست.");
        if (userCode is not null && await _repository.PanelUserCodeExistsAsync(userCode, command.Id, cancellationToken))
            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.DuplicateKey, "این کد کاربر قبلاً ثبت شده است.");

        // نقش شعبه بدون کد شعبه دسترسی را می‌بندد (PanelAccessProvider) ← جلوگیری
        if (branchCode is null && current.PanelUserRoles.Any(r => r.Role is not null && r.Role.AllowedScopeType == 1)
            && current.PanelUserRoles.All(r => r.Role is null || r.Role.AllowedScopeType != 0))
            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, "کاربر نقش شعبه دارد؛ کد شعبه لازم است.");

        email ??= current.Email;
        if (await _repository.PanelUserEmailExistsAsync(email, command.Id, cancellationToken))
            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.DuplicateKey, "این ایمیل برای کاربر فعال دیگری ثبت شده است.");

        // کد ملی و موبایل: الزامی؛ شاهکار فقط وقتی یکی از این دو عوض شده باشد
        var nationalCode = PanelUserRules.Clean(command.NationalCode);
        var mobile = PanelUserRules.Clean(command.MobileNumber);
        if (!PanelUserRules.ValidNationalCode(nationalCode))
            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, PanelUserRules.NationalCodeMessage);
        if (!PanelUserRules.ValidRequiredMobile(mobile))
            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, PanelUserRules.RequiredMobileMessage);
        var mobileChanged = mobile != current.Person?.MobileNumber;
        if (mobileChanged && await _repository.MobileNumberExistsAsync(mobile!, cancellationToken))
            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.DuplicateKey, "این شمارهٔ موبایل برای شخص دیگری ثبت شده است.");
        if (mobileChanged || nationalCode != current.Person?.NationalCode)
        {
            var shahkarError = await PanelUserRules.CheckShahkarAsync<PanelUserListItem>(new ShahkarServiceProvider(_configuration, _redisCacheManager, _shahkarOptions, _httpClient),
                mobile!, nationalCode!, cancellationToken);
            if (shahkarError is not null)
                return shahkarError;
        }

        var (firstName, lastName) = PanelUserRules.SplitName(command.FullName);
        await _repository.UpdatePanelUserProfileAsync(command.Id, firstName, lastName, userCode, branchCode,
            PanelUserRules.Clean(command.BranchName), email, newUserName, cancellationToken, nationalCode, mobile);

        var response = MessageResponse.GenerateMessageResponse<PanelUserListItem>(EResponseStatusCode.DoneSuccessfully);
        response.Data = PanelUserMapping.ToItem((await _repository.GetPanelUserWithRolesAsync(command.Id, cancellationToken))!);
        return response;
    }
}

public sealed record UpdatePanelUserCommand(
    int Id,
    string FullName,
    string? UserCode,
    string? BranchCode,
    string? BranchName,
    string? Email,
    string? UserName = null,
    string? NationalCode = null,
    string? MobileNumber = null) : BaseCommand<BaseMessageResponse<PanelUserListItem>>;

// ── نقش‌های کاربر ───────────────────────────────────────────────────────────
public sealed class UpdatePanelUserRolesCommandHandler : IBaseHandler<UpdatePanelUserRolesCommand, BaseMessageResponse<PanelUserListItem>>
{
    private readonly IPanelAccessControlRepository _repository;

    public UpdatePanelUserRolesCommandHandler(IPanelAccessControlRepository repository) => _repository = repository;

    public async Task<BaseMessageResponse<PanelUserListItem>> Handle(UpdatePanelUserRolesCommand command, CancellationToken cancellationToken)
    {
        var current = await _repository.GetPanelUserWithRolesAsync(command.Id, cancellationToken);
        if (current is null)
            return MessageResponse.GenerateMessageResponse<PanelUserListItem>(EResponseStatusCode.NotFound);

        var companyId = PanelUserRules.Clean(command.CompanyId);
        var roleError = await PanelUserRules.ValidateRolesAsync(_repository, command.RoleIds, PanelUserRules.Clean(current.BranchCode),
            companyId, cancellationToken);
        if (roleError is not null)
            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, roleError);

        var roleIds = command.RoleIds!.Distinct().ToList();
        await _repository.ReplacePanelUserRolesAsync(command.Id,
            roleIds, await PanelUserRules.CompanyForRolesAsync(_repository, roleIds, companyId, cancellationToken), cancellationToken);

        var response = MessageResponse.GenerateMessageResponse<PanelUserListItem>(EResponseStatusCode.DoneSuccessfully);
        response.Data = PanelUserMapping.ToItem((await _repository.GetPanelUserWithRolesAsync(command.Id, cancellationToken))!);
        return response;
    }
}

public sealed record UpdatePanelUserRolesCommand(int Id, List<int>? RoleIds, string? CompanyId)
    : BaseCommand<BaseMessageResponse<PanelUserListItem>>;

// ── بازنشانی رمز توسط ادمین ────────────────────────────────────────────────
public sealed class ResetPanelUserPasswordCommandHandler : IBaseHandler<ResetPanelUserPasswordCommand, BaseMessageResponse<bool>>
{
    private readonly IPanelAccessControlRepository _repository;

    private readonly ISecurityEventLogger _securityEvents;

    public ResetPanelUserPasswordCommandHandler(IPanelAccessControlRepository repository, ISecurityEventLogger securityEvents)
    {
        _repository = repository;
        _securityEvents = securityEvents;
    }

    public async Task<BaseMessageResponse<bool>> Handle(ResetPanelUserPasswordCommand command, CancellationToken cancellationToken)
    {
        if (!PanelUserRules.ValidPassword(command.NewPassword))
        {
            await _securityEvents.LogAsync(PanelSecurityEventType.PasswordReset, false, command.Id, reason: "رمز جدید ضعیف");
            return PanelUserRules.Fail<bool>(EResponseStatusCode.WrongParameters, "رمز عبور حداقل ۸ نویسه و شامل حرف و رقم باشد.");
        }

        var updated = await _repository.SetPanelUserPasswordAsync(command.Id, PanelUserRules.HashPassword(command.NewPassword), true, cancellationToken);
        if (!updated)
            return MessageResponse.GenerateMessageResponse<bool>(EResponseStatusCode.NotFound);

        // LOG-04: رمز جدید لاگ نمی‌شود
        await _securityEvents.LogAsync(PanelSecurityEventType.PasswordReset, true, command.Id, reason: "بازنشانی رمز توسط ادمین");

        var response = MessageResponse.GenerateMessageResponse<bool>(EResponseStatusCode.DoneSuccessfully);
        response.Data = true;
        return response;
    }
}

public sealed record ResetPanelUserPasswordCommand(int Id, string NewPassword) : BaseCommand<BaseMessageResponse<bool>>;

// ── خروج اجباری: خود ابطال در LogoutAffectedPanelUsers(User) روی endpoint انجام می‌شود ──
public sealed class RevokePanelUserSessionsCommandHandler : IBaseHandler<RevokePanelUserSessionsCommand, BaseMessageResponse<bool>>
{
    private readonly IPanelAccessControlRepository _repository;

    private readonly ISecurityEventLogger _securityEvents;

    public RevokePanelUserSessionsCommandHandler(IPanelAccessControlRepository repository, ISecurityEventLogger securityEvents)
    {
        _repository = repository;
        _securityEvents = securityEvents;
    }

    public async Task<BaseMessageResponse<bool>> Handle(RevokePanelUserSessionsCommand command, CancellationToken cancellationToken)
    {
        if (await _repository.GetPanelUserAsync(command.Id, cancellationToken) is null)
            return MessageResponse.GenerateMessageResponse<bool>(EResponseStatusCode.NotFound);

        await _securityEvents.LogAsync(PanelSecurityEventType.SessionRevoked, true, command.Id, reason: "خروج اجباری توسط ادمین");

        var response = MessageResponse.GenerateMessageResponse<bool>(EResponseStatusCode.DoneSuccessfully);
        response.Data = true;
        return response;
    }
}

public sealed record RevokePanelUserSessionsCommand(int Id) : BaseCommand<BaseMessageResponse<bool>>;
