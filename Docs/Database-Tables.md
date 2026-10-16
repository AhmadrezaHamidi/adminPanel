# جدول‌های دیتابیس — دلیل ایجاد، فیلدها و آدرس سولوشن

دو دیتابیس جدا: **Identity** (ورود، نقش، دسترسی؛ SQL Server، اسکیمای `dbo`) و **Facility** (شرکت، پرسنل، وام؛ اسکیمای `panel`).
جمعاً **30 جدول** و **273 فیلد**.
این سند با `python3 tools/build-db-doc.py` ساخته می‌شود (Facility از مدل EF، Identity از دیتابیس زندهٔ `IdentityDev`).

## ۱. آدرس سولوشن و اسکریپت هر سرویس

| | Identity (کاربر، نقش، دسترسی) | Facility (شرکت، پرسنل، وام) |
|---|---|---|
| **سولوشن** | [`identityservice/IdentityService.sln`](../identityservice/IdentityService.sln) (فقط Identity) — و `AdminPanel.sln` | [`facilityservice/FacilityService.sln`](../facilityservice/FacilityService.sln) (فقط Facility) — و `AdminPanel.sln` |
| پروژهٔ API | `identityservice/Admin.Api/Admin.Api.csproj` | `facilityservice/src/FacilityService.Api/FacilityService.Api.csproj` |
| لایهٔ داده | `identityservice/src/IdentityService.Domain` ، `identityservice/src/IdentityService.Infrastructure` (Configurations) | `facilityservice/src/FacilityService.Domain` ، `FacilityService.Infrastructure` (`Configuration/<Context>`) |
| ساخت جدول‌ها | اسکریپت‌های `identityservice/Database/02` → `03` → `04` → `05` → `06` (`01` در صورت نیاز، `07` اختیاری) | EF Migration: `facilityservice/src/FacilityService.Infrastructure/Migrations` |
| اسکریپت DBA | `identityservice/Database/*.sql` (idempotent) | `facilityservice/Database/facility_panel_migrations.sql` (idempotent) |
| دیتابیس محلی | SQL Server Express `.\SQLEXPRESS` ← `IdentityDev` | SQLite `facility-panel.db` کنار API (یا SQL Server با `ConnectionStrings:FacilityPanel`) |
| سند ER از مدل | — | [`facilityservice/docs/Facility-ER.md`](../facilityservice/docs/Facility-ER.md) و `.html` |

ارتباط دو دیتابیس فقط با «کلید دامنه» است، نه کلید خارجی: `PanelUserRole.ScopeId` (نوع شعبه) = `Companies.BranchCode` و (نوع شرکت) = `Companies.Id`.
Facility مجوز را از Identity می‌پرسد (`POST Internal/Authorization/Resolve`)، پس دیتابیس Identity را مستقیم نمی‌خواند.

## ۲. فهرست جدول‌ها

| سرویس | جدول | دلیل ایجاد (خلاصه) |
|---|---|---|
| Identity | `PanelUser` | کاربر پنل — کاربران پنل مدیریت از کاربران بانکی جدا هستند |
| Identity | `Role` | نقش و گروه — نقش‌ها (ادمین، شعبهٔ دیجیتال، کاربر شعبه، مدیر شرکت، منابع انسانی) و گروه‌ها در یک جدول با Kind |
| Identity | `PanelUserRole` | انتساب نقش به کاربر — یک کاربر می‌تواند یک نقش را در چند دامنه داشته باشد (مثلاً دو شعبه)، پس انتساب «همراه دامنه» ذخیره می‌شود |
| Identity | `Permission` | کاتالوگ مجوزها — مجوزها قبلاً از روی منو حدس زده می‌شدند |
| Identity | `RolePermission` | مجوزهای نقش — چک‌باکس‌های هر نقش (جایگزین RolePanelMenu) |
| Identity | `PanelUserPermission` | استثنای مجوز کاربر — گاهی یک کاربر باید یک دسترسی بیشتر یا کمتر از نقشش داشته باشد (US-A3) |
| Identity | `PanelMenu` | منوی پنل — تب‌های پنل |
| Identity | `RolePanelMenu` | نقش ← منو (قدیمی) — مدل قدیمی دسترسی بر پایهٔ منو |
| Identity | `ActiveToken` | توکن‌های فعال — نشست هر ورود |
| Identity | `PanelSecurityAuditLog` | لاگ امنیتی — گزارش تغییرات کاربران و دسترسی‌ها (R10): ورود موفق/ناموفق، ساخت و ویرایش کاربر، تغییر نقش و مجوز، بازنشانی رمز |
| Identity | `OutboxMessage` | صف رویداد (Outbox) — رویدادهای Identity (مثل تغییر دسترسی) برای مصرف سرویس‌های دیگر داخل همان تراکنش ذخیره می‌شوند |
| Identity | `Person` | شخص — هویت حداقلی که هر کاربر پنل به آن وصل است (تصمیم D3: آیا کاربر پنل باید Person داشته باشد) |
| Facility | `Schemes` | پنل برای چند طرح کلان (نگین میثاق، شجره طیبه، هم‌پیمان، …) ساخته شده |
| Facility | `SchemeSettings` | فرم «اطلاعات پایهٔ طرح» (US-A2): نرخ‌ها، ضریب حقوق سپه، مدت قرارداد، سقف طرح، مهلت‌ها |
| Facility | `SchemePlans` | «جدول درصد قابل استفاده» (نوع عقد × نرخ × مدت) |
| Facility | `Companies` | شرکت‌های طرف تفاهم‌نامه (US-B1..B6) |
| Facility | `CompanyPlans` | هر شرکت چند طرح (تا سقف «حداکثر طرح هر شرکت») انتخاب می‌کند |
| Facility | `MonthlyBalances` | میانگین موجودی حساب جاری ۱۲ ماه سال جاری قرارداد (US-B4) |
| Facility | `CompanyCancellations` | لغو قرارداد با مدال الزامی (تاریخ، دلیل، توضیح، نامه) — US-A5 و US-B6 |
| Facility | `BalanceDocuments` | مستندات پیوست میانگین موجودی (US-B5) |
| Facility | `Personnel` | پرسنل معرفی‌شدهٔ شرکت (US-E1..E3، D1) با وضعیت تأیید مدیر شرکت |
| Facility | `PersonnelHistory` | تاریخچهٔ وضعیت هر فرد با علت رد (US-E3) تا منابع انسانی ببیند چرا رد شده و دوباره ارسال کند |
| Facility | `PersonnelImports` | نتیجهٔ هر فایل اکسل/CSV بارگذاری گروهی (US-E2) با خطای هر ردیف |
| Facility | `LoanBatches` | چند درخواست هم‌طرح که با هم ثبت شدند (US-D3) |
| Facility | `LoanRequests` | درخواست وام یک نفر |
| Facility | `LoanRequestHistory` | تاریخچهٔ تصمیم‌های هر درخواست (چه کسی، چه زمانی، با چه دلیلی) |
| Facility | `LoanRequestDocuments` | پیوست تصمیم (نامه یا مستند تأیید/رد) برای هر درخواست |
| Facility | `Reasons` | دلایل داینامیک (لغو قرارداد، رد، حذف پرسنل، نوع مستند، عدم اعطا…) که ادمین در «اطلاعات پایه» ویرایش می‌کند (US-A2) |
| Facility | `Files` | فایل‌های آپلودی (تفاهم‌نامه، مستندات، نامه‌ها) |
| Facility | `ChangeLogs` | گزارش تغییرات شرکت/پرسنل/وام برای ادمین و بازگردانی عملیات (US-A4، Q16) |

