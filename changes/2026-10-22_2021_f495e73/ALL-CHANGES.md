# همهٔ تغییرات بک‌اند — شاخهٔ `fix/open-tasks` (commit `f495e73`، روی v2 `675d8c9`)

همهٔ خط‌های عوض‌شده، حتی فاصله و ویرگول، به‌جز فرانت. پایان خط (CRLF/LF) و BOM هر فایل مثل قبل مانده؛ هیچ تغییر فقط-پایان‌خط ندارد.
همین diff بدون توضیح: `ALL-CHANGES.diff` (با `git apply` قابل اعمال). فایل‌های کامل برای کپی روی پروژه: پوشهٔ `files/` و `Apply.cmd`.

## خلاصه

| فایل | + / − | چه چیزی | چرا |
|---|---|---|---|
| `README.md` | +6 / −0 | توضیح endpointهای کاربر و InternalApi:Key |  |
| `docs/TEAM-LEAD-PLAN.md` | +2 / −1 | R10 انجام شد، R11 (ساخت کاربر) اضافه و انجام شد |  |
| `identityservice/Admin.Api/Controllers/V2/UserManagement/UserManagementController.cs` | +39 / −0 | ۵ endpoint: POST PanelUsers، PUT PanelUsers/{id}، PUT PanelUsers/{id}/Roles، POST ResetPassword، POST RevokeSessions | همه admin.users.write؛ چهار مورد آخر LogoutAffectedPanelUsers(User) ← کاربر خارج می‌شود (معیار دسترسی ۶) |
| `identityservice/Admin.Api/appsettings.json` | +3 / −0 | InternalApi:Key خالی | R10 برنامهٔ تیم: جای کلید برای عملیات؛ خالی = Resolve بسته (رفتار قبلی). مقدار فقط از InternalApi__Key. خط «}» به «},» تغییر کرده چون بخش جدید اضافه شد. |
| `identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/PanelUserHandlers.cs` | +363 / −9 | تعریف/ویرایش کاربر، نقش، بازنشانی رمز، خروج اجباری؛ فهرست و جزئیات با نام، کد، شعبه، شرکت و نقش‌ها | رفع «ساخت کاربر دوم»: Person با موبایل داده‌شده یا شناسهٔ یکتای P+۱۰ رقم (Person.MobileNumber یکتا و NOT NULL)، ایمیل یا <نام‌کاربری>@panel.local (UK_PanelUser_Email). رمز با UserModel.SetPassword (همان هش ورود). قاعدهٔ نقش و دامنه مثل PanelAccessProvider. |
| `identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/RoleGroupHandlers.cs` | +8 / −4 | RoleListItem.AllowedScopeType و CreateRoleCommand.AllowedScopeType (اختیاری) | فرم کاربر از روی دامنهٔ نقش شعبه/شرکت را می‌پرسد؛ قبلاً همهٔ نقش‌ها سراسری دیده می‌شدند و نقش جدید از پنل همیشه سراسری می‌شد |
| `identityservice/src/IdentityService.Domain/Services/UserManagementPanel/IPanelAccessControlRepository.cs` | +36 / −0 | ۱۰ متد جدید Repository | یکتایی نام/کد/ایمیل، نقش‌ها، Person با موبایل، ساخت در یک تراکنش، ویرایش مشخصات، جایگزینی نقش‌ها، رمز |
| `identityservice/src/IdentityService.Infrastructure/Repositories/UserManagementPanel/PanelAccessControlRepository.cs` | +116 / −2 | پیاده‌سازی EF همان متدها + جستجوی کاربر با Person و نقش‌ها | Person + PanelUser + PanelUserRole در یک تراکنش (مثل AddRoleAsync)؛ جستجو روی نام، کد کاربر و شعبه هم |
| `scripts/Test-PanelAccess.ps1` | +40 / −2 | هدر x-api-version: 2 برای Identity + ساخت دو کاربر پشت‌سرهم و ورود هر دو | کنترلرهای Authentication و UserManagement فقط نسخهٔ ۲اند و نسخهٔ پیش‌فرض Admin.Api ۱ است |

## بستن کارهای باز

| مورد | وضعیت |
|---|---|
| ساخت کاربر دوم از پنل خطا می‌داد | **انجام شد** (R11): endpoint ساخت/ویرایش کاربر + Person/ایمیل یکتا |
| R10 جای InternalApi:Key | **انجام شد** |
| R1، R2، R6، R8، R9 | قبلاً در v2 انجام شده بود (بررسی شد) |
| R3 (ActiveToken مشترک با اپ موبایل؟) | باز — سؤال از بانک. کاربران جدید بدون موبایل شناسهٔ P… دارند و خروجشان روی اپ اثری ندارد |
| R4 (شکل پاسخ Resolve/Me) | باز عمداً — قرارداد Facility به آن وابسته است |
| U1–U6، T3، T6 | باز — به بستهٔ OmidBank.Common، Redis و نسخهٔ پشتیبان دیتابیس بانک وابسته‌اند |

## تست

- این محیط به NuGet و SQL Server دسترسی ندارد؛ C# فقط از نظر نحوی با csc بررسی شد (۰ خطای نحوی). بیلد واقعی و اجرا با OmidBank.Common روی سیستم شما.
- `pwsh ./scripts/Test-PanelAccess.ps1 -Password <رمز> -CaptchaBypass <مقدار>`: دو کاربر پشت‌سرهم ساخته می‌شوند و هر دو وارد می‌شوند و فقط شعبهٔ 150002 را می‌بینند.
- فرانت (commit بعدی `129a165`، جدا): vitest ۸۹/۸۹، Playwright ۱۳/۱۳، tsc بدون خطا.

## diff کامل، فایل‌به‌فایل

### `README.md`

```diff
diff --git a/README.md b/README.md
index 3aee5f5..ac2260f 100644
--- a/README.md
+++ b/README.md
@@ -14,6 +14,12 @@
 - **بدون جدول جدید**؛ ۵ ستون: `PanelUser.UserCode/BranchCode/BranchName/CompanyId` و `Role.AllowedScopeType`.
   کلید مجوز در `PanelMenu.ActionName`، ماتریس در `RolePanelMenu`، نقش کاربر در `PanelUserRole`.
 - چک دسترسی: `[RequirePermission("key")]` در پروژهٔ جدید `identityservice/src/IdentityService.Common`.
+- تعریف و ویرایش کاربر پنل (`admin.users.write`، API نسخهٔ ۲ با هدر `x-api-version: 2`):
+  `POST UserManagement/PanelUsers` (نام کاربری، رمز، نام کامل، کد کاربر، شعبه، `roleIds`، `companyId` برای نقش شرکت)،
+  `PUT PanelUsers/{id}` (مشخصات)، `PUT PanelUsers/{id}/Roles`، `POST PanelUsers/{id}/ResetPassword`، `POST PanelUsers/{id}/RevokeSessions`.
+  سه مورد آخر و تغییر مشخصات، کاربر را خارج می‌کنند (معیار دسترسی ۶). بدون موبایل، Person با شناسهٔ یکتای `P` + ۱۰ رقم ساخته می‌شود
+  و بدون ایمیل `<نام‌کاربری>@panel.local` (ستون‌های یکتا؛ قبلاً کاربر دوم خطا می‌داد).
+- `InternalApi:Key` در `Admin.Api/appsettings.json` خالی است (Resolve بسته)؛ مقدار فقط از متغیر محیطی `InternalApi__Key` یا مخزن secret.
 - اجرا روی دیتابیس توسعهٔ Identity به ترتیب:
   `Database/01_panel_access.sql` (ستون‌ها) ← `02_panel_access_seed.sql` (کاتالوگ، ۵ نقش، ماتریس) ← `02b_panel_access_test_users.sql` (کاربران `*.test`، فقط توسعه/تست؛ نه روی دیتابیس بانک) ← `03_panel_access_tests.sql` (۳۱ تست PASS/FAIL، به 02b نیاز دارد).
   برگرداندن همه: `99_panel_access_rollback.sql` (02b، 02 و 01؛ دادهٔ قبلی Base می‌ماند).
```

