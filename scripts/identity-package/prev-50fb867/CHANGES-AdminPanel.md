# تغییرات IdentityService برای پنل مدیریت مبتنی بر مجوز

مبنای مقایسه: Base (همان export پروژهٔ شما در تاریخ ۱۴۰۵/۰۷/۲۵، شاخهٔ `identityservice-base`).
نتیجه: **۱۳ فایل تغییر کرده، ۹۱ فایل جدید، هیچ فایلی حذف نشده.**
هر endpoint و رفتاری که در Base بود، با همان مسیر و ورودی و خروجی باقی مانده؛ امکانات جدید **کنار** آن‌ها اضافه شده‌اند.

> پوشهٔ `tools/PanelBuildCheck/` جزو تحویلی نیست؛ فقط برای بیلد کد جدید بدون پکیج خصوصی `OmidBank.Common` است.

---

## چرا این تغییرات لازم بود

پنل فعلی دسترسی را با «منو» کنترل می‌کند (`RolePanelMenu`): نقش یا منو را دارد یا ندارد، و فرقی بین «دیدن» و «تأیید کردن» و بین «شعبهٔ خودم» و «همهٔ شعب» نیست.
سند کسب‌وکار طرح نگین میثاق (۵ نقش، ماتریس دسترسی، User Storyها) این‌ها را لازم دارد:

1. **مجوز در سطح عملیات**، نه منو: مثلاً «مشاهدهٔ صف اعتبارات» جدا از «تأیید اعتبارات».
2. **دامنه (Scope)**: کاربر شعبه فقط شعبهٔ خودش، مدیر و منابع انسانی شرکت فقط شرکت خودشان، ادمین همه.
3. **ابطال نشست بعد از تغییر دسترسی**: اگر ادمین مجوزی را برداشت، کاربر با نشست قبلی نتواند ادامه دهد.
4. **لاگ امنیتی** برای همهٔ تغییرات کاربر، نقش و مجوز.
5. **سرویس Facility** (پنل تسهیلات) خودش Login ندارد و باید کاربر و مجوزهایش را از Identity بگیرد.

---

## ۱. فایل‌های تغییرکرده (۱۳ فایل)

