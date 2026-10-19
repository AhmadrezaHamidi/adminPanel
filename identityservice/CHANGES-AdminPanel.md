# تغییرات IdentityService برای پنل مدیریت

مبنای مقایسه: Base (export پروژه در ۱۴۰۵/۰۷/۲۵، شاخهٔ `identityservice-base`).
نتیجه: **۱۲ فایل تغییر کرده (یکی `IdentityService.sln`)، ۹۵ فایل جدید، هیچ فایل، جدول، ستون یا ردیفی از Base حذف نشده.**
هر endpoint و رفتار Base با همان مسیر و ورودی و خروجی مانده؛ امکانات جدید **کنار** آن‌ها اضافه شده‌اند.

> پوشهٔ `tools/PanelBuildCheck/` جزو تحویلی نیست؛ فقط برای بیلد و اجرای کد بدون پکیج خصوصی `OmidBank.Common` است.

---

## مدل دسترسی (یک منبع حقیقت)

در Base «دسترسی» یعنی یک ردیف `PanelMenu` و ماتریس نقش‌ها `RolePanelMenu` است. همین حفظ شده و فقط گسترش یافته:

| مفهوم | کجا | توضیح |
|---|---|---|
| مجوز | ردیف `PanelMenu` با `PermissionKey` | تب‌ها `IsInternalMenu = 0` (کلید مشاهده)، سرویس‌ها و دکمه‌ها `IsInternalMenu = 1` زیر تب خودشان |
| ماتریس نقش × مجوز | `RolePanelMenu` (همان جدول Base) | تیک‌زدن ماتریس = درج/حذف ردیف؛ منوهای فعلی پروژه (بدون کلید) دست نمی‌خورند |
| دسترسی جدای کاربر | `PanelUserMenu` (جدید) | `Effect` = 1 اعطا، 2 سلب؛ سلب کلید را از نقش برمی‌دارد |
| دامنه | `Role.AllowedScopeType` + `PanelUser.BranchCode` / `CompanyId` | ۰ سراسری، ۱ شعبهٔ خود کاربر، ۲ شرکت خود کاربر؛ همهٔ نقش‌های یک کاربر یک نوع دامنه دارند |
| نشست | Redis (`panel:session:*`) | خروج اجباری، غیرفعال‌سازی و ریست رمز همهٔ نشست‌های کاربر را می‌بندد؛ نشستِ ثبت‌نشده رد می‌شود |
| کش مجوز | حافظهٔ سرور، ۳۰ ثانیه | تغییر دسترسی بدون خروج اعمال می‌شود؛ روی سرورهای دیگر حداکثر ۳۰ ثانیه بعد |
| آخرین ورود | از `PanelSecurityAuditLog` (`Login.Succeeded`) | ستون جدا روی کاربر لازم نیست |

مجوز مؤثر کاربر = (کلیدهای `RolePanelMenu` نقش‌های فعالش ∪ اعطاهای خودش) − سلب‌های خودش، در دامنهٔ خودش.
کاربر غیرفعال، کاربر بی‌نقش یا دادهٔ ناسازگار (دو نوع دامنه) ← هیچ مجوزی.

**چرا جدول‌های جدای Permission / RolePermission / Outbox / PermissionVersion / RowVersion نیست:**
دو منبع حقیقت (`RolePanelMenu` و `RolePermission`) همیشه از هم جدا می‌شدند و کنترلر فعلی تیم را بی‌اثر می‌کرد؛
Outbox کدی نداشت؛ ابطال نشست با نسخه جایش را به Redis و کش کوتاه داد (تأخیر تا یک دقیقه پذیرفته شد)؛
`rowVersion` در API هنوز پذیرفته می‌شود ولی نادیده گرفته می‌شود.

---

## ۱. فایل‌های تغییرکرده