## ۳. Identity — جدول‌های `dbo` (12 جدول)

**منشأ:** «موجود» یعنی جدول از قبل در پروژهٔ identityservice بوده و برای پنل گسترش یافته؛ «جدید» یعنی برای پنل ساخته شده.
نوع‌ها از دیتابیس محلی (ساخته‌شده با مدل EF و اسکریپت‌های 02..06) خوانده شده؛ در دیتابیس واقعی ممکن است طول ستون‌های موجود فرق کند.

### `PanelUser` — کاربر پنل

**منشأ:** موجود (توسعه در 02 و 06)

**دلیل ایجاد:** کاربران پنل مدیریت از کاربران بانکی جدا هستند. جدول موجود برای این پنل گسترش یافت: نام و کد کاربری و شعبه (ثبت‌کننده)، `PermissionVersion` تا هر تغییر دسترسی همهٔ نشست‌های کاربر را باطل کند، `RowVersion` برای ویرایش هم‌زمان، و زمان آخرین ورود.

| فیلد | نوع SQL | کلید | Null | پیش‌فرض | توضیح |
|---|---|---|---|---|---|
| `Id` | `int` | PK |  | Identity | شناسهٔ کاربر پنل |
| `PersonId` | `int` | FK, UQ |  |  | شخص حداقلی (Person)؛ تصمیم D3 |
| `UserName` | `nvarchar(450)` | UQ | ✓ |  | نام کاربری یکتا (۴ تا ۳۰ حرف لاتین) |
| `PasswordHash` | `nvarchar(max)` |  | ✓ |  | هش رمز (ذخیرهٔ رمز خام ممنوع) |
| `Email` | `nvarchar(256)` |  | ✓ |  | ایمیل (اختیاری؛ در فرم سند نیست) |
| `IsActive` | `bit` |  |  |  | غیرفعال ← ورود و نشست‌ها بسته می‌شود |
| `CreationTime` | `datetime2` |  |  |  | زمان ساخت |
| `FullName` | `nvarchar(60)` |  | ✓ |  | نام و نام خانوادگی |
| `UserCode` | `varchar(20)` | UQ | ✓ |  | کد کاربری (یکتا، اختیاری) |
| `BranchCode` | `nvarchar(50)` |  | ✓ |  | کد شعبهٔ کاربر (پروفایل و «ثبت‌کننده»؛ دامنهٔ دسترسی از PanelUserRole می‌آید) |
| `BranchName` | `nvarchar(100)` |  | ✓ |  | نام شعبه |
| `PermissionVersion` | `int` |  |  | 1 | با هر تغییر نقش/مجوز +۱ می‌شود؛ نشست با نسخهٔ قدیمی 401 می‌گیرد |
| `LastPermissionChangeAt` | `datetime2` |  | ✓ |  | زمان آخرین تغییر دسترسی |
| `LastLoginAt` | `datetime2` |  | ✓ |  | زمان آخرین ورود موفق |
| `UpdatedAt` | `datetime2` |  | ✓ |  | زمان آخرین ویرایش |
| `UpdatedByPanelUserId` | `int` |  | ✓ |  | ویرایش‌کننده |
| `RowVersion` | `timestamp` |  | ✓ |  | نسخهٔ هم‌زمانی (در API: rowVersion) |

**کلید خارجی:** `PersonId` → `Person.Id` (Cascade)

**ارجاع‌دهنده:** `ActiveToken`، `PanelUserPermission`، `PanelUserRole`

### `Role` — نقش و گروه

**منشأ:** موجود (توسعه در 02)

**دلیل ایجاد:** نقش‌ها (ادمین، شعبهٔ دیجیتال، کاربر شعبه، مدیر شرکت، منابع انسانی) و گروه‌ها در یک جدول با `Kind`. `AllowedScopeType` می‌گوید نقش را در کدام دامنه می‌شود داد (سراسری/شعبه/شرکت)؛ نقش سیستمی قابل غیرفعال‌سازی نیست.

| فیلد | نوع SQL | کلید | Null | پیش‌فرض | توضیح |
|---|---|---|---|---|---|
| `Id` | `int` | PK |  | Identity | شناسهٔ نقش |
| `Title` | `nvarchar(450)` |  | ✓ |  | عنوان لاتین (یکتا به‌ازای Kind) |
| `PersianTitle` | `nvarchar(max)` |  | ✓ |  | عنوان فارسی |
| `IsActive` | `bit` |  |  |  | فعال؟ |
| `Description` | `nvarchar(max)` |  | ✓ |  | توضیح |
| `CreatedAt` | `datetime2` |  | ✓ |  | زمان ساخت |
| `CreatedByPanelUserId` | `int` |  | ✓ |  | سازنده |
| `Kind` | `int` |  |  |  | ۰ نقش، ۱ گروه |
| `AllowedScopeType` | `tinyint` |  |  |  | دامنهٔ مجاز انتساب: ۰ سراسری، ۱ شعبه، ۲ شرکت |
| `IsSystem` | `bit` |  |  |  | نقش سیستمی (غیرقابل حذف/غیرفعال) |
| `UpdatedAt` | `datetime2` |  | ✓ |  | زمان ویرایش |
| `UpdatedByPanelUserId` | `int` |  | ✓ |  | ویرایش‌کننده |
| `RowVersion` | `timestamp` |  | ✓ |  | نسخهٔ هم‌زمانی |

**ارجاع‌دهنده:** `PanelUserRole`، `RolePanelMenu`، `RolePermission`

### `PanelUserRole` — انتساب نقش به کاربر