### `docs/TEAM-LEAD-PLAN.md`

```diff
diff --git a/docs/TEAM-LEAD-PLAN.md b/docs/TEAM-LEAD-PLAN.md
index f524e03..db7c27d 100644
--- a/docs/TEAM-LEAD-PLAN.md
+++ b/docs/TEAM-LEAD-PLAN.md
@@ -38,7 +38,8 @@ Risk: `InitialiseDatabaseAsync` may try EF migrations/seed on the copy -> run it
 | R7 | Every guarded request = Redis read + JWT validate + 3 DB queries; Facility calls Resolve per request | Per-request cache already exists (`HttpContext.Items`); add nothing until load is measured; note for the bank perf test | low | - |
 | R8 | Scope conflict (`types.Count != 1`) or missing branch/company silently returns null -> user sees 401 | Log a warning with user id and reason (house logger) so support can explain the lockout | low | 03 already covers data; check log line |
 | R9 | `Captcha:DevBypass` honoured whenever `ASPNETCORE_ENVIRONMENT=Development` | Make sure the bank test env is not "Development"; add a startup warning log when bypass is configured | medium (security) | grep test-env config; startup log |
-| R10 | `InternalApi:Key` absent from appsettings -> Resolve closed (by design) | Add an empty placeholder key + README line for ops; value only from env/secret store | low | Run-Local smoke "Resolve with shared key" |
+| R10 | **done (fix/open-tasks)**: `InternalApi:Key` absent from appsettings -> Resolve closed (by design) | Add an empty placeholder key + README line for ops; value only from env/secret store | low | Run-Local smoke "Resolve with shared key" |
+| R11 | **done (fix/open-tasks)**: panel users could not be created from the panel; a Person with an empty mobile / empty email made the 2nd user fail on `UX_Person_MobileNumber` / `UK_PanelUser_Email` | `POST/PUT UserManagement/PanelUsers*` (create, profile, roles, reset password, revoke sessions); placeholder mobile `P`+10 digits, email `<user>@panel.local`; password via `UserModel.SetPassword` | medium (needs U2 build) | `Test-PanelAccess.ps1` creates 2 users in a row and logs both in; vitest `users-create.stories` |
 
 ## 3. Release readiness for the bank test environment
 | # | Item | Owner | Depends | Acceptance |
```

### `identityservice/Admin.Api/Controllers/V2/UserManagement/UserManagementController.cs`

```diff
diff --git a/identityservice/Admin.Api/Controllers/V2/UserManagement/UserManagementController.cs b/identityservice/Admin.Api/Controllers/V2/UserManagement/UserManagementController.cs
index dcae5dc..534c1cc 100644
--- a/identityservice/Admin.Api/Controllers/V2/UserManagement/UserManagementController.cs
+++ b/identityservice/Admin.Api/Controllers/V2/UserManagement/UserManagementController.cs
@@ -122,6 +122,45 @@ namespace Admin.Api.Controllers.V2.UserManagement
         public async Task<IActionResult> SetPanelUserActive(int id, [FromQuery] bool isActive, CancellationToken cancellationToken)
             => BaseResult(await _mediator.Send(new SetPanelUserActiveCommand(id, isActive), cancellationToken));
 
+        /// <summary>تعریف کاربر (سند: نکات تکمیلی، جدول ۶.۹). خروجی: شناسهٔ کاربر.</summary>
+        [HttpPost("PanelUsers")]
+        [AuthenticationUserAdminByCookie]
+        [RequirePermission("admin.users.write")]
+        public async Task<IActionResult> CreatePanelUser([FromBody] CreatePanelUserCommand command, CancellationToken cancellationToken)
+            => BaseResult(await _mediator.Send(command, cancellationToken));
+
+        /// <summary>ویرایش مشخصات؛ تغییر شعبه دامنهٔ نقش شعبه را عوض می‌کند ← کاربر خارج می‌شود.</summary>
+        [HttpPut("PanelUsers/{id:int}")]
+        [AuthenticationUserAdminByCookie]
+        [RequirePermission("admin.users.write")]
+        [LogoutAffectedPanelUsers(PanelAccessTarget.User)]
+        public async Task<IActionResult> UpdatePanelUser(int id, [FromBody] UpdatePanelUserCommand command, CancellationToken cancellationToken)
+            => BaseResult(await _mediator.Send(command with { Id = id }, cancellationToken));
+
+        /// <summary>جایگزینی نقش‌های کاربر (و شرکت برای نقش شرکت) ← کاربر خارج می‌شود (معیار دسترسی ۶).</summary>
+        [HttpPut("PanelUsers/{id:int}/Roles")]
+        [AuthenticationUserAdminByCookie]
+        [RequirePermission("admin.users.write")]
+        [LogoutAffectedPanelUsers(PanelAccessTarget.User)]
+        public async Task<IActionResult> UpdatePanelUserRoles(int id, [FromBody] UpdatePanelUserRolesCommand command, CancellationToken cancellationToken)
+            => BaseResult(await _mediator.Send(command with { Id = id }, cancellationToken));
+
+        /// <summary>بازنشانی رمز توسط ادمین ← نشست‌های کاربر بسته می‌شود.</summary>
+        [HttpPost("PanelUsers/{id:int}/ResetPassword")]
+        [AuthenticationUserAdminByCookie]
+        [RequirePermission("admin.users.write")]
+        [LogoutAffectedPanelUsers(PanelAccessTarget.User)]
+        public async Task<IActionResult> ResetPanelUserPassword(int id, [FromBody] ResetPanelUserPasswordCommand command, CancellationToken cancellationToken)
+            => BaseResult(await _mediator.Send(command with { Id = id }, cancellationToken));
+
+        /// <summary>خروج اجباری از همهٔ نشست‌ها (ابطال در LogoutAffectedPanelUsers).</summary>
+        [HttpPost("PanelUsers/{id:int}/RevokeSessions")]
+        [AuthenticationUserAdminByCookie]
+        [RequirePermission("admin.users.write")]
+        [LogoutAffectedPanelUsers(PanelAccessTarget.User)]
+        public async Task<IActionResult> RevokePanelUserSessions(int id, CancellationToken cancellationToken)
+            => BaseResult(await _mediator.Send(new RevokePanelUserSessionsCommand(id), cancellationToken));
+
         // ── ماتریس دسترسی: هر Role/Group به چه دسترسی‌هایی دسترسی دارد ──────────────
         [HttpGet("AccessMatrix")]
         [AuthenticationUserAdminByCookie]
```

### `identityservice/Admin.Api/appsettings.json`

```diff
diff --git a/identityservice/Admin.Api/appsettings.json b/identityservice/Admin.Api/appsettings.json
index cbadd0f..027f8ef 100644
--- a/identityservice/Admin.Api/appsettings.json
+++ b/identityservice/Admin.Api/appsettings.json
@@ -8,5 +8,8 @@
   "AllowedHosts": "*",
   "Captcha": {
     "ExpireSeconds": 120
+  },
+  "InternalApi": {
+    "Key": ""
   }
 }
```