| فایل | بخش | چه تغییری | چرا |
|---|---|---|---|
| `Admin.Api/Program.cs` | راه‌اندازی | دو خط: `AddAdminPanelUserManagement(...)` و `HideIgnoredParametersFilter` در Swagger | ثبت Repositoryها، Provider مجوز، نشست و لاگ امنیتی در DI؛ مخفی‌کردن فیلدهای داخلی Command در Swagger |
| `Admin.Api/Controllers/V2/Membership/AuthenticationApi.cs` | ورود | endpointهای قبلی **دست‌نخورده**؛ سه endpoint جدید: `GET Me`، `GET PanelMenu`، `POST ChangePassword` | فرانت برای نمایش/مخفی‌کردن دکمه‌ها مجوزهای کاربر جاری را لازم دارد؛ منو باید از مجوز ساخته شود؛ کاربر باید بتواند رمزش را عوض کند |
| `src/IdentityService.Application/Handler/Admin/LoginHandler.cs` | ورود | ورودی/خروجی مثل قبل (توکن در کوکی و بدنه). اضافه شد: قفل موقت بعد از ۵ تلاش ناموفق، کپچا حتی در صورت اشتباه مصرف می‌شود، کاربر غیرفعال وارد نمی‌شود، ثبت نشست با نسخهٔ مجوز، لاگ امنیتی ورود موفق/ناموفق | امنیت (Brute force، استفادهٔ دوباره از کپچا) و پایهٔ ابطال نشست. پیام خطا برای «کاربر نیست» و «رمز اشتباه» یکی است تا وجود حساب لو نرود |
| `src/IdentityService.Application/Handler/Admin/LogoutHandler.cs` | خروج | یک خط: `_sessions.Revoke(token)` | نشست مجوز هم با خروج بسته شود |
| `src/IdentityService.Domain/Entity/PanelUserEntity.cs` | کاربر پنل | فیلدهای جدید: `FullName`، `UserCode`، `BranchCode`، `BranchName`، `PermissionVersion`، `LastPermissionChangeAt`، `LastLoginAt`، `UpdatedAt`، `UpdatedByPanelUserId`، `RowVersion`؛ `Email` اختیاری شد | فرم کاربر سند (نام، کد کاربری، شعبه) ایمیل ندارد؛ `PermissionVersion` برای ابطال نشست؛ `RowVersion` تا دو ادمین تغییرات هم را بازنویسی نکنند |
| `src/IdentityService.Domain/Entity/PanelUserRoleEntity.cs` | انتساب نقش | `ScopeType`، `ScopeId`، `CreatedAt`، `CreatedByPanelUserId` | یک نقش با دامنهٔ مشخص داده می‌شود (مثلاً «کاربر شعبه» در شعبهٔ 150002)؛ یک کاربر می‌تواند یک نقش را در چند دامنه داشته باشد |
| `src/IdentityService.Domain/Entity/RoleEntity.cs` | نقش | `AllowedScopeType`، `IsSystem`، `UpdatedAt`، `UpdatedByPanelUserId`، `RowVersion`، `RolePermissions`؛ `RolePanelMenus` منسوخ (Obsolete) | هر نقش دامنهٔ مجاز خودش را دارد؛ ۵ نقش سند سیستمی‌اند و حذف نمی‌شوند؛ دسترسی نقش از جدول مجوز می‌آید نه منو |
| `src/IdentityService.Domain/Entity/PanelMenuEntity.cs` | منو | `RequiredPermissionId`، `SortOrder`؛ `RolePanelMenus` منسوخ | منو فقط نمایش است و با داشتن مجوز «دیدن» آن تب نشان داده می‌شود؛ حذف منو دیگر دسترسی کسی را حذف نمی‌کند |
| `src/IdentityService.Domain/IRepositories/IPanelUserRepository.cs` | Repository | متدهای جدید (خواندن کاربر با مجوزها، جستجو، یکتایی نام/کد، Bump نسخهٔ مجوز، حفاظت از آخرین ادمین) | نیاز کنترلر مدیریت کاربران و بررسی مجوز در هر درخواست |
| `src/IdentityService.Infrastructure/Configuration/PanelUserEntityConfiguration.cs` | EF | ایندکس یکتای `UK_PanelUser_Email` برداشته شد | Email اختیاری شد و چند کاربر بدون ایمیل باید مجاز باشند |
| `src/IdentityService.Infrastructure/Configuration/PanelUserRoleEntityConfiguration.cs` | EF | ایندکس `(PanelUserId, RoleId)` برداشته شد | جایگزین: یکتایی روی `(PanelUserId, RoleId, ScopeType, ScopeId)` در `AuthorizationEntityConfigurations.cs` |
| `src/IdentityService.Infrastructure/Configuration/RoleEntityConfiguration.cs` | EF | ایندکس یکتای `Title` برداشته شد | نقش و گروه در یک جدول‌اند؛ یکتایی روی `(Kind, Title)` است |
| `src/IdentityService.Infrastructure/IdentityService.Infrastructure.csproj` | پروژه | ارجاع به `IdentityService.Application` | Repositoryهای جدید interfaceهای لایهٔ Application را پیاده می‌کنند |

---

## ۲. فایل‌های جدید (۹۱ فایل)

### Admin.Api (۸)
| فایل | چرا |
|---|---|
| `Controllers/PanelUserManagementController.cs` | مسیر `/PanelUserManagement/...`: همهٔ تب‌های مدیریت کاربران (کاربران، نقش‌ها، گروه‌ها، مجوزها، ماتریس دسترسی، لاگ امنیتی). **مسیر جدا** تا با `UserManagementController` فعلی تداخل نداشته باشد |
| `Controllers/LookupsController.cs` | `/Lookups/...`: فهرست نقش‌ها، شعب و شرکت‌ها برای فرم‌ها |
| `Controllers/InternalAuthorizationController.cs` | `POST /Internal/Authorization/Resolve`: سرویس Facility توکن را می‌فرستد و کاربر + مجوزهای لحظه‌ای را می‌گیرد |
| `Attributes/RequirePermissionAttribute.cs`، `PermissionAuthorizationFilter.cs` | چک مجوز روی هر endpoint (به‌جای چک نقش ثابت) |
| `Attributes/InternalApiKeyAttribute.cs` | endpoint داخلی فقط با هدر `X-Api-Key` (کلید `InternalApi:Key`) |
| `Swagger/HideIgnoredParametersFilter.cs`، `Swagger/AdminPanel-Flows.md` | Swagger تمیز و راهنمای جریان‌ها |