**منشأ:** موجود (توسعه در 02)

**دلیل ایجاد:** یک کاربر می‌تواند یک نقش را در چند دامنه داشته باشد (مثلاً دو شعبه)، پس انتساب «همراه دامنه» ذخیره می‌شود. ایندکس یکتای قدیمی (کاربر، نقش) برای همین حذف و به (کاربر، نقش، دامنه) تبدیل شد.

| فیلد | نوع SQL | کلید | Null | پیش‌فرض | توضیح |
|---|---|---|---|---|---|
| `Id` | `int` | PK |  | Identity | شناسه |
| `PanelUserId` | `int` | FK |  |  | کاربر |
| `RoleId` | `int` | FK |  |  | نقش |
| `ScopeType` | `tinyint` |  |  |  | ۰ سراسری، ۱ شعبه، ۲ شرکت |
| `ScopeId` | `varchar(50)` |  | ✓ |  | کد شعبه یا شناسهٔ شرکت؛ برای سراسری خالی (CHECK) |
| `CreatedAt` | `datetime2` |  |  |  | زمان انتساب |
| `CreatedByPanelUserId` | `int` |  | ✓ |  | انتساب‌دهنده |

**کلید خارجی:** `PanelUserId` → `PanelUser.Id` (Cascade)، `RoleId` → `Role.Id` (Cascade)

### `Permission` — کاتالوگ مجوزها

**منشأ:** جدید (03)

**دلیل ایجاد:** مجوزها قبلاً از روی منو حدس زده می‌شدند. حالا هر دکمه/عملیات یک «کلید» مستقل از منو دارد (مثل `facility.companies.create`) تا دسترسی در سرور اعمال شود و فرانت دکمه را فقط با کلید نشان دهد. Facility و Identity هر دو از همین کاتالوگ می‌خوانند.

| فیلد | نوع SQL | کلید | Null | پیش‌فرض | توضیح |
|---|---|---|---|---|---|
| `Id` | `int` | PK |  | Identity | شناسه |
| `Key` | `varchar(150)` | UQ |  |  | کلید یکتا، حروف کوچک (مثلاً `admin.users.write`) |
| `ServiceName` | `varchar(30)` |  |  |  | سرویس مالک: admin یا facility |
| `ParentId` | `int` | FK | ✓ |  | والد در درخت چک‌باکس |
| `Kind` | `tinyint` |  |  |  | ۰ گروه، ۱ مشاهده، ۲ عملیات |
| `Title` | `nvarchar(150)` |  |  |  | عنوان فارسی |
| `Description` | `nvarchar(500)` |  | ✓ |  | توضیح |
| `SortOrder` | `int` |  |  |  | ترتیب نمایش |
| `IsActive` | `bit` |  |  |  | مجوز غیرفعال قابل انتخاب نیست |
| `CreatedAt` | `datetime2` |  |  |  | زمان ساخت |

**کلید خارجی:** `ParentId` → `Permission.Id`

**ارجاع‌دهنده:** `PanelMenu`، `PanelUserPermission`، `Permission`، `RolePermission`

### `RolePermission` — مجوزهای نقش

**منشأ:** جدید (03)

**دلیل ایجاد:** چک‌باکس‌های هر نقش (جایگزین RolePanelMenu). با تغییر آن، `PermissionVersion` همهٔ کاربران آن نقش بالا می‌رود.

| فیلد | نوع SQL | کلید | Null | پیش‌فرض | توضیح |
|---|---|---|---|---|---|
| `Id` | `int` | PK |  | Identity | شناسه |
| `RoleId` | `int` | FK |  |  | نقش |
| `PermissionId` | `int` | FK |  |  | مجوز |
| `CreatedAt` | `datetime2` |  |  |  | زمان |
| `CreatedByPanelUserId` | `int` |  | ✓ |  | تغییردهنده |

**کلید خارجی:** `RoleId` → `Role.Id` (Cascade)، `PermissionId` → `Permission.Id`

### `PanelUserPermission` — استثنای مجوز کاربر

**منشأ:** جدید (03)

**دلیل ایجاد:** گاهی یک کاربر باید یک دسترسی بیشتر یا کمتر از نقشش داشته باشد (US-A3). اینجا «اعطا» یا «سلب» دامنه‌دار ذخیره می‌شود؛ سلب بر نقش غلبه می‌کند.

| فیلد | نوع SQL | کلید | Null | پیش‌فرض | توضیح |
|---|---|---|---|---|---|
| `Id` | `int` | PK |  | Identity | شناسه |
| `PanelUserId` | `int` | FK |  |  | کاربر |
| `PermissionId` | `int` | FK |  |  | مجوز |
| `Effect` | `tinyint` |  |  |  | ۱ اعطا، ۲ سلب |
| `ScopeType` | `tinyint` |  |  |  | ۰ سراسری، ۱ شعبه، ۲ شرکت |
| `ScopeId` | `varchar(50)` |  | ✓ |  | کد شعبه/شناسهٔ شرکت؛ برای سراسری خالی |
| `CreatedAt` | `datetime2` |  |  |  | زمان |
| `CreatedByPanelUserId` | `int` |  | ✓ |  | ثبت‌کننده |

**کلید خارجی:** `PanelUserId` → `PanelUser.Id` (Cascade)، `PermissionId` → `Permission.Id`

### `PanelMenu` — منوی پنل

**منشأ:** موجود (توسعه در 02)

**دلیل ایجاد:** تب‌های پنل. حالا فقط برای نمایش است و هر منو با `RequiredPermissionId` به یک مجوز وصل می‌شود؛ `MainMenu` فقط منوهای مجاز کاربر را برمی‌گرداند.

| فیلد | نوع SQL | کلید | Null | پیش‌فرض | توضیح |
|---|---|---|---|---|---|
| `Id` | `int` | PK |  | Identity | شناسه |
| `ParentId` | `int` | FK | ✓ |  | منوی والد |
| `Title` | `nvarchar(max)` |  | ✓ |  | عنوان فارسی |
| `EnTitle` | `nvarchar(max)` |  | ✓ |  | عنوان انگلیسی |
| `Url` | `nvarchar(max)` |  | ✓ |  | آدرس صفحه (مثلاً /companies) |
| `IconName` | `nvarchar(max)` |  | ✓ |  | نام آیکون |
| `ActionName` | `nvarchar(max)` |  | ✓ |  | قدیمی |
| `ControllerName` | `nvarchar(max)` |  | ✓ |  | قدیمی |
| `IsRootMenu` | `bit` |  |  |  | منوی ریشه؟ |
| `IsInternalMenu` | `bit` |  |  |  | منوی داخلی؟ |
| `CreationTime` | `datetime2` |  |  |  | زمان ساخت |
| `IsActive` | `bit` |  |  |  | فعال؟ |
| `Description` | `nvarchar(max)` |  | ✓ |  | توضیح |
| `RequiredPermissionId` | `int` | FK | ✓ |  | مجوز لازم برای دیدن منو |
| `SortOrder` | `int` |  |  |  | ترتیب نمایش |