### `identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/PanelUserHandlers.cs`

```diff
diff --git a/identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/PanelUserHandlers.cs b/identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/PanelUserHandlers.cs
index 9d94314..737fda8 100644
--- a/identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/PanelUserHandlers.cs
+++ b/identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/PanelUserHandlers.cs
@@ -1,24 +1,53 @@
+using System.Security.Cryptography;
+using System.Text.RegularExpressions;
+using IdentityService.Domain.Entity;
+using IdentityService.Domain.Models.User;
 using IdentityService.Domain.Services.UserManagementPanel;
 using static OmidBank.Common.Enums;
 
 namespace IdentityService.Application.Handler.Admin.UserManagementPanel;
 
 // ══════════════════════════════════════════════════════════════════════════
-// تب ۴ — «مدیریت کاربران» پنل ادمین.
+// تب ۴ — «مدیریت کاربران» پنل ادمین (فرم «تعریف کاربر» سند، جدول ۶.۹):
+// نام کاربری، رمز، نام و نام خانوادگی، کد کاربر، نام و کد شعبه، نقش.
 //
-// ساخت کاربر پنل عمداً این‌جا نیست: در نسخهٔ فعلی ساخت کاربر با رمز عبور از
-// مسیر موجود Membership انجام می‌شود و تکرارش این‌جا یعنی دو جای متفاوت برای
-// هش‌کردن رمز. این تب فهرست/جزئیات و فعال-غیرفعال‌سازی را پوشش می‌دهد؛
-// نقش‌دهی به کاربر هم از تب مجوزها/گروه‌ها انجام می‌شود (همان جدول واسط).
+// رمز با همان UserModel.SetPassword پروژه هش می‌شود (همان مسیری که SP قدیمی
+// AddPanelUser برای PasswordHash استفاده می‌کرد) تا ورود (Cryptography.Verify) آن را بشناسد.
+//
+// Person: PanelUser.PersonId الزامی و Person.MobileNumber یکتا و NOT NULL است و فرم سند موبایل ندارد.
+// قبلاً اگر Person با موبایل خالی ساخته می‌شد، کاربر دوم روی UX_Person_MobileNumber خطا می‌داد.
+// حالا: اگر موبایل داده شود همان Person (اگر کاربر پنل ندارد) یا Person جدید؛ اگر داده نشود
+// یک شناسهٔ یکتای «P» + ۱۰ رقم (هرگز با موبایل واقعی 09… یکی نمی‌شود). ایمیل هم بین کاربران فعال
+// یکتاست (UK_PanelUser_Email)؛ اگر داده نشود «نام‌کاربری@panel.local».
 // ══════════════════════════════════════════════════════════════════════════
 
+public sealed record PanelUserRoleItem(int RoleId, string PersianTitle, byte AllowedScopeType);
+
 public sealed record PanelUserListItem(
     int Id,
     string UserName,
     string? Email,
     int PersonId,
     bool IsActive,
-    DateTime CreationTime);
+    DateTime CreationTime,
+    string? FullName,
+    string? UserCode,
+    string? BranchCode,
+    string? BranchName,
+    string? CompanyId,
+    List<PanelUserRoleItem> Roles);
+
+internal static class PanelUserMapping
+{
+    public static PanelUserListItem ToItem(PanelUserEntity u) => new(
+        u.Id, u.UserName, u.Email, u.PersonId, u.IsActive, u.CreationTime,
+        u.Person is null ? null : $"{u.Person.FirstName} {u.Person.LastName}".Trim(),
+        u.UserCode, u.BranchCode, u.BranchName, u.CompanyId,
+        u.PanelUserRoles
+            .Where(r => r.Role is not null)
+            .Select(r => new PanelUserRoleItem(r.RoleId, r.Role.PersianTitle, r.Role.AllowedScopeType))
+            .ToList());
+}
 
 // ── گرید ────────────────────────────────────────────────────────────────────
 public sealed class SearchPanelUsersQueryHandler
@@ -35,7 +64,7 @@ public sealed class SearchPanelUsersQueryHandler
 
         var response = MessageResponse.GenerateMessageResponse<PagedResult<PanelUserListItem>>(EResponseStatusCode.DoneSuccessfully);
         response.Data = new PagedResult<PanelUserListItem>(
-            items.Select(u => new PanelUserListItem(u.Id, u.UserName, u.Email, u.PersonId, u.IsActive, u.CreationTime)).ToList(),
+            items.Select(PanelUserMapping.ToItem).ToList(),
             total, query.Page <= 0 ? 1 : query.Page, query.PageSize <= 0 ? 20 : query.PageSize);
         return response;
     }
@@ -53,12 +82,12 @@ public sealed class GetPanelUserQueryHandler : IBaseHandler<GetPanelUserQuery, B
 
     public async Task<BaseMessageResponse<PanelUserListItem>> Handle(GetPanelUserQuery query, CancellationToken cancellationToken)
     {
-        var user = await _repository.GetPanelUserAsync(query.Id, cancellationToken);
+        var user = await _repository.GetPanelUserWithRolesAsync(query.Id, cancellationToken);
         if (user is null)
             return MessageResponse.GenerateMessageResponse<PanelUserListItem>(EResponseStatusCode.NotFound);
 
         var response = MessageResponse.GenerateMessageResponse<PanelUserListItem>(EResponseStatusCode.DoneSuccessfully);
-        response.Data = new PanelUserListItem(user.Id, user.UserName, user.Email, user.PersonId, user.IsActive, user.CreationTime);
+        response.Data = PanelUserMapping.ToItem(user);
         return response;
     }
 }
@@ -85,3 +114,328 @@ public sealed class SetPanelUserActiveCommandHandler : IBaseHandler<SetPanelUser
 }
 
 public sealed record SetPanelUserActiveCommand(int Id, bool IsActive) : BaseCommand<BaseMessageResponse<bool>>;
+
+// ── قواعد مشترک تعریف/ویرایش ────────────────────────────────────────────────
+internal static class PanelUserRules
+{
+    private static readonly Regex UserNamePattern = new("^[A-Za-z0-9._-]{3,50}$", RegexOptions.Compiled);
+    private static readonly Regex UserCodePattern = new("^[A-Za-z0-9]{3,20}$", RegexOptions.Compiled);
+    private static readonly Regex MobilePattern = new("^09[0-9]{9}$", RegexOptions.Compiled);
+    private static readonly Regex EmailPattern = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
+
+    public const string PlaceholderEmailDomain = "@panel.local";
+
+    public static BaseMessageResponse<T> Fail<T>(EResponseStatusCode code, string message)
+    {
+        var response = MessageResponse.GenerateMessageResponse<T>(code);
+        response.Message = message;
+        return response;
+    }
+
+    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
+
+    public static bool ValidUserName(string? v) => v is not null && UserNamePattern.IsMatch(v);
+    public static bool ValidUserCode(string? v) => v is null || UserCodePattern.IsMatch(v);
+    public static bool ValidMobile(string? v) => v is null || MobilePattern.IsMatch(v);
+    public static bool ValidEmail(string? v) => v is null || (v.Length <= 100 && EmailPattern.IsMatch(v));
+
+    /// <summary>حداقل ۸ نویسه، حرف و رقم.</summary>
+    public static bool ValidPassword(string? v) =>
+        v is not null && v.Length is >= 8 and <= 64 && v.Any(char.IsLetter) && v.Any(char.IsDigit);
+
+    public static (string? First, string? Last) SplitName(string? fullName)
+    {
+        var name = Clean(fullName);
+        if (name is null) return (null, null);
+        var parts = name.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
+        return (Truncate(parts[0], 50), parts.Length > 1 ? Truncate(parts[1].Trim(), 50) : null);
+    }
+
+    private static string Truncate(string v, int max) => v.Length <= max ? v : v[..max];
+
+    /// <summary>همان هش ورود پنل (UserModel.SetPassword پروژه).</summary>
+    public static string HashPassword(string password)
+    {
+        var model = new UserModel();
+        model.SetPassword(password);
+        return model.Password;
+    }
+
+    /// <summary>
+    /// نقش‌ها: حداقل یکی، همه موجود، فعال و از نوع «نقش». دامنه مثل PanelAccessProvider:
+    /// اگر نقش سراسری هست کافی است؛ وگرنه همهٔ نقش‌ها یک نوع دامنه و شعبه/شرکت کاربر پر.
+    /// </summary>
+    public static async Task<string?> ValidateRolesAsync(IPanelAccessControlRepository repository, List<int>? roleIds,
+        string? branchCode, string? companyId, CancellationToken cancellationToken)
+    {
+        if (roleIds is null || roleIds.Count == 0) return "نقش کاربر را انتخاب کنید.";
+        var ids = roleIds.Distinct().ToList();
+        var roles = await repository.GetRolesByIdsAsync(ids, cancellationToken);
+        if (roles.Count != ids.Count || roles.Any(r => r.Kind != PanelRoleKind.Role))
+            return "نقش انتخاب‌شده وجود ندارد.";
+        if (roles.Any(r => !r.IsActive))
+            return "نقش انتخاب‌شده غیرفعال است.";
+
+        if (roles.Any(r => r.AllowedScopeType == 0)) return null;
+        var scopes = roles.Select(r => r.AllowedScopeType).Distinct().ToList();
+        if (scopes.Count != 1)
+            return "نقش‌های شعبه و شرکت را نمی‌توان با هم به یک کاربر داد.";
+        if (scopes[0] == 1 && branchCode is null)
+            return "برای نقش شعبه، کد شعبه لازم است.";
+        if (scopes[0] == 2 && companyId is null)
+            return "برای نقش شرکت، شرکت را انتخاب کنید.";
+        return null;
+    }
+
+    /// <summary>شرکت فقط برای نقش شرکت نگه داشته می‌شود؛ وگرنه خالی (دامنهٔ دیگری ندارد).</summary>
+    public static async Task<string?> CompanyForRolesAsync(IPanelAccessControlRepository repository, List<int> roleIds,
+        string? companyId, CancellationToken cancellationToken)
+    {
+        var roles = await repository.GetRolesByIdsAsync(roleIds.Distinct().ToList(), cancellationToken);
+        return roles.Any(r => r.AllowedScopeType == 2) && roles.All(r => r.AllowedScopeType != 0) ? companyId : null;
+    }
+}
+
+// ── تعریف کاربر ─────────────────────────────────────────────────────────────
+public sealed class CreatePanelUserCommandHandler : IBaseHandler<CreatePanelUserCommand, BaseMessageResponse<int>>
+{
+    private readonly IPanelAccessControlRepository _repository;
+
+    public CreatePanelUserCommandHandler(IPanelAccessControlRepository repository) => _repository = repository;
+
+    public async Task<BaseMessageResponse<int>> Handle(CreatePanelUserCommand command, CancellationToken cancellationToken)
+    {
+        var userName = PanelUserRules.Clean(command.UserName);
+        var userCode = PanelUserRules.Clean(command.UserCode);
+        var branchCode = PanelUserRules.Clean(command.BranchCode);
+        var branchName = PanelUserRules.Clean(command.BranchName);
+        var companyId = PanelUserRules.Clean(command.CompanyId);
+        var mobile = PanelUserRules.Clean(command.MobileNumber);
+        var email = PanelUserRules.Clean(command.Email);
+
+        if (!PanelUserRules.ValidUserName(userName))
+            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, "نام کاربری ۳ تا ۵۰ نویسهٔ لاتین، رقم، نقطه، خط تیره یا زیرخط باشد.");
+        if (!PanelUserRules.ValidPassword(command.Password))
+            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, "رمز عبور حداقل ۸ نویسه و شامل حرف و رقم باشد.");
+        if (PanelUserRules.Clean(command.FullName) is null)
+            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, "نام و نام خانوادگی کاربر را وارد کنید.");
+        if (!PanelUserRules.ValidUserCode(userCode))
+            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, "کد کاربر ۳ تا ۲۰ حرف لاتین یا رقم باشد.");
+        if (!PanelUserRules.ValidMobile(mobile))
+            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, "شمارهٔ موبایل باید ۱۱ رقم و با ۰۹ شروع شود.");
+        if (!PanelUserRules.ValidEmail(email))
+            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, "ایمیل معتبر نیست.");
+
+        var roleError = await PanelUserRules.ValidateRolesAsync(_repository, command.RoleIds, branchCode, companyId, cancellationToken);
+        if (roleError is not null)
+            return PanelUserRules.Fail<int>(EResponseStatusCode.WrongParameters, roleError);
+
+        if (await _repository.PanelUserNameExistsAsync(userName!, cancellationToken))
+            return PanelUserRules.Fail<int>(EResponseStatusCode.DuplicateKey, "این نام کاربری قبلاً ثبت شده است.");
+        if (userCode is not null && await _repository.PanelUserCodeExistsAsync(userCode, null, cancellationToken))
+            return PanelUserRules.Fail<int>(EResponseStatusCode.DuplicateKey, "این کد کاربر قبلاً ثبت شده است.");
+
+        email ??= userName + PanelUserRules.PlaceholderEmailDomain;
+        if (await _repository.PanelUserEmailExistsAsync(email, null, cancellationToken))
+            return PanelUserRules.Fail<int>(EResponseStatusCode.DuplicateKey, "این ایمیل برای کاربر فعال دیگری ثبت شده است.");
+
+        var (firstName, lastName) = PanelUserRules.SplitName(command.FullName);
+        var now = DateTime.Now;
+
+        // Person: موجود (با همین موبایل و بدون کاربر پنل) یا جدید
+        PersonEntity? newPerson = null;
+        int? existingPersonId = null;
+        if (mobile is not null)
+        {
+            var person = await _repository.GetPersonByMobileAsync(mobile, cancellationToken);
+            if (person?.PanelUser is not null)
+                return PanelUserRules.Fail<int>(EResponseStatusCode.DuplicateKey, "برای این شمارهٔ موبایل قبلاً کاربر پنل تعریف شده است.");
+            existingPersonId = person?.Id;
+        }
+        else
+        {
+            mobile = await NewPlaceholderMobileAsync(cancellationToken);
+            if (mobile is null)
+                return PanelUserRules.Fail<int>(EResponseStatusCode.InternalServerError, "ساخت شناسهٔ کاربر انجام نشد؛ دوباره تلاش کنید.");
+        }
+
+        if (existingPersonId is null)
+            newPerson = new PersonEntity
+            {
+                FirstName = firstName,
+                LastName = lastName,
+                MobileNumber = mobile,
+                CreationTime = now,
+            };
+
+        var roleIds = command.RoleIds!.Distinct().ToList();
+        var user = new PanelUserEntity
+        {
+            UserName = userName!,
+            PasswordHash = PanelUserRules.HashPassword(command.Password),
+            Email = email,
+            IsActive = true,
+            CreationTime = now,
+            UserCode = userCode,
+            BranchCode = branchCode,
+            BranchName = branchName,
+            CompanyId = await PanelUserRules.CompanyForRolesAsync(_repository, roleIds, companyId, cancellationToken),
+        };
+
+        var response = MessageResponse.GenerateMessageResponse<int>(EResponseStatusCode.DoneSuccessfully);
+        response.Data = await _repository.AddPanelUserAsync(newPerson, existingPersonId, user, roleIds, cancellationToken);
+        return response;
+    }
+
+    /// <summary>«P» + ۱۰ رقم تصادفی (طول ستون ۱۱)؛ با موبایل واقعی (09…) تداخل ندارد.</summary>
+    private async Task<string?> NewPlaceholderMobileAsync(CancellationToken cancellationToken)
+    {
+        for (var attempt = 0; attempt < 5; attempt++)
+        {
+            var candidate = "P" + RandomNumberGenerator.GetInt32(0, 1_000_000_000).ToString("D9") + RandomNumberGenerator.GetInt32(0, 10);
+            if (!await _repository.MobileNumberExistsAsync(candidate, cancellationToken))
+                return candidate;
+        }
+        return null;
+    }
+}
+
+public sealed record CreatePanelUserCommand(
+    string UserName,
+    string Password,
+    string FullName,
+    string? UserCode,
+    string? BranchCode,
+    string? BranchName,
+    string? CompanyId,
+    string? MobileNumber,
+    string? Email,
+    List<int>? RoleIds) : BaseCommand<BaseMessageResponse<int>>;
+
+// ── ویرایش مشخصات ──────────────────────────────────────────────────────────
+public sealed class UpdatePanelUserCommandHandler : IBaseHandler<UpdatePanelUserCommand, BaseMessageResponse<PanelUserListItem>>
+{
+    private readonly IPanelAccessControlRepository _repository;
+
+    public UpdatePanelUserCommandHandler(IPanelAccessControlRepository repository) => _repository = repository;
+
+    public async Task<BaseMessageResponse<PanelUserListItem>> Handle(UpdatePanelUserCommand command, CancellationToken cancellationToken)
+    {
+        var current = await _repository.GetPanelUserWithRolesAsync(command.Id, cancellationToken);
+        if (current is null)
+            return MessageResponse.GenerateMessageResponse<PanelUserListItem>(EResponseStatusCode.NotFound);
+
+        var userCode = PanelUserRules.Clean(command.UserCode);
+        var branchCode = PanelUserRules.Clean(command.BranchCode);
+        var email = PanelUserRules.Clean(command.Email);
+        if (PanelUserRules.Clean(command.FullName) is null)
+            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, "نام و نام خانوادگی کاربر را وارد کنید.");
+        if (!PanelUserRules.ValidUserCode(userCode))
+            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, "کد کاربر ۳ تا ۲۰ حرف لاتین یا رقم باشد.");
+        if (!PanelUserRules.ValidEmail(email))
+            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, "ایمیل معتبر نیست.");
+        if (userCode is not null && await _repository.PanelUserCodeExistsAsync(userCode, command.Id, cancellationToken))
+            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.DuplicateKey, "این کد کاربر قبلاً ثبت شده است.");
+
+        // نقش شعبه بدون کد شعبه دسترسی را می‌بندد (PanelAccessProvider) ← جلوگیری
+        if (branchCode is null && current.PanelUserRoles.Any(r => r.Role is not null && r.Role.AllowedScopeType == 1)
+            && current.PanelUserRoles.All(r => r.Role is null || r.Role.AllowedScopeType != 0))
+            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, "کاربر نقش شعبه دارد؛ کد شعبه لازم است.");
+
+        email ??= current.Email;
+        if (await _repository.PanelUserEmailExistsAsync(email, command.Id, cancellationToken))
+            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.DuplicateKey, "این ایمیل برای کاربر فعال دیگری ثبت شده است.");
+
+        var (firstName, lastName) = PanelUserRules.SplitName(command.FullName);
+        await _repository.UpdatePanelUserProfileAsync(command.Id, firstName, lastName, userCode, branchCode,
+            PanelUserRules.Clean(command.BranchName), email, cancellationToken);
+
+        var response = MessageResponse.GenerateMessageResponse<PanelUserListItem>(EResponseStatusCode.DoneSuccessfully);
+        response.Data = PanelUserMapping.ToItem((await _repository.GetPanelUserWithRolesAsync(command.Id, cancellationToken))!);
+        return response;
+    }
+}
+
+public sealed record UpdatePanelUserCommand(
+    int Id,
+    string FullName,
+    string? UserCode,
+    string? BranchCode,
+    string? BranchName,
+    string? Email) : BaseCommand<BaseMessageResponse<PanelUserListItem>>;
+
+// ── نقش‌های کاربر ───────────────────────────────────────────────────────────
+public sealed class UpdatePanelUserRolesCommandHandler : IBaseHandler<UpdatePanelUserRolesCommand, BaseMessageResponse<PanelUserListItem>>
+{
+    private readonly IPanelAccessControlRepository _repository;
+
+    public UpdatePanelUserRolesCommandHandler(IPanelAccessControlRepository repository) => _repository = repository;
+
+    public async Task<BaseMessageResponse<PanelUserListItem>> Handle(UpdatePanelUserRolesCommand command, CancellationToken cancellationToken)
+    {
+        var current = await _repository.GetPanelUserWithRolesAsync(command.Id, cancellationToken);
+        if (current is null)
+            return MessageResponse.GenerateMessageResponse<PanelUserListItem>(EResponseStatusCode.NotFound);
+
+        var companyId = PanelUserRules.Clean(command.CompanyId);
+        var roleError = await PanelUserRules.ValidateRolesAsync(_repository, command.RoleIds, PanelUserRules.Clean(current.BranchCode),
+            companyId, cancellationToken);
+        if (roleError is not null)
+            return PanelUserRules.Fail<PanelUserListItem>(EResponseStatusCode.WrongParameters, roleError);
+
+        var roleIds = command.RoleIds!.Distinct().ToList();
+        await _repository.ReplacePanelUserRolesAsync(command.Id,
+            roleIds, await PanelUserRules.CompanyForRolesAsync(_repository, roleIds, companyId, cancellationToken), cancellationToken);
+
+        var response = MessageResponse.GenerateMessageResponse<PanelUserListItem>(EResponseStatusCode.DoneSuccessfully);
+        response.Data = PanelUserMapping.ToItem((await _repository.GetPanelUserWithRolesAsync(command.Id, cancellationToken))!);
+        return response;
+    }
+}
+
+public sealed record UpdatePanelUserRolesCommand(int Id, List<int>? RoleIds, string? CompanyId)
+    : BaseCommand<BaseMessageResponse<PanelUserListItem>>;
+
+// ── بازنشانی رمز توسط ادمین ────────────────────────────────────────────────
+public sealed class ResetPanelUserPasswordCommandHandler : IBaseHandler<ResetPanelUserPasswordCommand, BaseMessageResponse<bool>>
+{
+    private readonly IPanelAccessControlRepository _repository;
+
+    public ResetPanelUserPasswordCommandHandler(IPanelAccessControlRepository repository) => _repository = repository;
+
+    public async Task<BaseMessageResponse<bool>> Handle(ResetPanelUserPasswordCommand command, CancellationToken cancellationToken)
+    {
+        if (!PanelUserRules.ValidPassword(command.NewPassword))
+            return PanelUserRules.Fail<bool>(EResponseStatusCode.WrongParameters, "رمز عبور حداقل ۸ نویسه و شامل حرف و رقم باشد.");
+
+        var updated = await _repository.SetPanelUserPasswordAsync(command.Id, PanelUserRules.HashPassword(command.NewPassword), cancellationToken);
+        if (!updated)
+            return MessageResponse.GenerateMessageResponse<bool>(EResponseStatusCode.NotFound);
+
+        var response = MessageResponse.GenerateMessageResponse<bool>(EResponseStatusCode.DoneSuccessfully);
+        response.Data = true;
+        return response;
+    }
+}
+
+public sealed record ResetPanelUserPasswordCommand(int Id, string NewPassword) : BaseCommand<BaseMessageResponse<bool>>;
+
+// ── خروج اجباری: خود ابطال در LogoutAffectedPanelUsers(User) روی endpoint انجام می‌شود ──
+public sealed class RevokePanelUserSessionsCommandHandler : IBaseHandler<RevokePanelUserSessionsCommand, BaseMessageResponse<bool>>
+{
+    private readonly IPanelAccessControlRepository _repository;
+
+    public RevokePanelUserSessionsCommandHandler(IPanelAccessControlRepository repository) => _repository = repository;
+
+    public async Task<BaseMessageResponse<bool>> Handle(RevokePanelUserSessionsCommand command, CancellationToken cancellationToken)
+    {
+        if (await _repository.GetPanelUserAsync(command.Id, cancellationToken) is null)
+            return MessageResponse.GenerateMessageResponse<bool>(EResponseStatusCode.NotFound);
+
+        var response = MessageResponse.GenerateMessageResponse<bool>(EResponseStatusCode.DoneSuccessfully);
+        response.Data = true;
+        return response;
+    }
+}
+
+public sealed record RevokePanelUserSessionsCommand(int Id) : BaseCommand<BaseMessageResponse<bool>>;
```

