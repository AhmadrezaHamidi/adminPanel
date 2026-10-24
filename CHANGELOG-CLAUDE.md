# CHANGELOG-CLAUDE

هر تغییری که Claude اینجا انجام می‌دهد: چه چیزی، چرا، کجا.

> **Branch v3 was pushed in two steps: commit b05cdae = Facility backend + this file; the second commit = everything else (frontend, Identity, scripts, local OmidBank.Common stub, PLANNER).**
> Identity (`Admin.Api`) could not be compiled on this machine (private package, masked files); only `IdentityService.Common` was built.
## 2026-10-24 — حذف سه برنچ merge‌شده از origin
- **چه:** `git push origin --delete` برای سه برنچ.
- **چرا:** هر سه کامل داخل `feature/v2-combined` merge شده‌اند (آن برنچ نزدیک‌ترین به v2 است: ۰ کامیت عقب، ۱۸ جلو).
- **کجا:** ریموت `https://github.com/AhmadrezaHamidi/adminPanel.git`
- **برگرداندن (اگر لازم شد):** `git push origin <SHA>:refs/heads/<name>`

| برنچ | آخرین SHA |
|---|---|
| feat/v2-domain-events | cce4cbb61f054fe24d9a0a1e7a7af301aeccb193 |
| fix/open-tasks | a39b3213c89725e390b3bb485a3e4c1bde87ec9a |
| feature/facility-identity-structure | 656186285e0756a40d9e5d86c5f5418e0d6a3b32 |

- **نگه داشته شد:** `feat/frontend-forms-states` (فقط یک کامیتش با cherry-pick و حل تداخل در `UsersPage.tsx` به v2-combined آمده، نه merge کامل).
- **برنچ محلی:** `feat/v2-domain-events` هنوز در worktree `Desktop\Projects\adminPanel-v2-events` هست؛ دست نخورد.

## 2026-10-24 — حذف برنچ docs/identity-performance-review از origin
- **چه:** `git push origin --delete docs/identity-performance-review`
- **چرا:** صفر کامیت اختصاصی نسبت به `origin/main`؛ کارش کامل در main است.
- **کجا:** ریموت `https://github.com/AhmadrezaHamidi/adminPanel.git`
- **برگرداندن:** `git push origin b7fc049d09b569cbdce44aed55a09bf2ac1b01a8:refs/heads/docs/identity-performance-review`
- **توجه:** برنچ محلی هنوز در `Desktop\Projects\adminPanel` checkout است و دست نخورد.

## 2026-10-24 — شاخهٔ v3 (از feature/v2-combined، پوشهٔ C:\Users\ASUS\Projects\adminPanel-v3)
برنچ محلی قدیمی `v3` (بدون کامیت، روی 675d8c9) به `v3-old` تغییر نام داد تا v3 برای این کار آزاد شود.

### ۱. حذف `[AuthenticationUserAdminByCookie]` از Identity
- **کلاس‌ها:** `UserManagementController` (۱۶ اکشن)، `AuthenticationApi.LogOut`، `CustomerManagementController` (۴ خط کامنت)، `AuthenticationUserAdminByCookieAttribute` (فایل حذف شد).
- **تغییر:** از ۱۶ اکشن UserManagement خط `[AuthenticationUserAdminByCookie]` برداشته شد؛ `[RequirePermission("admin.*")]` همان اکشن‌ها می‌ماند. روی `Logout` به‌جایش `[RequirePermission]` (فقط نشست معتبر) آمد. کامنت‌های `PanelAccessProvider` و `docs/ARCHITECTURE.md` اصلاح شد.
- **دلیل:** این attribute فقط وجود توکن در Redis را می‌دید (بقیه‌اش کامنت بود)، و `[RequirePermission]` همین را (Redis + JWT + دسترسی) از قبل چک می‌کند؛ پس دوبار چک می‌شد.
- **محل:** `identityservice/Admin.Api/Controllers/V2/{UserManagement,Membership,CustomerManagement}`، `identityservice/Admin.Api/Presentation/`، `identityservice/Admin.Api/Authorization/PanelAccessProvider.cs`، `identityservice/docs/ARCHITECTURE.md`.
- ⚠ `Admin.Api` روی این سیستم build نمی‌شود (فایل‌های ماسک‌شده مثل `UserModel.cs`)؛ این حذف‌ها کامپایل‌نشده‌اند. پروژهٔ `IdentityService.Common` build شد.