**کلید خارجی:** `ParentId` → `PanelMenu.Id`، `RequiredPermissionId` → `Permission.Id`

**ارجاع‌دهنده:** `PanelMenu`، `RolePanelMenu`

### `RolePanelMenu` — نقش ← منو (قدیمی)

**منشأ:** موجود، جایگزین‌شده

**دلیل ایجاد:** مدل قدیمی دسترسی بر پایهٔ منو. با `RolePermission` جایگزین شد و فقط برای سازگاری و Claimهای توکن باقی است.

| فیلد | نوع SQL | کلید | Null | پیش‌فرض | توضیح |
|---|---|---|---|---|---|
| `Id` | `int` | PK |  | Identity | شناسه |
| `RoleId` | `int` | FK |  |  | نقش |
| `PanelMenuId` | `int` | FK |  |  | منو |

**کلید خارجی:** `RoleId` → `Role.Id` (Cascade)، `PanelMenuId` → `PanelMenu.Id` (Cascade)

### `ActiveToken` — توکن‌های فعال

**منشأ:** موجود (توسعه در 02)

**دلیل ایجاد:** نشست هر ورود. ستون‌های جدید نشست را به کاربر پنل و نسخهٔ مجوز او وصل می‌کنند تا «تغییر دسترسی ← 401 فوری»، «غیرفعال‌سازی» و «خروج اجباری» ممکن شود.

| فیلد | نوع SQL | کلید | Null | پیش‌فرض | توضیح |
|---|---|---|---|---|---|
| `Id` | `int` | PK |  | Identity | شناسه |
| `Token` | `nvarchar(max)` |  | ✓ |  | توکن JWT |
| `MobileNumber` | `nvarchar(20)` |  | ✓ |  | موبایل (کاربران قدیمی) |
| `DeviceInfo` | `nvarchar(200)` |  | ✓ |  | اطلاعات دستگاه |
| `Version` | `nvarchar(50)` |  | ✓ |  | نسخهٔ برنامه |
| `Ip` | `nvarchar(50)` |  | ✓ |  | آدرس IP |
| `TimeStamp` | `bigint` |  | ✓ |  | زمان انقضا (میلی‌ثانیه یونیکس) |
| `PanelUserId` | `int` | FK | ✓ |  | کاربر پنل |
| `SessionId` | `uniqueidentifier` | UQ | ✓ |  | شناسهٔ نشست |
| `PermissionVersion` | `int` |  | ✓ |  | نسخهٔ مجوز هنگام ورود؛ ناهمخوان ← نشست باطل |
| `RevokedAt` | `datetime2` |  | ✓ |  | زمان ابطال |
| `RevokeReason` | `varchar(50)` |  | ✓ |  | علت ابطال (خروج، تغییر دسترسی، غیرفعال‌سازی…) |

**کلید خارجی:** `PanelUserId` → `PanelUser.Id`

### `PanelSecurityAuditLog` — لاگ امنیتی

**منشأ:** جدید (03)

**دلیل ایجاد:** گزارش تغییرات کاربران و دسترسی‌ها (R10): ورود موفق/ناموفق، ساخت و ویرایش کاربر، تغییر نقش و مجوز، بازنشانی رمز. فقط INSERT (بدون ویرایش/حذف)، با JSON قبل و بعد.

| فیلد | نوع SQL | کلید | Null | پیش‌فرض | توضیح |
|---|---|---|---|---|---|
| `Id` | `bigint` | PK |  | Identity | شناسه |
| `EventId` | `uniqueidentifier` | UQ |  |  | شناسهٔ یکتای رویداد |
| `Action` | `varchar(60)` |  |  |  | نوع رویداد (مثل `User.Created`، `Login.Succeeded`) |
| `ActorPanelUserId` | `int` |  | ✓ |  | انجام‌دهنده |
| `TargetType` | `varchar(60)` |  |  |  | نوع هدف (PanelUser، Role…) |
| `TargetId` | `varchar(50)` |  | ✓ |  | شناسهٔ هدف |
| `BeforeJson` | `nvarchar(max)` |  | ✓ |  | وضعیت قبل (JSON) |
| `AfterJson` | `nvarchar(max)` |  | ✓ |  | وضعیت بعد (JSON) |
| `Ip` | `varchar(45)` |  | ✓ |  | آدرس IP |
| `UserAgent` | `nvarchar(300)` |  | ✓ |  | مرورگر/کلاینت |
| `CreatedAt` | `datetime2` |  |  |  | زمان رویداد |

### `OutboxMessage` — صف رویداد (Outbox)

**منشأ:** جدید (03)

**دلیل ایجاد:** رویدادهای Identity (مثل تغییر دسترسی) برای مصرف سرویس‌های دیگر داخل همان تراکنش ذخیره می‌شوند. ⚠ Worker صف هنوز نوشته نشده.

| فیلد | نوع SQL | کلید | Null | پیش‌فرض | توضیح |
|---|---|---|---|---|---|
| `Id` | `bigint` | PK |  | Identity | شناسه |
| `EventId` | `uniqueidentifier` | UQ |  |  | شناسهٔ یکتای رویداد |
| `Type` | `varchar(60)` |  |  |  | نوع رویداد |
| `Payload` | `nvarchar(max)` |  | ✓ |  | محتوا (JSON) |
| `OccurredAt` | `datetime2` |  |  |  | زمان وقوع |
| `ProcessedAt` | `datetime2` |  | ✓ |  | زمان پردازش (خالی = در انتظار) |
| `Attempts` | `int` |  |  |  | تعداد تلاش |
| `LastError` | `nvarchar(1000)` |  | ✓ |  | آخرین خطا |

### `Person` — شخص

**منشأ:** موجود

**دلیل ایجاد:** هویت حداقلی که هر کاربر پنل به آن وصل است (تصمیم D3: آیا کاربر پنل باید Person داشته باشد).

| فیلد | نوع SQL | کلید | Null | پیش‌فرض | توضیح |
|---|---|---|---|---|---|
| `Id` | `int` | PK |  | Identity | شناسه |
| `FirstName` | `nvarchar(max)` |  | ✓ |  | نام |
| `LastName` | `nvarchar(max)` |  | ✓ |  | نام خانوادگی |
| `MobileNumber` | `nvarchar(max)` |  | ✓ |  | موبایل |
| `CreationTime` | `datetime2` |  |  |  | زمان ساخت |