### Domain (۱۶)
| فایل | چرا |
|---|---|
| `Authorization/AccessScope.cs` | مدل دامنه: سراسری=0، شعبه=1، شرکت=2، و قاعدهٔ «کدام دامنه کدام را می‌پوشاند» |
| `Authorization/EffectivePermissions.cs` | محاسبهٔ مجوز مؤثر: نقش‌ها + Allow/Deny مستقیم، با دامنه |
| `Authorization/AdminPermissionKeys.cs`، `FacilityPermissionKeys.cs` | کلیدهای مجوز (یک ثابت به‌ازای هر ردیف ماتریس سند) تا در کد رشتهٔ دستی نباشد |
| `Authorization/IdentityDomainException.cs` | خطای قاعدهٔ کسب‌وکار با پیام فارسی |
| `Entity/PermissionEntity.cs`، `RolePermissionEntity.cs`، `PanelUserPermissionEntity.cs` | کاتالوگ مجوز، مجوز نقش، Allow/Deny مستقیم کاربر |
| `Entity/PanelSecurityAuditLogEntity.cs`، `OutboxMessageEntity.cs` | لاگ امنیتی؛ Outbox برای اطلاع‌دادن تغییرات به سرویس‌های دیگر |
| `Entity/PanelUserEntity.Behavior.cs`، `RoleEntity.Behavior.cs` | قواعد روی خود Entity (فعال/غیرفعال، تغییر دامنه، Bump نسخه) تا در Handlerها تکرار نشود |
| `IRepositories/IPanelRoleRepository.cs`، `IPermissionRepository.cs`، `IPanelSecurityAuditRepository.cs` | Repositoryهای نقش، مجوز و لاگ |
| `Models/ActiveTokenChanges.md` | توضیح تغییرات لازم روی `ActiveToken` (ستون‌های نشست) |

### Application (۵۱)
| بخش | فایل‌ها | چرا |
|---|---|---|
| `Authorization/` | `IPermissionProvider`، `PermissionProvider`، `PanelSessionResolver` | خواندن مجوز مؤثر با کش (کلید نسخه‌دار، یک ساعت)؛ تبدیل توکن به کاربر برای Facility |
| `Common/` | `PasswordHasher`، `GrantGuard`، `CommandGuards`، `AssignmentResolver`، `RolePermissionsUpdater`، `PanelMenuBuilder`، `SecurityAudit`، `Directories`، `UserManagementResult` | منطق مشترک: کسی بیشتر از دسترسی خودش به دیگری ندهد (GrantGuard)، آخرین ادمین حذف نشود، ساخت منو از مجوز، ثبت لاگ امنیتی |
| `Contracts/Authentication/` | ۳ فایل | ورودی/خروجی `Me`، `PanelMenu`، `Resolve` |
| `Contracts/UserManagement/` | ۶ فایل | ورودی/خروجی تب‌های مدیریت کاربران |
| `Handler/Admin/UserManagementPanel/CQS/` | ۳۰ Command/Query | هر عملیات پنل یک Handler: ساخت/ویرایش کاربر، انتساب نقش با دامنه، مجوز مستقیم، ریست رمز، بستن نشست‌ها، نقش و گروه، ماتریس دسترسی، جستجوی لاگ امنیتی و… |

### Infrastructure (۷)
| فایل | چرا |
|---|---|
| `AdminPanelServiceRegistration.cs` | ثبت همهٔ سرویس‌های بالا در DI (همان یک خط Program.cs) |
| `Configurations/AuthorizationEntityConfigurations.cs` | نگاشت EF جدول‌های جدید و ایندکس‌های یکتای جایگزین |
| `Repositories/` (۵ فایل) | پیاده‌سازی Repositoryها و کوئری‌های فقط‌خواندنی |