### ۲. `RequirePermission` در Identity مثل Facility شد
- **کلاس:** `IdentityService.Common.Authorization.RequirePermissionAttribute`
- **تغییر:** سازنده از `(string key)` به `(params string[] anyOfKeys)`؛ ویژگی `Key` شد `AnyOfKeys`؛ شرط 403: `AnyOfKeys.Count > 0 && !AnyOfKeys.Any(access.Has)`.
- **دلیل:** Facility همین امضا را دارد (یکی از چند کلید / بدون کلید = فقط نشست). Logout بدون کلید به همین نیاز داشت. کدهای قبلی با یک کلید بدون تغییر کار می‌کنند.
- **محل:** `identityservice/src/IdentityService.Common/Authorization/RequirePermissionAttribute.cs`

### ۳. کش Resolve در Facility: ۵ ثانیه ← ۳۰ ثانیه، قابل تنظیم
- **کلاس:** `FacilityManagement.Services.Services.IdentityAuthorizationService`
- **تغییر:** ثابت `CacheDuration` (۵ ثانیه) حذف؛ `DefaultCacheSeconds = 30` و خواندن `Identity:AccessCacheSeconds` از تنظیمات؛ کلید در `appsettings.json` با مقدار ۳۰.
- **دلیل:** هر درخواست کاربر به Identity Resolve می‌زد. ⚠ تغییر دسترسی/خروج کاربر تا ۳۰ ثانیه دیر در Facility اثر می‌کند (معیار ۶ «خروج فوری»).
- **محل:** `facilitymanagement/src/FacilityManagement.Services/Services/IdentityAuthorizationService.cs`، `facilitymanagement/Admin.Api/appsettings.json`
- نسخهٔ ناقص همین تغییر در پوشهٔ adminPanel-v2 برگردانده شد (فقط همین دو فایل).

### ۴. stub محلی OmidBank.Common برای VS Code و build (فقط توسعهٔ محلی، هرگز منتشر نشود)
- **تغییر:** `Build-LocalPackage.ps1` پارامتر `-Version` گرفت؛ به `MessageResponse` در stub overload `GenerateMessageResponse<T>(int, T, string)` اضافه شد (Facility آن را صدا می‌زند). پکیج `14.7.4.8` در `%USERPROFILE%\.nuget\local-omidbank` ساخته شد.
- **دلیل:** نسخهٔ واقعی `14.7.4.8` فقط روی فید خصوصی بانک است و فیدها (`nuget.abromid.ir`، `nexus-ahmad-dev.ir`) از این سیستم در دسترس نیستند ← restore و VS Code ارور می‌دادند.
- **محل:** `tools/OmidBank.Common.Local/`
- **استفاده:** `dotnet restore facilitymanagement\FacilityManagement.sln --configfile tools\OmidBank.Common.Local\NuGet.Local.config`
- ⚠ پکیج stub در کش `%USERPROFILE%\.nuget\packages\omidbank.common\14.7.4.8` می‌نشیند؛ موقع استفاده از پکیج واقعی آن پوشه را پاک کنید.

### نتیجهٔ تست‌ها (روی v3)
- Facility build: ۰ خطا. تست‌ها: ۸۷ پاس، ۱۶ فیل، ۱ skip — **همان عدد قبل از تغییرات من**؛ فیل‌ها قدیمی‌اند (SQLite از APPLY پشتیبانی نمی‌کند، ER-doc و migration-script).
- فرانت: `tsc` تمیز، vitest ۹۷/۹۷.
- تست زنده (Facility روی SQLite + Identity جعلی): بدون کوکی ۴۰۱، توکن اشتباه ۴۰۱، admin ۲۰۰، کاربر بدون کلید ۴۰۳، Bearer هم ۲۰۰؛ ۲۰ درخواست پشت‌سرهم فقط چند Resolve.