**ارجاع‌دهنده:** `PanelUser`

## ۴. Facility — جدول‌های `panel` (18 جدول)

نمودار ER کامل، همهٔ کلیدهای خارجی و قواعد Domain: [`Facility-ER.md`](../facilityservice/docs/Facility-ER.md).

#### گروه: اطلاعات پایه

صفحهٔ اول نمونهٔ پنل

### `Schemes` — طرح کلان

**دلیل ایجاد:** پنل برای چند طرح کلان (نگین میثاق، شجره طیبه، هم‌پیمان، …) ساخته شده؛ شرکت‌ها و تنظیمات زیر یک طرح قرار می‌گیرند.

**خلاصه در مدل:** نگین میثاق، شجره طیبه، هم‌پیمان، …

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `Id` | `int` | PK |  | شناسهٔ طرح (Identity) |
| `Code` | `nvarchar(30)` | UK |  | کد یکتا؛ مثلاً NEGIN |
| `Title` | `nvarchar(100)` |  |  | نام طرح |
| `IsActive` | `bit` |  |  | فعال/غیرفعال |

**ارجاع‌دهنده:** `SchemeSettings`، `Companies`

### `SchemeSettings` — اطلاعات پایهٔ طرح

**دلیل ایجاد:** فرم «اطلاعات پایهٔ طرح» (US-A2): نرخ‌ها، ضریب حقوق سپه، مدت قرارداد، سقف طرح، مهلت‌ها. فرمول اعتبار و قواعد وام از اینجا می‌آید؛ نسخه‌دار تا ویرایش هم‌زمان ادمین‌ها رد شود.

**خلاصه در مدل:** همان فرم صفحهٔ اول نمونه (دکمهٔ «ذخیره تنظیمات پایه»)

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `SchemeId` | `int` | PK, FK |  | شناسهٔ طرح (۱ به ۱ با Schemes) |
| `ContractTypes` | `varchar(50)` |  |  | انواع عقد مجاز، JSON: [1,2] |
| `QardHasanRate` | `decimal(5,2)` |  |  | نرخ قرض‌الحسنه (درصد) — bQarz؛ روی همهٔ طرح‌های قرض‌الحسنه |
| `MurabahaRates` | `varchar(200)` |  |  | نرخ‌های مرابحه، JSON: [5,10,15,20,23] |
| `RepaymentTermsMonths` | `varchar(200)` |  |  | مدت‌های بازپرداخت (ماه)، JSON |
| `SalaryFromSepahMultiplierYes` | `decimal(5,2)` |  |  | ضریب دریافت حقوق از سپه — بله (۱٫۱) |
| `SalaryFromSepahMultiplierNo` | `decimal(5,2)` |  |  | ضریب دریافت حقوق از سپه — خیر (۱) |
| `ContractDurationMonths` | `int` |  |  | مدت قرارداد (ماه، ۱ تا ۱۲۰) |
| `GraceMonthsAfterExpiry` | `int` |  |  | مهلت استفاده از مانده پس از انقضا (ماه) |
| `MaxPlansPerCompany` | `int` |  |  | حداکثر طرح قابل انتخاب برای هر شرکت (۱ تا ۱۰) |
| `PersonnelIntroductionDelayMonths` | `int` |  |  | مهلت مجاز شدن معرفی پرسنل پس از انعقاد (ماه) |
| `WaitingPeriodDays` | `int` |  |  | دورهٔ انتظار معرفی به بانک (روز) |
| `DigitalApprovalEnabled` | `bit` |  |  | مرحلهٔ تأیید شعبهٔ دیجیتال فعال است؟ |
| `Version` | `int` |  |  | نسخهٔ همزمانی؛ با هر تغییر +۱ (در API: rowVersion) |

**مرجع:** `SchemeId` → `Schemes`

**ارجاع‌دهنده:** `SchemePlans`

### `SchemePlans` — طرح قابل انتخاب

**دلیل ایجاد:** «جدول درصد قابل استفاده» (نوع عقد × نرخ × مدت)؛ ۳۰ طرح که شرکت از بین آن‌ها انتخاب می‌کند و اعتبار هر ماه از درصدشان محاسبه می‌شود.

**خلاصه در مدل:** هر ردیف «جدول درصد قابل استفاده»؛ ۳۰ طرح در نمونه

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `Id` | `int` | PK |  | شناسهٔ طرح؛ بعد از ویرایش اطلاعات پایه ثابت می‌ماند |
| `SchemeId` | `int` | FK, UK |  | طرح کلان |
| `ContractType` | `tinyint` | UK |  | ۱ قرض‌الحسنه، ۲ مرابحه |
| `Rate` | `decimal(5,2)` | UK |  | نرخ (درصد) |
| `TermMonths` | `int` | UK |  | مدت بازپرداخت (ماه) |
| `UsablePercent` | `decimal(5,2)` |  |  | درصد قابل استفاده از مجموع میانگین |
| `IsActive` | `bit` |  |  | ردیف حذف‌شده از جدول غیرفعال می‌شود، نه پاک |

**مرجع:** `SchemeId` → `SchemeSettings`

**ارجاع‌دهنده:** `CompanyPlans`، `LoanBatches`، `LoanRequests`


#### گروه: شرکت

تب مدیریت شرکت‌ها

### `Companies` — شرکت

**دلیل ایجاد:** شرکت‌های طرف تفاهم‌نامه (US-B1..B6). دامنهٔ دسترسی کاربر شعبه با `BranchCode` و نقش‌های شرکت با `Id` اعمال می‌شود؛ حذف نرم تا ردپا بماند.