### `identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/RoleGroupHandlers.cs`

```diff
diff --git a/identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/RoleGroupHandlers.cs b/identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/RoleGroupHandlers.cs
index ec06209..20652dc 100644
--- a/identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/RoleGroupHandlers.cs
+++ b/identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/RoleGroupHandlers.cs
@@ -27,7 +27,8 @@ public sealed record RoleListItem(
     string? Description,
     bool IsActive,
     DateTime? CreatedAtUtc,
-    int? CreatedByPanelUserId);
+    int? CreatedByPanelUserId,
+    byte AllowedScopeType);
 
 public sealed record RoleDetail(
     int Id,
@@ -55,7 +56,7 @@ public sealed class SearchRolesQueryHandler
 
         var response = MessageResponse.GenerateMessageResponse<PagedResult<RoleListItem>>(EResponseStatusCode.DoneSuccessfully);
         response.Data = new PagedResult<RoleListItem>(
-            items.Select(r => new RoleListItem(r.Id, r.Title, r.PersianTitle, r.Description, r.IsActive, r.CreatedAt, r.CreatedByPanelUserId)).ToList(),
+            items.Select(r => new RoleListItem(r.Id, r.Title, r.PersianTitle, r.Description, r.IsActive, r.CreatedAt, r.CreatedByPanelUserId, r.AllowedScopeType)).ToList(),
             total, query.Page <= 0 ? 1 : query.Page, query.PageSize <= 0 ? 20 : query.PageSize);
         return response;
     }
@@ -105,7 +106,7 @@ public sealed class CreateRoleCommandHandler : IBaseHandler<CreateRoleCommand, B
 
     public async Task<BaseMessageResponse<int>> Handle(CreateRoleCommand command, CancellationToken cancellationToken)
     {
-        if (string.IsNullOrWhiteSpace(command.PersianTitle))
+        if (string.IsNullOrWhiteSpace(command.PersianTitle) || command.AllowedScopeType is > 2)
             return MessageResponse.GenerateMessageResponse<int>(EResponseStatusCode.WrongParameters);
 
         // طرح: «نام نقش تکراری است، قبلا با این نام نقشی ایجاد شده است.»
@@ -124,6 +125,8 @@ public sealed class CreateRoleCommandHandler : IBaseHandler<CreateRoleCommand, B
             IsActive = command.IsActive,
             CreatedAt = DateTime.UtcNow,
             CreatedByPanelUserId = ResolvePanelUserId(command.Token),
+            // دامنهٔ دادهٔ نقش: ۰ سراسری، ۱ شعبهٔ کاربر، ۲ شرکت کاربر (CK_Role_AllowedScopeType)
+            AllowedScopeType = command.AllowedScopeType ?? 0,
         };
 
         var response = MessageResponse.GenerateMessageResponse<int>(EResponseStatusCode.DoneSuccessfully);
@@ -154,7 +157,8 @@ public sealed record CreateRoleCommand(
     bool IsActive,
     List<int>? AccessIds,
     List<string>? UserNames,
-    string? Token) : BaseCommand<BaseMessageResponse<int>>;
+    string? Token,
+    byte? AllowedScopeType = null) : BaseCommand<BaseMessageResponse<int>>;
 
 // ── ویرایش ──────────────────────────────────────────────────────────────────
 public sealed class UpdateRoleCommandHandler : IBaseHandler<UpdateRoleCommand, BaseMessageResponse<bool>>
```