### 5. Scripts (new files)
- `scripts/Test-BearerLogin.ps1`: logs in several users, takes the JWT from the login response, calls Facility with `Authorization: Bearer <JWT>` only, checks 401/200/403, and checks that a cookie with a valid token is NOT accepted. Real mode (`-Password`, `-CaptchaBypass`) or `-Fake`.
- `scripts/dev-fake-identity.js`: DEV-ONLY fake Identity (captcha, login returning the JWT, `Panel/Me`, logout, `Internal/Authorization/Resolve`) so the frontend and Facility can run without the real Identity.
- Result (Facility on SQL Server + fake Identity): 18/18 PASS; frontend login as admin in the browser shows the 11 companies of `FacilityPanel_Test`.
### 6. JWT only (Bearer header), no cookie
- **Facility:** `IdentityAuthorizationService.ReadToken` reads only `Authorization: Bearer <JWT>`; the cookie constant `TokenCookie` and the `FacilityPanel:TokenCookieName` setting are removed; Swagger no longer offers the cookie scheme. Test `Token_is_read_only_from_the_bearer_header_never_from_a_cookie`.
- **Frontend:** `frontend/src/api/HttpPanelApi.ts` keeps the login token in `sessionStorage` (`panel.token`), sends it as `Authorization: Bearer`, uses `credentials: 'omit'`, clears it on logout and on any 401. 3 new tests in `HttpPanelApi.test.ts`.
- **Why:** decision of the user: no cookie, JWT in the header. Identity's own `PanelAccessProvider` still accepts both (not changed).
- ⚠ The token is readable by JavaScript now (an HttpOnly cookie was not); keep CSP strict.

### 7. SQLite removed, SQL Server only
- **Production:** package `Microsoft.EntityFrameworkCore.Sqlite`, the `FacilityPanel:Provider=Sqlite` branch in `DependencyInjectionExtension`, the `IsSqlite()` branch in `FacilityDBContextInitialiser`, the SQLite settings in both `appsettings.Development.json` (now `Server=.\SQLEXPRESS;Database=FacilityPanel_Test`), comments and README lines.
- **Tests:** `FacilityTestHost`, `HttpPipelineTests`, `PanelAccessE2ETests` use a temporary SQL Server database per test class (`TestSql`, default `.\SQLEXPRESS`, override with `FACILITY_TEST_SQLSERVER`), created with the production migrations and deleted at the end; command timeout 180 s.
- **Why:** SQLite could not run the production query `LoanItemsAsync` (APPLY) so 13 tests failed only because of the test database.

### 8. Test fixes and regenerated files
- `HttpPipelineTests`: `BasicInfo/{id}/Plans` returns `{ maxPlansPerCompany, plans }`, the test now reads `plans`.
- `PanelAccessE2ETests.Digital_branch_cannot_write`: sends multipart (the endpoint is `[Consumes("multipart/form-data")]`), so the 403 is reached instead of 415.
- Regenerated: `facilitymanagement/docs/Facility-ER.md|html` (`dotnet run --project tools\FacilityErDoc`) and `facilitymanagement/Database/facility_panel_migrations.sql` (`UPDATE_SQL=1`), which were stale.

### Final results on v3
- Facility: 115 tests (with the 10 mock Identity tests), 114 passed, 1 skipped (`MinioStorageTests`, needs `FACILITY_TEST_S3`), 0 failed. `Test-FacilityMock.ps1`: 193/193 on database `FacilityPanel_Dev` (10 companies, 58 people, 41 loans). The run takes 1.5 to 6.5 minutes on this machine because SQL Express is slow (one real database per test host).
- Frontend: `tsc` clean, vitest 100/100.

### 9. Mock Identity inside Facility (Development only) and the dev scripts
- **What:** with `Identity:Mock = true` (set in `Admin.Api/appsettings.Development.json`; ignored in Production) Facility answers the Identity calls itself:
  `GET Authentication/Generate`, `POST Authentication/Login` (the JWT is in the response body), `GET Authentication/Logout`, `GET Panel/Me`, `GET DevIdentity/Users`.
  `[RequirePermission]` does not change: `DevIdentityProvider` replaces `IdentityAuthorizationService` as `IPanelAccessProvider`; it checks the HS256 JWT (signature, expiry) by itself and reads only `Authorization: Bearer`.
- **Users and company numbers come from the panel data, not from Identity:** `DevUserCatalog` builds the users from `panel.Companies`:
  `admin`, `digital` (global), `branch.<branch code>` (branch scope), `manager.<company id>` and `hr.<company id>` (company scope), plus the short names of the login page (`branch`, `branch2`, `manager`, `manager3`, `hr.alfa`) found by company name. Password = user name. Roles and keys: `DevRoles` (same matrix as `FacilityTestHost.RoleKeys`).