**خلاصه در مدل:** شرکت طرف تفاهم‌نامه؛ حذف نرم

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `Id` | `bigint` | PK |  | شناسهٔ شرکت (در Identity = ScopeId دامنهٔ شرکت) |
| `SchemeId` | `int` | FK |  | طرح کلان |
| `Name` | `nvarchar(100)` |  |  | نام شرکت (فارسی، ۳ تا ۱۰۰) |
| `NationalId` | `varchar(11)` | IX |  | شناسهٔ ملی ۱۱ رقمی؛ بین شرکت‌های حذف‌نشده یکتا |
| `AgreementNumber` | `nvarchar(50)` |  |  | شمارهٔ تفاهم‌نامه |
| `AccountNumber` | `varchar(24)` |  |  | شمارهٔ حساب جاری (۸ تا ۲۴ رقم) |
| `ContractDate` | `date` |  |  | تاریخ انعقاد قرارداد |
| `AccountOpeningDate` | `date` |  |  | افتتاح حساب سپرده؛ روزِ ماهش = روز مجاز انتقال اعتبار |
| `SalaryFromSepah` | `bit` |  |  | حقوق پرسنل از بانک سپه؟ |
| `BranchCode` | `varchar(50)` | IX |  | شعبهٔ شرکت (دامنهٔ کاربر شعبه) |
| `Status` | `tinyint` |  |  | ۱ فعال، ۲ لغو قرارداد، ۳ منقضی، ۴ حذف‌شده |
| `Registrar` | `nvarchar(400)` |  |  | عکس فوری کاربر (JSON): شناسه، نام، کد کاربر، نام و کد شعبه |
| `CreatedAt` | `datetime2` |  |  | زمان ثبت |
| `AgreementFileId` | `bigint` | FK | ✓ | فایل تفاهم‌نامه |
| `DeletedAt` | `datetime2` |  | ✓ | زمان حذف نرم |
| `DeleteDescription` | `nvarchar(500)` |  | ✓ | توضیح حذف |
| `BalancesVersion` | `int` |  |  | نسخهٔ جدای جدول میانگین‌ها |
| `Version` | `int` |  |  | نسخهٔ همزمانی؛ با هر تغییر +۱ (در API: rowVersion) |

**مرجع:** `AgreementFileId` → `Files`، `SchemeId` → `Schemes`

**ارجاع‌دهنده:** `CompanyPlans`، `MonthlyBalances`، `CompanyCancellations`، `BalanceDocuments`، `Personnel`، `PersonnelImports`، `LoanBatches`، `LoanRequests`، `ChangeLogs`

### `CompanyPlans` — طرح‌های تفاهم‌نامه

**دلیل ایجاد:** هر شرکت چند طرح (تا سقف «حداکثر طرح هر شرکت») انتخاب می‌کند؛ رابطهٔ چند-به-چند شرکت ↔ طرح.

**خلاصه در مدل:** جدول واسط شرکت ↔ طرح (چند به چند)

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `CompanyId` | `bigint` | PK, FK |  | شرکت |
| `PlanId` | `int` | PK, FK |  | طرح |

**مرجع:** `CompanyId` → `Companies`، `PlanId` → `SchemePlans`

### `MonthlyBalances` — میانگین موجودی ماهانه

**دلیل ایجاد:** میانگین موجودی حساب جاری ۱۲ ماه سال جاری قرارداد (US-B4)؛ مبنای محاسبهٔ اعتبار هر ماه.

**خلاصه در مدل:** ۱۲ ماه سال جاری قرارداد (US-B4)

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `CompanyId` | `bigint` | PK, FK |  | شرکت |
| `Month` | `varchar(7)` | PK |  | ماه شمسی، مثل 1405/07 |
| `Amount` | `bigint` |  |  | میانگین موجودی (ریال) |
| `EditedBy` | `nvarchar(400)` |  |  | عکس فوری کاربر (JSON): شناسه، نام، کد کاربر، نام و کد شعبه |
| `EditedAt` | `datetime2` |  |  | زمان ثبت/ویرایش |

**مرجع:** `CompanyId` → `Companies`

### `CompanyCancellations` — لغو قرارداد

**دلیل ایجاد:** لغو قرارداد با مدال الزامی (تاریخ، دلیل، توضیح، نامه) — US-A5 و US-B6؛ برای هر شرکت حداکثر یکی.

**خلاصه در مدل:** مدال لغو (US-B6)؛ حداکثر یکی برای هر شرکت

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `CompanyId` | `bigint` | PK, FK |  | شرکت (۱ به ۰..۱) |
| `CancelDate` | `date` |  |  | تاریخ لغو (۱۴۰۵/۰۱/۰۱ تا امروز) |
| `ReasonId` | `int` | FK |  | دلیل از فهرست (نوع ۱) |
| `ReasonTitle` | `nvarchar(100)` |  |  | عنوان دلیل در لحظهٔ لغو |
| `Description` | `nvarchar(1000)` |  |  | توضیح (۵ تا ۱۰۰۰) |
| `LetterFileId` | `bigint` | FK |  | فایل نامهٔ لغو (الزامی) |
| `CancelledBy` | `nvarchar(400)` |  |  | عکس فوری کاربر (JSON): شناسه، نام، کد کاربر، نام و کد شعبه |
| `CancelledAt` | `datetime2` |  |  | زمان ثبت لغو |

**مرجع:** `CompanyId` → `Companies`، `LetterFileId` → `Files`، `ReasonId` → `Reasons`

### `BalanceDocuments` — مستند میانگین موجودی

**دلیل ایجاد:** مستندات پیوست میانگین موجودی (US-B5)؛ حذف فقط ادمین.

**خلاصه در مدل:** US-B5؛ حذف فقط ادمین

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `Id` | `bigint` | PK |  | شناسه |
| `CompanyId` | `bigint` | FK |  | شرکت |
| `Month` | `varchar(7)` | IX | ✓ | ماه مربوط (اختیاری) |
| `DocumentTypeId` | `int` | FK |  | نوع مستند (دلیل نوع ۶: بنکو، نامه، …) |
| `Description` | `nvarchar(500)` |  | ✓ | توضیح |
| `FileId` | `bigint` | FK |  | فایل |

**مرجع:** `CompanyId` → `Companies`، `DocumentTypeId` → `Reasons`، `FileId` → `Files`


#### گروه: پرسنل

تب پرسنل شرکت

### `Personnel` — پرسنل

**دلیل ایجاد:** پرسنل معرفی‌شدهٔ شرکت (US-E1..E3، D1) با وضعیت تأیید مدیر شرکت؛ بعد از استفاده در وام قفل می‌شود.