| فایل | چه تغییری | چرا |
|---|---|---|
| `Admin.Api/Program.cs` | دو خط: `AddAdminPanelUserManagement(...)` و `HideIgnoredParametersFilter` | ثبت سرویس‌های پنل در DI؛ مخفی‌کردن فیلدهای داخلی در Swagger |
| `Admin.Api/Controllers/V2/Membership/AuthenticationApi.cs` | endpointهای قبلی دست‌نخورده؛ سه endpoint جدید `Me`، `PanelMenu`، `ChangePassword` | فرانت مجوزهای کاربر جاری را برای نمایش دکمه‌ها لازم دارد |
| `Admin.Api/Controllers/V2/UserManagement/UserManagementController.cs` | فقط یک `[RequirePermission(...)]` روی هر action؛ هیچ خطی حذف نشده | در Base این endpointها فقط ورود را چک می‌کردند (هر کاربر پنل می‌توانست نقش بسازد) |
| `src/.../Handler/Admin/LoginHandler.cs` | ورودی/خروجی و Claimهای JWT مثل قبل. اضافه: قفل موقت بعد از ۵ تلاش، کپچای یک‌بارمصرف حتی وقتی اشتباه است، ثبت نشست در Redis، لاگ ورود | امنیت و پایهٔ خروج اجباری |
| `src/.../Handler/Admin/LogoutHandler.cs` | یک خط: `_sessions.Revoke(token)` | نشست پنل هم با خروج بسته شود |
| `src/IdentityService.Domain/Entity/PanelUserEntity.cs` | `Email` اختیاری؛ جدید: `FullName`، `UserCode`، `BranchCode`، `BranchName`، `CompanyId`، ناوبری `PanelUserMenus` | فرم «تعریف کاربر» سند؛ دامنهٔ کاربر |
| `src/IdentityService.Domain/Entity/RoleEntity.cs` | جدید: `AllowedScopeType`، `IsSystem` | دامنهٔ مجاز نقش؛ ۵ نقش سند حذف یا تغییر دامنه نشوند |
| `src/IdentityService.Domain/Entity/PanelMenuEntity.cs` | جدید: `PermissionKey` | کلید ثابتی که کد و Facility با آن کار می‌کنند |
| `src/IdentityService.Domain/IRepositories/IPanelUserRepository.cs` | متدهای جدید (خواندن با مجوزها، یکتایی نام/کد، کاربران یک نقش، حفاظت آخرین ادمین) | نیاز Handlerهای پنل |
| `src/.../Configuration/PanelUserEntityConfiguration.cs` | فیلتر `UK_PanelUser_Email` ← `IsActive = 1 AND Email IS NOT NULL` | ایمیل اختیاری شد؛ یکتایی ایمیل‌های پر حفظ می‌شود |
| `src/IdentityService.Infrastructure/IdentityService.Infrastructure.csproj` | ارجاع به `IdentityService.Application` | Repositoryهای جدید interfaceهای Application را پیاده می‌کنند |
| `IdentityService.sln` | پروژهٔ تست `IdentityService.AdminPanel.Tests` | — |

## ۲. فایل‌های جدید

| بخش | فایل‌ها | چرا |
|---|---|---|
| Admin.Api (۷) | `PanelUserManagementController` (مسیر `/PanelUserManagement/...`)، `LookupsController`، `InternalAuthorizationController` (`/Internal/Authorization/Resolve` برای Facility)، `RequirePermission` + فیلترش، `InternalApiKey`، `HideIgnoredParametersFilter` | تب‌های مدیریت کاربران؛ سرویس Facility کاربر و مجوزها را از Identity می‌گیرد |
| Domain (۱۳) | `AccessScope`، `EffectivePermissions`، `AdminPermissionKeys` (۱۲ کلید)، `FacilityPermissionKeys`، `IdentityDomainException`، `PanelUserMenuEntity`، `PanelSecurityAuditLogEntity`، `*.Behavior.cs` (قواعد روی خود Entity)، سه Repository interface | مدل مجوز و دامنه |
| Application (۵۱) | `Authorization/` (Provider با کش، نشست Redis، Resolver)، `Common/` (GrantGuard ضد ارتقا، حفاظت آخرین ادمین، انتساب نقش، ساخت منو، لاگ امنیتی)، Contracts، ۳۰ Command/Query زیر `CQS/` | هر عملیات پنل یک Handler |
| Infrastructure (۷) | ثبت DI، نگاشت EF جدول‌های جدید، Repositoryها | — |
| Database (۹) | پایین | — |
| تست (۵) | `test/IdentityService.AdminPanel.Tests` (۳۶ تست) | قواعد دامنه، مجوز، نشست، کش، منو |

نکته: کلاس‌های پنل (`CreateRoleCommand`، `GetRoleQuery` و …) هم‌نام کلاس‌های فایل‌های تیم (`UserManagementPanel/*Handlers.cs`) هستند؛
در ۷ Handler پنل `using Contracts.UserManagement` داخل namespace آمده تا هر دو با هم کامپایل شوند.