### `identityservice/src/IdentityService.Domain/Services/UserManagementPanel/IPanelAccessControlRepository.cs`

```diff
diff --git a/identityservice/src/IdentityService.Domain/Services/UserManagementPanel/IPanelAccessControlRepository.cs b/identityservice/src/IdentityService.Domain/Services/UserManagementPanel/IPanelAccessControlRepository.cs
index 4ecc71f..d42e996 100644
--- a/identityservice/src/IdentityService.Domain/Services/UserManagementPanel/IPanelAccessControlRepository.cs
+++ b/identityservice/src/IdentityService.Domain/Services/UserManagementPanel/IPanelAccessControlRepository.cs
@@ -52,4 +52,40 @@ public interface IPanelAccessControlRepository
     Task<PanelUserEntity?> GetPanelUserAsync(int id, CancellationToken cancellationToken);
 
     Task<bool> SetPanelUserActiveAsync(int id, bool isActive, CancellationToken cancellationToken);
+
+    // ── تب ۴: تعریف و ویرایش کاربر (فرم «تعریف کاربر» سند، جدول ۶.۹) ─────────────
+
+    /// <summary>کاربر همراه Person و نقش‌ها (برای جزئیات و فرم ویرایش).</summary>
+    Task<PanelUserEntity?> GetPanelUserWithRolesAsync(int id, CancellationToken cancellationToken);
+
+    Task<bool> PanelUserNameExistsAsync(string userName, CancellationToken cancellationToken);
+
+    Task<bool> PanelUserCodeExistsAsync(string userCode, int? exceptId, CancellationToken cancellationToken);
+
+    /// <summary>ایندکس UK_PanelUser_Email فقط بین کاربران فعال یکتاست؛ همین قاعده.</summary>
+    Task<bool> PanelUserEmailExistsAsync(string email, int? exceptId, CancellationToken cancellationToken);
+
+    /// <summary>نقش‌ها (Kind = نقش) با این شناسه‌ها؛ برای اعتبارسنجی نقش و دامنه.</summary>
+    Task<List<RoleEntity>> GetRolesByIdsAsync(List<int> roleIds, CancellationToken cancellationToken);
+
+    /// <summary>Person با این موبایل همراه PanelUser آن (اگر دارد).</summary>
+    Task<PersonEntity?> GetPersonByMobileAsync(string mobileNumber, CancellationToken cancellationToken);
+
+    Task<bool> MobileNumberExistsAsync(string mobileNumber, CancellationToken cancellationToken);
+
+    /// <summary>
+    /// ساخت کاربر در یک تراکنش: Person (اگر <paramref name="existingPersonId"/> خالی است) + PanelUser + PanelUserRole.
+    /// خروجی شناسهٔ کاربر.
+    /// </summary>
+    Task<int> AddPanelUserAsync(PersonEntity? newPerson, int? existingPersonId, PanelUserEntity user, List<int> roleIds,
+        CancellationToken cancellationToken);
+
+    /// <summary>ویرایش مشخصات (نام روی Person، بقیه روی PanelUser)؛ کاربر نبود ← false.</summary>
+    Task<bool> UpdatePanelUserProfileAsync(int id, string? firstName, string? lastName, string? userCode, string? branchCode,
+        string? branchName, string email, CancellationToken cancellationToken);
+
+    /// <summary>جایگزینی کامل نقش‌های کاربر و شرکت او (دامنهٔ نقش شرکت)؛ کاربر نبود ← false.</summary>
+    Task<bool> ReplacePanelUserRolesAsync(int id, List<int> roleIds, string? companyId, CancellationToken cancellationToken);
+
+    Task<bool> SetPanelUserPasswordAsync(int id, string passwordHash, CancellationToken cancellationToken);
 }
```