**خلاصه در مدل:** افراد معرفی‌شدهٔ شرکت؛ قفل پس از استفاده در وام

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `Id` | `bigint` | PK |  | شناسه |
| `CompanyId` | `bigint` | FK |  | شرکت |
| `Priority` | `int` | IX |  | اولویت تخصیص (۱ تا ۹۹۹) |
| `FullName` | `nvarchar(60)` |  |  | نام و نام خانوادگی |
| `NationalCode` | `varchar(10)` | IX |  | کد ملی؛ در هر شرکت یکتا |
| `Mobile` | `varchar(11)` |  |  | موبایل (۰۹…) |
| `PersonnelCode` | `varchar(20)` |  |  | کد پرسنلی |
| `HireDate` | `date` |  |  | تاریخ استخدام (آینده ممنوع) |
| `Status` | `tinyint` | IX |  | ۱ در انتظار مدیر، ۲ تأییدشده، ۳ ردشده، ۴ حذف‌شده |
| `RejectReason` | `nvarchar(200)` |  | ✓ | علت رد |
| `CreatedAt` | `datetime2` |  |  | زمان معرفی |
| `DecidedAt` | `datetime2` |  | ✓ | زمان تصمیم مدیر |
| `Registrar` | `nvarchar(400)` |  |  | عکس فوری کاربر (JSON): شناسه، نام، کد کاربر، نام و کد شعبه |
| `ImportBatchId` | `bigint` | FK | ✓ | اگر از فایل اکسل آمده |
| `DeleteDescription` | `nvarchar(500)` |  | ✓ | توضیح حذف |
| `DeleteFileId` | `bigint` | FK | ✓ | فایل مستند حذف |
| `Version` | `int` |  |  | نسخهٔ همزمانی؛ با هر تغییر +۱ (در API: rowVersion) |

**مرجع:** `CompanyId` → `Companies`، `DeleteFileId` → `Files`، `ImportBatchId` → `PersonnelImports`

**ارجاع‌دهنده:** `PersonnelHistory`، `LoanRequests`

### `PersonnelHistory` — تاریخچهٔ وضعیت پرسنل

**دلیل ایجاد:** تاریخچهٔ وضعیت هر فرد با علت رد (US-E3) تا منابع انسانی ببیند چرا رد شده و دوباره ارسال کند.

**خلاصه در مدل:** US-E3: وضعیت‌ها با تاریخ و ساعت

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `Id` | `bigint` | PK |  | شناسه |
| `PersonnelId` | `bigint` | FK |  | پرسنل |
| `From` | `tinyint` |  | ✓ | وضعیت قبلی |
| `To` | `tinyint` |  |  | وضعیت جدید |
| `Reason` | `nvarchar(200)` |  | ✓ | دلیل |
| `Description` | `nvarchar(1000)` |  | ✓ | توضیح |
| `By` | `nvarchar(400)` |  |  | عکس فوری کاربر (JSON): شناسه، نام، کد کاربر، نام و کد شعبه |
| `At` | `datetime2` |  |  | زمان |

**مرجع:** `PersonnelId` → `Personnel`

### `PersonnelImports` — بارگذاری گروهی پرسنل

**دلیل ایجاد:** نتیجهٔ هر فایل اکسل/CSV بارگذاری گروهی (US-E2) با خطای هر ردیف.

**خلاصه در مدل:** نتیجهٔ هر فایل اکسل/CSV (US-E2)

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `Id` | `bigint` | PK |  | شناسه |
| `CompanyId` | `bigint` | FK |  | شرکت |
| `FileName` | `nvarchar(260)` |  |  | نام فایل |
| `TotalRows` | `int` |  |  | تعداد ردیف |
| `Accepted` | `int` |  |  | ثبت‌شده |
| `Rejected` | `int` |  |  | ردشده |
| `ErrorsJson` | `nvarchar(max)` |  |  | خطای هر ردیف: [{row, column, message}] |
| `Registrar` | `nvarchar(400)` |  |  | عکس فوری کاربر (JSON): شناسه، نام، کد کاربر، نام و کد شعبه |
| `CreatedAt` | `datetime2` |  |  | زمان |

**مرجع:** `CompanyId` → `Companies`

**ارجاع‌دهنده:** `Personnel`


#### گروه: وام

تخصیص وام و تأییدها

### `LoanBatches` — ثبت تخصیص وام

**دلیل ایجاد:** چند درخواست هم‌طرح که با هم ثبت شدند (US-D3)؛ برای افزودن/حذف عضو و لغو یکجا.

**خلاصه در مدل:** چند درخواست هم‌طرح که با هم ثبت شدند (US-D3)

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `Id` | `bigint` | PK |  | شناسهٔ ثبت |
| `CompanyId` | `bigint` | FK |  | شرکت |
| `PlanId` | `int` | FK |  | طرح |
| `Mode` | `tinyint` |  |  | ۱ مبلغ یکسان، ۲ مبلغ جدا برای هر نفر |
| `BaseDate` | `date` |  |  | تاریخ مبنا (فقط یک ماه گذشته) |
| `Description` | `nvarchar(1000)` |  | ✓ | توضیح |
| `Registrar` | `nvarchar(400)` |  |  | عکس فوری کاربر (JSON): شناسه، نام، کد کاربر، نام و کد شعبه |
| `CreatedAt` | `datetime2` |  |  | زمان ثبت |
| `BranchCode` | `varchar(50)` |  |  | کپی شعبهٔ شرکت |

**مرجع:** `CompanyId` → `Companies`، `PlanId` → `SchemePlans`

**ارجاع‌دهنده:** `LoanRequests`

### `LoanRequests` — درخواست وام

**دلیل ایجاد:** درخواست وام یک نفر؛ جریان چندمرحله‌ای: مدیر شرکت ← اعتبارات ← (اختیاری) شعبهٔ دیجیتال ← تأیید. دامنهٔ شعبه/شرکت روی آن اعمال می‌شود.

**خلاصه در مدل:** درخواست یک نفر؛ جریان تأیید چندمرحله‌ای

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `Id` | `bigint` | PK |  | شناسهٔ درخواست |
| `BatchId` | `bigint` | FK |  | ثبت |
| `CompanyId` | `bigint` | FK |  | شرکت (کپی از ثبت) |
| `BranchCode` | `varchar(50)` | IX |  | کپی شعبهٔ شرکت، برای فیلتر دامنه بدون Join |
| `PersonnelId` | `bigint` | FK |  | پرسنل |
| `PlanId` | `int` | FK |  | طرح (کپی از ثبت) |
| `Amount` | `bigint` |  |  | مبلغ (۱۰ میلیون تا ۴ میلیارد ریال) |
| `PaymentOrder` | `int` |  |  | ترتیب پرداخت (پیش‌فرض اولویت پرسنل) |
| `CreatedAt` | `datetime2` |  |  | زمان ثبت |
| `DecidedAt` | `datetime2` |  | ✓ | زمان آخرین تصمیم |
| `Status` | `tinyint` | IX |  | ۱ انتظار مدیر، ۲ رد مدیر، ۳ انتظار اعتبارات، ۴ رد اعتبارات، ۵ انتظار دیجیتال، ۶ رد دیجیتال، ۷ تأییدشده، ۸ لغوشده |
| `PostStage` | `tinyint` |  | ✓ | پس از تأیید: ۱ تشکیل پرونده، ۲ دریافت از امید بانک، ۳ دریافت در شعبه، ۴ عدم اعطای غیرحضوری |
| `Description` | `nvarchar(1200)` |  | ✓ | دلیل و توضیح رد/لغو |
| `Registrar` | `nvarchar(400)` |  |  | عکس فوری کاربر (JSON): شناسه، نام، کد کاربر، نام و کد شعبه |
| `Version` | `int` |  |  | نسخهٔ همزمانی؛ با هر تغییر +۱ (در API: rowVersion) |