## ۳. اسکریپت‌های دیتابیس (به ترتیب)

| فایل | چه می‌کند |
|---|---|
| `01b_drop_legacy_indexes.sql` | `UK_PanelUser_Email` را فقط اگر فیلترش ایمیل خالی را نمی‌پوشاند برمی‌دارد (۰۲ دوباره می‌سازد) |
| `02_modifications.sql` | `PanelUser`: ایمیل NULL‌پذیر + ۵ ستون؛ `Role`: `AllowedScopeType`، `IsSystem`؛ `PanelMenu`: `PermissionKey` (یکتا وقتی پر است) |
| `03_new_tables.sql` | `PanelUserMenu`، `PanelSecurityAuditLog` |
| `04_seed_permissions.sql` | کلید تب‌ها روی همان ۹ ردیف فعلی (با Url)، ۱۱ سرویس Admin، ۵ نقش سیستمی؛ SuperAdmin/Admin فعلی همهٔ `admin.*` را می‌گیرند |
| `05_seed_facility_permissions.sql` | ۲۷ سرویس Facility + ماتریس پیش‌فرض سند در `RolePanelMenu` |
| `07_optional_prototype_roles.sql` | **اختیاری**: ۷ نقش نمونهٔ HTML پنل |
| `08_test_users.sql` | **فقط دیتابیس تست**: کاربران `test.*` و بررسی ماتریس |
| `08b_more_test_data.sql` | **فقط دیتابیس تست**: ۱۱ کاربر دیگر، نقش «منشی شرکت» و «ناظر ستاد»، دو گروه، دسترسی جدا، لاگ امنیتی (همراه `facilityservice/Database/03_more_test_data.sql`) |
| `09_examples_access_queries.sql` | کوئری‌های آماده: مجوز مؤثر کاربر، چه کسی کلید X را دارد، ساخت نقش «منشی شرکت» از روی منابع انسانی، اعطا/سلب، تغییر شعبه/شرکت |

همهٔ اسکریپت‌ها چندباره‌اجراشدنی‌اند. روی Base: ۵۱ ← ۵۹ ستون، ۲ جدول جدید، بدون حذف FK یا داده.

## ۴. endpointها

| مسیر | وضعیت |
|---|---|
| `POST /Authentication/Login`، `GET Generate`، `POST MainMenu`، `GET Logout` | مثل قبل (+ قفل موقت، لاگ، بستن نشست) |
| `/UserManagement/...` (کنترلر تیم) | همان رفتار؛ حالا با مجوز (`admin.permissions.*`، `admin.roles.*`، `admin.groups.*`، `admin.users.*`) |
| `GET /Authentication/Me`، `GET PanelMenu`، `POST ChangePassword` | **جدید** |
| `/PanelUserManagement/...`، `/Lookups/...` | **جدید** |
| `POST /Internal/Authorization/Resolve` | **جدید**؛ فقط برای Facility (هدر `X-Api-Key`) |

## ۵. باید در پروژهٔ اصلی بررسی شود
1. **`Common/PasswordHasher.cs`**: `Hash` باید همان متدی باشد که `UserModel.SetPassword` با آن هش می‌کند.
2. **`Common/Directories.cs`**: Person خودکار با موبایل یکتای «P» + ۱۰ رقم ساخته می‌شود (فرم کاربر موبایل ندارد؛ D3 باز).
3. **`ActiveTokenModel` (باگ Base، دست نزدم)**: سازندهٔ ۶‌پارامتری `Token` را ست نمی‌کند.
4. **`InternalApi:Key`** در `appsettings` Admin.Api و Facility یکی باشد.
5. **کوکی توکن**: اگر `CookieKey.Token` نام دیگری جز `token` دارد، `FacilityPanel:TokenCookieName` را تنظیم کنید.
6. **اگر نسخهٔ قبلی v2 را روی پروژه گذاشته‌اید**: `Apply-IdentityChanges.ps1` فایل‌های آن نسخه (`Permission*`، `RolePermission*`، `PanelUserPermission*`، `OutboxMessage*`، `01_deletions`، `06_panel_user_branch`) را پیدا و (با نسخهٔ پشتیبان) حذف می‌کند. جدول‌های آن نسخه در دیتابیس توسعه را دستی حذف کنید.
7. **Migration**: پروژه DB-first است؛ تغییرات فقط با اسکریپت‌های `Database/` اعمال می‌شوند.