### `identityservice/src/IdentityService.Infrastructure/Repositories/UserManagementPanel/PanelAccessControlRepository.cs`

```diff
diff --git a/identityservice/src/IdentityService.Infrastructure/Repositories/UserManagementPanel/PanelAccessControlRepository.cs b/identityservice/src/IdentityService.Infrastructure/Repositories/UserManagementPanel/PanelAccessControlRepository.cs
index 82d62d8..f40e0c9 100644
--- a/identityservice/src/IdentityService.Infrastructure/Repositories/UserManagementPanel/PanelAccessControlRepository.cs
+++ b/identityservice/src/IdentityService.Infrastructure/Repositories/UserManagementPanel/PanelAccessControlRepository.cs
@@ -188,10 +188,19 @@ public sealed class PanelAccessControlRepository : IPanelAccessControlRepository
     public async Task<(List<PanelUserEntity> Items, int Total)> SearchPanelUsersAsync(
         string? term, int page, int pageSize, CancellationToken cancellationToken)
     {
-        var query = _db.PanelUser.AsNoTracking().AsQueryable();
+        var query = _db.PanelUser.AsNoTracking()
+            .Include(u => u.Person)
+            .Include(u => u.PanelUserRoles).ThenInclude(r => r.Role)
+            .AsQueryable();
 
+        // جستجو: نام کاربری، ایمیل، نام، کد کاربر یا شعبه (placeholder «جستجوی کاربر» فرانت)
         if (!string.IsNullOrWhiteSpace(term))
-            query = query.Where(u => u.UserName.Contains(term) || u.Email.Contains(term));
+            query = query.Where(u => u.UserName.Contains(term) || u.Email.Contains(term)
+                || (u.UserCode != null && u.UserCode.Contains(term))
+                || (u.BranchCode != null && u.BranchCode.Contains(term))
+                || (u.BranchName != null && u.BranchName.Contains(term))
+                || (u.Person.FirstName != null && u.Person.FirstName.Contains(term))
+                || (u.Person.LastName != null && u.Person.LastName.Contains(term)));
 
         var total = await query.CountAsync(cancellationToken);
         var items = await query
@@ -215,4 +224,109 @@ public sealed class PanelAccessControlRepository : IPanelAccessControlRepository
         await _db.SaveChangesAsync(cancellationToken);
         return true;
     }
+
+    // ── تب ۴: تعریف و ویرایش کاربر ───────────────────────────────────────────
+    public Task<PanelUserEntity?> GetPanelUserWithRolesAsync(int id, CancellationToken cancellationToken)
+        => _db.PanelUser.AsNoTracking()
+            .Include(u => u.Person)
+            .Include(u => u.PanelUserRoles).ThenInclude(r => r.Role)
+            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
+
+    public Task<bool> PanelUserNameExistsAsync(string userName, CancellationToken cancellationToken)
+        => _db.PanelUser.AnyAsync(u => u.UserName == userName, cancellationToken);
+
+    public Task<bool> PanelUserCodeExistsAsync(string userCode, int? exceptId, CancellationToken cancellationToken)
+        => _db.PanelUser.AnyAsync(u => u.UserCode == userCode && (exceptId == null || u.Id != exceptId), cancellationToken);
+
+    public Task<bool> PanelUserEmailExistsAsync(string email, int? exceptId, CancellationToken cancellationToken)
+        => _db.PanelUser.AnyAsync(u => u.IsActive && u.Email == email && (exceptId == null || u.Id != exceptId), cancellationToken);
+
+    public Task<List<RoleEntity>> GetRolesByIdsAsync(List<int> roleIds, CancellationToken cancellationToken)
+        => _db.Role.AsNoTracking().Where(r => roleIds.Contains(r.Id)).ToListAsync(cancellationToken);
+
+    public Task<PersonEntity?> GetPersonByMobileAsync(string mobileNumber, CancellationToken cancellationToken)
+        => _db.People.AsNoTracking().Include(p => p.PanelUser)
+            .FirstOrDefaultAsync(p => p.MobileNumber == mobileNumber, cancellationToken);
+
+    public Task<bool> MobileNumberExistsAsync(string mobileNumber, CancellationToken cancellationToken)
+        => _db.People.AnyAsync(p => p.MobileNumber == mobileNumber, cancellationToken);
+
+    public async Task<int> AddPanelUserAsync(PersonEntity? newPerson, int? existingPersonId, PanelUserEntity user, List<int> roleIds,
+        CancellationToken cancellationToken)
+    {
+        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
+
+        if (newPerson is not null)
+        {
+            await _db.People.AddAsync(newPerson, cancellationToken);
+            await _db.SaveChangesAsync(cancellationToken);
+            user.PersonId = newPerson.Id;
+        }
+        else
+        {
+            user.PersonId = existingPersonId ?? throw new ArgumentNullException(nameof(existingPersonId));
+        }
+
+        await _db.PanelUser.AddAsync(user, cancellationToken);
+        await _db.SaveChangesAsync(cancellationToken);
+
+        await _db.PanelUserRole.AddRangeAsync(
+            roleIds.Distinct().Select(roleId => new PanelUserRoleEntity { PanelUserId = user.Id, RoleId = roleId }),
+            cancellationToken);
+        await _db.SaveChangesAsync(cancellationToken);
+
+        await transaction.CommitAsync(cancellationToken);
+        return user.Id;
+    }
+
+    public async Task<bool> UpdatePanelUserProfileAsync(int id, string? firstName, string? lastName, string? userCode, string? branchCode,
+        string? branchName, string email, CancellationToken cancellationToken)
+    {
+        var user = await _db.PanelUser.Include(u => u.Person).FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
+        if (user is null) return false;
+
+        user.UserCode = userCode;
+        user.BranchCode = branchCode;
+        user.BranchName = branchName;
+        user.Email = email;
+        if (user.Person is not null && (firstName is not null || lastName is not null))
+        {
+            user.Person.FirstName = firstName;
+            user.Person.LastName = lastName;
+        }
+
+        await _db.SaveChangesAsync(cancellationToken);
+        return true;
+    }
+
+    public async Task<bool> ReplacePanelUserRolesAsync(int id, List<int> roleIds, string? companyId, CancellationToken cancellationToken)
+    {
+        var user = await _db.PanelUser.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
+        if (user is null) return false;
+
+        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
+
+        user.CompanyId = companyId;
+        var current = await _db.PanelUserRole.Where(x => x.PanelUserId == id).ToListAsync(cancellationToken);
+        _db.PanelUserRole.RemoveRange(current);
+        await _db.SaveChangesAsync(cancellationToken);
+
+        await _db.PanelUserRole.AddRangeAsync(
+            roleIds.Distinct().Select(roleId => new PanelUserRoleEntity { PanelUserId = id, RoleId = roleId }),
+            cancellationToken);
+        await _db.SaveChangesAsync(cancellationToken);
+
+        await transaction.CommitAsync(cancellationToken);
+        return true;
+    }
+
+    public async Task<bool> SetPanelUserPasswordAsync(int id, string passwordHash, CancellationToken cancellationToken)
+    {
+        var user = await _db.PanelUser.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
+        if (user is null) return false;
+
+        user.PasswordHash = passwordHash;
+        await _db.SaveChangesAsync(cancellationToken);
+        return true;
+    }
 }
```

