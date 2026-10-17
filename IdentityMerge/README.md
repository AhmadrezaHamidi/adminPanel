# ادغام در پروژهٔ واقعی identityservice

`identityservice-business.patch` همهٔ تغییرات بیزینس پنل را روی ساختار واقعی پروژه (لایه‌های Api / Domain / Application / Contracts / Infrastructure / IoC / Admin.Api) می‌برد.
شامل ۹۳ فایل (۸۴ جدید + ۹ فایل موجود که تغییر می‌کنند). فایل‌های محرمانهٔ آرشیو (`appsettings*.json`، `pemFile/*.pem`) **عمداً** در پچ نیست.

```bash
cd identityservice            # ریشهٔ ریپوی واقعی (کنار IdentityService.sln)
git checkout -b feature/admin-panel-authorization
patch -p1 --dry-run < /path/to/identityservice-business.patch   # باید بدون reject تمام شود
patch -p1 < /path/to/identityservice-business.patch
```

سپس به ترتیب:
1. `identityservice/Database/01b_drop_legacy_indexes.sql` (این ریپو) (ایندکس‌های یکتای قدیمی که با طراحی جدید تناقض دارند) ← `02` ← `03` ← `04` ← `05` ← `06`
2. Build. ⚠ این پچ بدون `OmidBank.Common` (نوگت خصوصی) ساخته/تست نشده؛ فقط با خواندن کد واقعی تطبیق داده شده است.

## مبنا: Domain واقعی (base inventory، 2026-10-17)

مبنای پچ، فهرست Domain پروژهٔ اصلی است (`D:\Projects\Identity\identityservice\src\IdentityService.Domain`، ۱۳۱ تایپ).
فهرست در `identityservice/base/IdentityService.Domain.inventory.txt` است و `tools/inventory-to-stubs.py` از روی آن همهٔ ۱۳۱ تایپ را
با همان namespace و مسیر فایل در `identityservice/src/IdentityService.Domain/_base/` می‌سازد؛ کد پنل روی همین‌ها build و تست می‌شود
(Domain ۳۷ و Application ۷۵ تست سبز). `IUserRepository.CheckPanelUserByUserNameAsync` همان `UserModel` واقعی را برمی‌گرداند.

- **فایل‌های اصلی Domain دست نمی‌خورند.** `PanelUserEntity`، `RoleEntity`، `PanelMenuEntity` و `PanelUserRoleEntity` در پروژهٔ اصلی `partial` هستند؛
  ستون‌های پنل در فایل‌های جدید `*.Authorization.cs` کنار آن‌ها می‌آیند (قبلاً پچ خود فایل‌ها را بازنویسی می‌کرد و با
  `Description` و `Kind`/`CreatedAt` که در نسخهٔ فعلی شما هست تداخل داشت).
- **`ActiveTokenModel` تغییر نمی‌کند.** سند Mongo است و `CreateToken(...)` را از قبل دارد؛ ستون‌های SQL که قبلاً برای آن در نظر بود
  (`PanelUserId`، `SessionId`، …) و بخش ۲.۵ اسکریپت ۰۲ حذف شد (روی دیتابیس واقعی خطا می‌داد و کل ۰۲ را برمی‌گرداند). نشست پنل در Redis است.
- `Email` در کلاس اصلی `string` می‌ماند؛ ستون با ۰۲ اختیاری می‌شود و تنظیم EF آن را `IsRequired(false)` می‌کند.
- `PersonId` الزامی می‌ماند (⚠ D3)؛ `DefaultPanelUserPersonFactory` حالا `NationalCardSeries` (غیر null در Person اصلی) را هم پر می‌کند.
  ⚠ اگر `Person.MobileNumber` در دیتابیس اصلی ایندکس یکتا دارد، ساخت کاربر پنل دوم خطا می‌دهد؛ قبل از استقرار چک شود.
- Repositoryهای جدید (`IPanelUserRepository`، `IPanelRoleRepository`، `IPermissionRepository`، `IPanelSecurityAuditRepository`) مثل بقیهٔ پروژه از `IBaseRepository` ارث می‌برند.
- ⚠ `IPanelAccessControlRepository` (`Services/UserManagementPanel`) و Handlerهای قدیمی که از آن استفاده می‌کنند، نقش و کاربر را بدون بالا بردن
  `PermissionVersion` تغییر می‌دهند؛ بعد از اعمال پچ باید حذف یا به Commandهای جدید وصل شوند.
- فقط Domain با مبنای جدید چک شده است؛ لایه‌های Application، Infrastructure و `Admin.Api` هنوز بر پایهٔ آرشیو 2026-10-13‌اند.
  برای آن‌ها خروجی `tools/export-identity-source.ps1` را از پروژهٔ اصلی بگیر.

## تطبیق با کد واقعی (نسبت به نسخهٔ stub)
| مورد | تغییر |
|---|---|
| `ApplicationDBContext` | namespace واقعی `IdentityService.Infrastructure.Contexts`؛ Repositoryها با `Set<T>()` کار می‌کنند (DbSet جدید لازم نیست)، Configurationهای جدید با `ApplyConfigurationsFromAssembly` برداشته می‌شوند |
| Configurationهای واقعی | ایندکس‌های `UK_PanelUser_Email`، `UX_PanelUserRole_PanelUserId_RoleOd`، `UX_Role_Title` حذف شد (نقش در چند دامنه، Email اختیاری، یکتایی `(Kind,Title)`) |
| `LoginHandler` | `IUserRepository.CheckPanelUserAsync` واقعی (SP `GetPanelUserByUserName` + `Cryptography.Verify`)؛ رمز اشتباه = null |
| `ActiveTokenModel` | بدون تغییر؛ `CreateToken(...)` موجود صدا زده می‌شود و ورود پنل در Mongo ثبت می‌شود |
| `LogoutHandler` | علاوه بر غیرفعال‌کردن توکن، نشست نسخه‌دار را «باطل» علامت می‌زند (حذف‌کردن آن توکن را دوباره مجاز می‌کرد)؛ `LogoutQuery()` بدون پارامتر مثل کد واقعی |
| `AuthenticationApi` | جایگزین `Controllers/V2/Membership/AuthenticationApi.cs`؛ `MainMenu` اکنون GET و با `GetPanelMenuQuery` (مبتنی بر مجوز)، `Logout` اکنون POST |
| `Program.cs` | فقط دو خط: `AddAdminPanelUserManagement(...)` و `HideIgnoredParametersFilter` (Swagger موجود پروژه دست‌نخورده) |

## باقی‌مانده / نیاز به تصمیم شما
- `MainMenuQuery`/`MainMenuHandler` قدیمی (بر پایهٔ `RolePanelMenu`) باقی است ولی از Controller صدا زده نمی‌شود؛ پس از تأیید حذف شود.
- SP `GetPanelUserByUserName` همچنان RoleMenu برمی‌گرداند (برای Claimهای توکن)؛ منوی واقعی از مجوزها ساخته می‌شود.
- `IBranchDirectory` هنوز `NotConfiguredBranchDirectory` است (D6).