### Database (۹ اسکریپت، به ترتیب اجرا)
| فایل | چه می‌کند | چرا |
|---|---|---|
| `01_deletions_data.sql` | `LastPassword`/`NewPassword` لاگ تغییر رمز مشتری را NULL می‌کند | نگه‌داشتن رمز (حتی هش) در لاگ خطر امنیتی است. ⚠ داده پاک می‌کند؛ قبل از اجرا بخوانید |
| `01b_drop_legacy_indexes.sql` | سه ایندکس یکتای قدیمی را برمی‌دارد | همان سه ایندکسی که از EF برداشته شد (بالا) |
| `02_modifications.sql` | ستون‌های جدید روی `PanelUser`، `Role`، `PanelUserRole`، `PanelMenu`، `ActiveToken` | همان فیلدهای Entity |
| `03_new_tables.sql` | `Permission`، `RolePermission`، `PanelUserPermission`، `PanelSecurityAuditLog`، `OutboxMessage` | جدول‌های مدل مجوز |
| `04_seed_permissions.sql` | مجوزهای Admin، ۵ نقش سیستمی سند، انتقال دسترسی نقش‌های فعلی | ادمین‌های فعلی دسترسی‌شان را از دست ندهند |
| `05_seed_facility_permissions.sql` | مجوزهای Facility + ماتریس پیش‌فرض ۵ نقش + اتصال منوها | ماتریس سند. ⚠ آدرس منوها در `@menuMap` را با جدول `PanelMenu` خودتان تطبیق دهید |
| `06_panel_user_branch.sql` | `BranchCode`/`BranchName` کاربر | فیلد شعبهٔ فرم کاربر سند |
| `07_optional_prototype_roles.sql` | ۷ نقش نمونهٔ HTML پنل | **اختیاری**؛ فقط اگر تصمیم شد آن نقش‌ها هم لازم‌اند |
| `08_test_users.sql` | ۷ کاربر `test.*` با نقش و دامنهٔ درست + بررسی ماتریس | **فقط دیتابیس تست** |

---

## ۳. endpointها

| مسیر | وضعیت |
|---|---|
| `POST /Authentication/Login` | مثل قبل (ورودی، خروجی، کد خطا) + قفل موقت و لاگ |
| `GET /Authentication/Generate` (کپچا) | دست‌نخورده |
| `POST /Authentication/MainMenu` | دست‌نخورده |
| `GET /Authentication/Logout` | مثل قبل + بستن نشست مجوز |
| `/UserManagement/...` (کنترلر فعلی) | دست‌نخورده |
| `GET /Authentication/Me`، `GET /Authentication/PanelMenu`، `POST /Authentication/ChangePassword` | **جدید** |
| `/PanelUserManagement/...`، `/Lookups/...` | **جدید** |
| `POST /Internal/Authorization/Resolve` | **جدید**؛ فقط برای سرویس Facility |

## ۴. دو تفاوت رفتاری (عمدی)
1. کپچا حتی وقتی اشتباه وارد شود مصرف می‌شود؛ فرانت بعد از هر ورود ناموفق کپچای جدید می‌گیرد.
2. بعد از ۵ تلاش ناموفق، ورود آن نام کاربری موقتاً قفل می‌شود.

## ۵. باید در پروژهٔ اصلی بررسی شود
1. **`Common/PasswordHasher.cs` ← `Hash`**: `Cryptography.Hash(password)` صدا زده شده؛ باید همان متدی باشد که `UserModel.SetPassword` با آن هش می‌کند. ساخت کاربر و ریست رمز به آن وابسته است.
2. **`Common/Directories.cs` ← `DefaultPanelUserPersonFactory`**: Person با موبایل خالی می‌سازد ولی `Person.MobileNumber` یکتاست؛ ساخت کاربر دوم از پنل خطا می‌دهد. باید مقدار یکتا بگذارد یا ایندکس را برای مقدار خالی فیلتر کرد (تصمیم D3).
3. **`ActiveTokenModel` (باگ Base، دست نزدم)**: سازندهٔ ۶‌پارامتری `Token` را ست نمی‌کند؛ یک خط `Token = token;`.
4. **`InternalApi:Key`** در `appsettings` Admin.Api و Facility یکی باشد.
5. **کوکی توکن**: Facility کوکی `token` را می‌خواند؛ اگر `CookieKey.Token` نام دیگری دارد، `FacilityPanel:TokenCookieName` را تنظیم کنید.
6. **دو سیستم موازی**: تا وقتی `UserManagementController` قدیمی فعال است، دسترسی نقش‌ها هم در `RolePanelMenu` (قدیمی) و هم در `RolePermission` (جدید) است. بعد از اینکه فرانت به `/PanelUserManagement` رفت، کنترلر و Handlerهای قدیمی حذف شوند.
7. **Migration**: پروژه DB-first است؛ این تغییرات فقط با اسکریپت‌های `Database/` اعمال می‌شوند (Migration EF ندارند).
8. **بیلد**: بدون `OmidBank.Common` کامپایل نشده؛ ارجاع‌ها، namespaceها و تکراری‌نبودن کلاس‌ها با اسکریپت بررسی شده‌اند. اگر خطای ابهام (CS0104) برای `RequirePermission` یا `InternalApiKey` دیدید، نام کامل `Admin.Api.Presentation.Attributes.X` را بنویسید.