### `scripts/Test-PanelAccess.ps1`

```diff
diff --git a/scripts/Test-PanelAccess.ps1 b/scripts/Test-PanelAccess.ps1
index 9eb4ab2..5458e26 100644
--- a/scripts/Test-PanelAccess.ps1
+++ b/scripts/Test-PanelAccess.ps1
@@ -15,6 +15,9 @@
   Usage:
     pwsh ./scripts/Test-PanelAccess.ps1 -IdentityUrl http://localhost:5005 -FacilityUrl http://localhost:55454 -Password <pwd> -CaptchaBypass <value>
     pwsh ./scripts/Test-PanelAccess.ps1 -FakeTokens -IdentityDb "<connection string>"   (local harness)
+  Also (-Login mode): admin.test creates two panel users one after the other (UserManagement/PanelUsers, the case that
+  used to fail on the second user), then each new user logs in and must see only its branch in Facility.
+  Identity's Authentication and UserManagement controllers are API version 2: requests send header x-api-version: 2.
   Output: table + scripts/out/panel-access-e2e.txt / .json
 #>
 param(
@@ -26,6 +29,7 @@ param(
   [hashtable]$UserIds = @{}
 )
 $ErrorActionPreference = 'Stop'
+$v2 = @{ 'x-api-version' = '2' }   # Admin.Api: Authentication/UserManagement are [ApiVersion("2")], default is 1
 
 function Get-Token([string]$user) {
   if ($FakeTokens) {
@@ -34,9 +38,9 @@ function Get-Token([string]$user) {
     return 'jwt-' + $UserIds[$user]
   }
   if ($user -eq '(none)') { return $null }
-  if ($user -like 'revoked:*') { $t = Get-Token $user.Substring(8); Invoke-WebRequest "$IdentityUrl/Authentication/Logout" -Headers @{ Authorization = "Bearer $t" } -SkipHttpErrorCheck | Out-Null; return $t }
+  if ($user -like 'revoked:*') { $t = Get-Token $user.Substring(8); Invoke-WebRequest "$IdentityUrl/Authentication/Logout" -Headers ($v2 + @{ Authorization = "Bearer $t" }) -SkipHttpErrorCheck | Out-Null; return $t }
   $body = @{ username = $user; password = $Password; captchaToken = [guid]::NewGuid(); captchaValue = $CaptchaBypass } | ConvertTo-Json
-  $r = Invoke-RestMethod "$IdentityUrl/Authentication/Login" -Method Post -ContentType 'application/json' -Body $body -SkipHttpErrorCheck
+  $r = Invoke-RestMethod "$IdentityUrl/Authentication/Login" -Method Post -ContentType 'application/json' -Body $body -Headers $v2 -SkipHttpErrorCheck
   return $r.data.token
 }
 
@@ -87,6 +91,40 @@ $rows = foreach ($c in $cases) {
   $ok = $r.Status -eq $c.E -and -not "$detail".StartsWith('FAIL')
   [pscustomobject]@{ Result = $(if ($ok) { 'PASS' } else { 'FAIL' }); Story = $c.S; User = $c.U; Call = "$($c.M) $($c.P)"; Expected = $c.E; Got = $r.Status; Detail = "$detail" }
 }
+# ── create two panel users in a row (Person.MobileNumber / PanelUser.Email are unique: the 2nd used to fail) ──
+function Identity([string]$token, [string]$method, [string]$path, $body) {
+  $args = @{ Uri = "$IdentityUrl$path"; Method = $method; Headers = ($v2 + @{ Authorization = "Bearer $token" }); SkipHttpErrorCheck = $true }
+  if ($null -ne $body) { $args.Body = ($body | ConvertTo-Json -Depth 5); $args.ContentType = 'application/json; charset=utf-8' }
+  $resp = Invoke-WebRequest @args
+  $json = $null
+  try { $json = $resp.Content | ConvertFrom-Json } catch { }
+  return [pscustomobject]@{ Status = [int]$resp.StatusCode; Json = $json }
+}
+if (-not $FakeTokens) {
+  $adminToken = Get-Token 'admin.test'
+  $roles = Identity $adminToken 'GET' '/UserManagement/Roles?page=1&pageSize=100'
+  $branchRole = @($roles.Json.data.items | Where-Object { $_.title -eq 'branch_user' })[0]
+  $stamp = Get-Date -Format 'HHmmss'
+  foreach ($n in 1, 2) {
+    $name = "e2e$stamp.$n"
+    $pwd = "E2e$($stamp)pass$n"
+    $create = Identity $adminToken 'POST' '/UserManagement/PanelUsers' @{
+      userName = $name; password = $pwd; fullName = "کاربر آزمون $n"; userCode = "E$stamp$n"
+      branchCode = '150002'; branchName = 'شعبه بازار تهران'; roleIds = @($branchRole.id) }
+    $created = $create.Status -eq 200 -and $create.Json.isSuccess -and $create.Json.data -gt 0
+    $rows = @($rows) + [pscustomobject]@{ Result = $(if ($created) { 'PASS' } else { 'FAIL' }); Story = 'R5 create user'; User = 'admin.test'
+      Call = "POST /UserManagement/PanelUsers ($name)"; Expected = 200; Got = $create.Status; Detail = "id=$($create.Json.data) $($create.Json.message)" }
+    if (-not $created) { continue }
+    $login = Invoke-RestMethod "$IdentityUrl/Authentication/Login" -Method Post -ContentType 'application/json' -Headers $v2 -SkipHttpErrorCheck `
+      -Body (@{ username = $name; password = $pwd; captchaToken = [guid]::NewGuid(); captchaValue = $CaptchaBypass } | ConvertTo-Json)
+    $r = Invoke-WebRequest "$FacilityUrl/Companies?pageSize=100" -Headers @{ Authorization = "Bearer $($login.data.token)" } -SkipHttpErrorCheck
+    $b = try { @(($r.Content | ConvertFrom-Json).data.page.items.branchCode | Sort-Object -Unique) -join ',' } catch { '' }
+    $ok = [int]$r.StatusCode -eq 200 -and $b -eq '150002'
+    $rows = @($rows) + [pscustomobject]@{ Result = $(if ($ok) { 'PASS' } else { 'FAIL' }); Story = 'R5 new user logs in'; User = $name
+      Call = 'GET /Companies'; Expected = 200; Got = [int]$r.StatusCode; Detail = "branches=$b" }
+  }
+}
+
 $out = Join-Path $PSScriptRoot 'out'
 New-Item -ItemType Directory -Force $out | Out-Null
 $rows | Format-Table -AutoSize | Out-String -Width 220 | Tee-Object (Join-Path $out 'panel-access-e2e.txt')
```