- **Files:** `facilitymanagement/Admin.Api/DevIdentity/` (`DevJwt`, `DevRoles`, `DevUserCatalog`, `DevIdentityProvider`, `DevIdentityEndpoints`), `Program.cs` (registration and `MapDevIdentity`), tests `DevIdentityTests.cs` (10 tests: JWT, users from the data, full HTTP flow on SQL Server).
- **Scripts (English, ASCII):** `scripts/Run-FacilityDev.ps1` (SQL database + Facility + data + frontend + tests, `-Stop` to stop), `scripts/Seed-FacilityData.ps1` (runs `02_test_data.sql` and `03_more_test_data.sql`), `scripts/Test-FacilityMock.ps1` (every user logs in and calls Facility with Bearer).
- **Why:** to run and test the whole panel without the real Identity, with the company numbers and branches of the panel's own data.
- **Layering:** the Facility solution already has the same layers as IdentityService (Api, Application, Common, Contracts, Domain, Infrastructure, IoC, Services) and the same Command/Query + MediatR handler folders per feature; no restructuring was needed.

### 10. Domain events removed from Facility (commit 149dfa0, revert of cce4cbb)
- **What:** `LoanChangeLogEventHandlerBase` and its six handlers, the six loan events, `DomainEntity`, `DomainEvent`, `IDomainEventHandler`, `DomainEventDispatcher` and `LoanDomainEventTests` are gone. The change log is written explicitly in the command handlers again.
- **Why (without events is better here):** the only consumer of the six events was the change log, inside the same transaction. The event handlers had to re-read the company, plan and person from the database although the command handler already had them; dispatch used reflection and a loop of rounds; the other modules (companies, personnel, basic info) still log explicitly, so there were two ways to do one thing. Events pay off when there is a second consumer (SMS/notification, integration with another service, outbox); then add them for that case.
- **Result:** Facility 110 tests, 109 passed, 1 skipped (Minio), 0 failed (before the permission tests below).

### 11. Authorization code moved to OmidBank.Common (namespace `OmidBank.Common.Authorization`)
- **What:** `PanelAccess`, `PanelScopeType`, `IPanelAccessProvider`, `PanelAccessHttpContext`, `RequirePermissionAttribute` live in `tools/OmidBank.Common.Local/Authorization/` (same layout as the package). `FacilityManagement.Common/Authorization` and the whole project `IdentityService.Common` (project, sln entry, reference) are deleted. Every `using` and csproj `Using` now points to `OmidBank.Common.Authorization`. `OmidBank.Common` package version in Facility: `14.7.5.0`.
- **One text for both services:** 401 "نشست نامعتبر است؛ دوباره وارد شوید." / 403 "به این بخش دسترسی ندارید." / 503 "سرویس احراز هویت در دسترس نیست؛ چند لحظه بعد دوباره تلاش کنید." (Identity used other words before; `Panel/Me` 401 now uses the shared constant).
- **Tests:** `RequirePermissionTests` (6): the three texts and status codes, one-of-several keys, no key = session only, Identity down = 503 not 401.
- **Handover for the OmidBank.Common team:** `docs/OmidBank.Common-Authorization.md`.
- ⚠ The bank-side build fails until `OmidBank.Common` >= 14.7.5 with these files is published. `Admin.Api` of Identity was not compiled here.

### 12. Facility Domain review fixes (items 3 to 6 of the review)
| Class | Change | Why | Where |
|---|---|---|---|
| `CompanyRules.Delete` | takes `hasApprovedLoans` and `hasOpenLoans` and throws the two messages itself | the rule "a company with approved or open loans is not deleted" was only in the handler; now it is in the Domain, same pattern as `isLocked` in `PersonnelRules.Delete`. Texts unchanged | `Domain/Rules/Companies/CompanyRules.cs`, `Application/Handler/Companies/Commands/DeleteCompany/DeleteCompanyCommandHandler.cs` |
| `PersonnelRules.Undelete` | refuses `Deleted` or an undefined status; clears `DeleteFile` and `DeleteFileId` | restore cleared the delete text but kept the delete letter on the person; the stored file itself stays | `Domain/Rules/Employees/PersonnelRules.cs` |
| `CompanyRules.SetBalances` | `BalancesVersion` moves only when a month really changed | a save with no change gave a needless 409 to another user who had the table open | `Domain/Rules/Companies/CompanyRules.cs` |
| `CompanyRules` | new constant `MinCancelDate` (1405/01/01) used by `Cancel` | the date was written inline | `Domain/Rules/Companies/CompanyRules.cs` |
- **Tests:** new `DomainRulesTests` (4). Facility 120 tests, 119 passed, 1 skipped (Minio), 0 failed.
- Not done (need a decision): separate credit version instead of bumping the company `Version` on loan registration; checking Murabaha rows of the usable-percent table against `MurabahaRates`.