**مرجع:** `BatchId` → `LoanBatches`، `CompanyId` → `Companies`، `PersonnelId` → `Personnel`، `PlanId` → `SchemePlans`

**ارجاع‌دهنده:** `LoanRequestHistory`، `LoanRequestDocuments`

### `LoanRequestHistory` — تاریخچهٔ تصمیم‌ها

**دلیل ایجاد:** تاریخچهٔ تصمیم‌های هر درخواست (چه کسی، چه زمانی، با چه دلیلی).

**خلاصه در مدل:** قاعدهٔ ۵: تاریخ، تصمیم‌گیرنده، وضعیت قبلی و جدید

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `Id` | `bigint` | PK |  | شناسه |
| `RequestId` | `bigint` | FK |  | درخواست |
| `From` | `tinyint` |  | ✓ | وضعیت قبلی |
| `To` | `tinyint` |  |  | وضعیت جدید |
| `Stage` | `tinyint` |  | ✓ | مرحلهٔ پس از تأیید (اگر تغییر مرحله بوده) |
| `Reason` | `nvarchar(200)` |  | ✓ | دلیل |
| `Description` | `nvarchar(1000)` |  | ✓ | توضیح |
| `By` | `nvarchar(400)` |  |  | عکس فوری کاربر (JSON): شناسه، نام، کد کاربر، نام و کد شعبه |
| `At` | `datetime2` |  |  | زمان |

**مرجع:** `RequestId` → `LoanRequests`

### `LoanRequestDocuments` — پیوست تصمیم

**دلیل ایجاد:** پیوست تصمیم (نامه یا مستند تأیید/رد) برای هر درخواست.

**خلاصه در مدل:** مصوبه/سند پیوست تصمیم اعتبارات

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `RequestId` | `bigint` | PK, FK |  | درخواست |
| `FileId` | `bigint` | PK, FK |  | فایل (یک فایل می‌تواند پیوست چند درخواست گروهی باشد) |

**مرجع:** `FileId` → `Files`، `RequestId` → `LoanRequests`


#### گروه: مشترک

فایل‌ها، دلایل و گزارش تغییرات

### `Reasons` — فهرست‌های داینامیک

**دلیل ایجاد:** دلایل داینامیک (لغو قرارداد، رد، حذف پرسنل، نوع مستند، عدم اعطا…) که ادمین در «اطلاعات پایه» ویرایش می‌کند (US-A2)؛ حذف نرم.

**خلاصه در مدل:** دلایل و انواع مستند؛ حذف نرم

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `Id` | `int` | PK |  | شناسه |
| `Type` | `tinyint` | IX |  | ۱ لغو قرارداد، ۲ رد وام، ۳ عدم اعطای غیرحضوری، ۴ لغو درخواست، ۵ رد پرسنل، ۶ نوع مستند |
| `Title` | `nvarchar(100)` |  |  | عنوان |
| `IsActive` | `bit` | IX |  | فعال |
| `SortOrder` | `int` | IX |  | ترتیب نمایش |

**ارجاع‌دهنده:** `CompanyCancellations`، `BalanceDocuments`

### `Files` — فایل

**دلیل ایجاد:** فایل‌های آپلودی (تفاهم‌نامه، مستندات، نامه‌ها). خود فایل در Minio/دیسک است و اینجا فقط مشخصات و مسیر ذخیره می‌شود.

**خلاصه در مدل:** متادیتای فایل؛ محتوا در Minio

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `Id` | `bigint` | PK |  | شناسه |
| `FileName` | `nvarchar(260)` |  |  | نام اصلی |
| `ContentType` | `nvarchar(150)` |  |  | نوع فایل |
| `Size` | `bigint` |  |  | حجم (بایت) |
| `StorageKey` | `nvarchar(300)` |  |  | کلید Minio: facility-panel/yyyy/MM/… |
| `UploadedAt` | `datetime2` |  |  | زمان بارگذاری |
| `UploadedBy` | `nvarchar(150)` |  |  | بارگذارکننده |

**ارجاع‌دهنده:** `Companies`، `CompanyCancellations`، `BalanceDocuments`، `Personnel`، `LoanRequestDocuments`

### `ChangeLogs` — گزارش تغییرات

**دلیل ایجاد:** گزارش تغییرات شرکت/پرسنل/وام برای ادمین و بازگردانی عملیات (US-A4، Q16)؛ فقط افزودنی.

**خلاصه در مدل:** US-A4: هر ثبت، ویرایش، لغو، حذف و تصمیم

| فیلد | نوع SQL | کلید | Null | توضیح |
|---|---|---|---|---|
| `Id` | `bigint` | PK |  | شناسه |
| `At` | `datetime2` | IX |  | زمان |
| `UserId` | `int` |  |  | کاربر پنل در Identity (بدون FK؛ سرویس دیگر) |
| `User` | `nvarchar(400)` |  |  | عکس فوری کاربر (JSON): شناسه، نام، کد کاربر، نام و کد شعبه |
| `Category` | `tinyint` |  |  | ۱ شرکت، ۲ پرسنل، ۳ وام، ۴ کاربر |
| `Action` | `nvarchar(100)` |  |  | عملیات |
| `Details` | `nvarchar(2000)` |  |  | جزئیات |
| `Before` | `nvarchar(max)` |  | ✓ | مقدار قبلی (JSON) |
| `After` | `nvarchar(max)` |  | ✓ | مقدار جدید (JSON) |
| `CompanyId` | `bigint` | FK | ✓ | شرکت؛ null = تغییر اطلاعات پایه |
| `BranchCode` | `varchar(50)` | IX | ✓ | شعبهٔ شرکت (فیلتر دامنه) |
| `RestoreKind` | `varchar(50)` |  | ✓ | balances یا personnel-delete |
| `RestorePayload` | `nvarchar(max)` |  | ✓ | دادهٔ لازم برای بازگردانی |
| `RestoredAt` | `datetime2` |  | ✓ | زمان بازگردانی |

**مرجع:** `CompanyId` → `Companies`
