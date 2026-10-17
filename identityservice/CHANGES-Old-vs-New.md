# IdentityService — Entityها: قدیم (Base) در برابر جدید

«قدیم» = Base (export پروژه، شاخهٔ `identityservice-base`)؛ «جدید» = شاخهٔ `v2`.
فقط Entityهای پنل ادمین Identity. هیچ ستون قدیمی حذف نشده؛ تغییرها افزودنی‌اند (اسکریپت‌های `Database/02..05`).

**منابع ارجاع:**
- **سند** = سند نیازمندی پنل (جدول‌ها، بخش‌ها، «معیار دسترسی»، «نکات تکمیلی»، User Storyها مثل US-A3)
- **R1..R11** = `Docs/AdminPanel-Requirements-Spec.md` (هر R خط «سند:» دارد)
- **§ و Q** = `Docs/AdminPanel-Matrix-Mapping.md` (§۱ وضعیت قدیم، §۳ ماتریس، §۴ منو، §۵ تصمیم‌های Q1..Q18)
- **D3..D6** = تصمیم‌های باز در `Docs/adminpanel-analysis.md`
- **فنی** = در سند نیست؛ برای امنیت یا درستی پیاده‌سازی

| Entity | وضعیت |
|---|---|
| `PanelUser` | ستون اضافه شد |
| `Role` | ستون اضافه شد |
| `PanelUserRole` | ستون اضافه شد (دامنه) |
| `PanelMenu` | ستون اضافه شد |
| `ActiveToken` | ستون اضافه شد |
| `RolePanelMenu` | دست‌نخورده؛ منسوخ برای منوی جدید |
| `Permission` | جدید |
| `RolePermission` | جدید |
| `PanelUserPermission` | جدید |
| `PanelSecurityAuditLog` | جدید |
| `OutboxMessage` | جدید (فقط جدول؛ استفاده نشده) |

---

## ۱. `PanelUser`

| فیلد | قدیم | جدید | برای چیه | بر اساس کدام سند |
|---|---|---|---|---|
| `Id, PersonId, UserName, PasswordHash, IsActive, CreationTime` | ✓ | همان | — | — |
| `PersonId` | الزامی | فعلاً الزامی | فرم کاربر کد ملی و موبایل ندارد؛ موقتاً Person خودکار ساخته می‌شود | R5، D3 (باز) |
| `Email` | الزامی (`null!`) و یکتا | **اختیاری** (`string?`) | فرم «تعریف کاربر» سند ایمیل ندارد؛ الزامی‌بودن ساخت کاربر را بلاک می‌کرد | R5 — نکات تکمیلی، جدول ۶.۹؛ D4 |
| `FullName` | — | جدید | فیلد «نام و نام خانوادگی کاربر» فرم | R5 — جدول ۶.۹ |
| `UserCode` | — | جدید، یکتا وقتی خالی نیست | فیلد «کد کاربر» فرم | R5 — جدول ۶.۹ |
| `BranchCode`, `BranchName` | — | جدید | شعبهٔ کاربر در فرم؛ مبنای دامنهٔ «شعبه» | R5 — جدول ۶.۹؛ R7 — بخش ۲.۲؛ D6 (منبع شعب باز) |
| `PermissionVersion` | — | جدید (int) | با هر تغییر دسترسی +۱ می‌شود؛ نشست‌های قبلی در درخواست بعد رد می‌شوند | R9 — معیار دسترسی ۶ |
| `LastPermissionChangeAt` | — | جدید | زمان آخرین تغییر دسترسی برای نمایش و لاگ | R9 — معیار دسترسی ۶ |
| `LastLoginAt` | — | جدید | آخرین ورود در فهرست کاربران | R1 — جدول ۶.۱؛ Figma فهرست کاربران |
| `UpdatedAt`, `UpdatedByPanelUserId` | — | جدید | چه کسی و کی کاربر را عوض کرد | R10 — بخش ۵.۸ |
| `RowVersion` | — | جدید | جلوگیری از ذخیرهٔ هم‌زمان دو ادمین (پاسخ ۴۰۹) | فنی (خطاهای مشترک Spec) |
| رفتار `Deactivate/Activate` | فقط `IsActive` | + بالا بردن `PermissionVersion` | کاربر غیرفعال فوراً خارج شود | R11 — ماتریس اولیهٔ سند؛ R9 |
| ایندکس `UK_PanelUser_Email` | یکتا | **حذف** | ایمیل اختیاری شد | R5، D4 |
| ایندکس `UX_PanelUser_UserCode` | — | جدید (filtered) | کد کاربر تکراری نشود | R5 — جدول ۶.۹ |

## ۲. `Role` (نقش و گروه، با `Kind`)

| فیلد | قدیم | جدید | برای چیه | بر اساس کدام سند |
|---|---|---|---|---|
| `Id, Title, PersianTitle, IsActive, Description, CreatedAt, CreatedByPanelUserId, Kind` | ✓ | همان | — | — |
| `AllowedScopeType` | — | جدید | هر نقش فقط با دامنهٔ مجاز خودش داده شود (کاربر شعبه ← شعبه، مدیر شرکت ← شرکت، ادمین ← سراسری) | R7 — بخش ۲.۲؛ Q13 (دامنهٔ منطقه نداریم) |
| `IsSystem` | — | جدید | ۵ نقش سند (`admin`, `digital_branch`, `branch_user`, `company_manager`, `company_hr`) حذف یا تغییر نام نشوند | Q18؛ ماتریس سند §۳ |
| `RolePermissions` (ناوبری) | — | جدید | ماتریس چک‌باکسی نقش ← مجوز | R4 — US-A3، نکات تکمیلی |
| `UpdatedAt`, `UpdatedByPanelUserId` | — | جدید | ثبت تغییر نقش در گزارش | R10 — بخش ۵.۸ |
| `RowVersion` | — | جدید | ذخیرهٔ هم‌زمان ماتریس (۴۰۹) | فنی |
| ایندکس `UX_Role_Title` | یکتا در کل جدول | **حذف** ← یکتا روی (`Kind`, `Title`) | نقش و گروه با یک نام بتوانند وجود داشته باشند (دو تب جدا) | Figma تب نقش/گروه؛ D1 |

## ۳. `PanelUserRole` (انتساب نقش به کاربر)

| فیلد | قدیم | جدید | برای چیه | بر اساس کدام سند |
|---|---|---|---|---|
| `Id, PanelUserId, RoleId` | ✓ | همان | — | — |
| `ScopeType` | — | جدید: ۰ سراسری، ۱ شعبه، ۲ شرکت | کاربر شعبه فقط دادهٔ شعبهٔ خودش، کاربر شرکت فقط شرکت خودش | R7 — بخش ۲.۲؛ §۱ («PanelUserRole دامنه ندارد») |
| `ScopeId` | — | جدید (کد شعبه یا شناسهٔ شرکت) | کدام شعبه/شرکت | R7 — بخش ۲.۲ |
| `CreatedAt`, `CreatedByPanelUserId` | — | جدید | چه کسی نقش را داد | R10 — بخش ۵.۸ |
| ایندکس `UX_PanelUserRole_PanelUserId_RoleOd` | یکتا (کاربر، نقش) | **حذف** ← `UX_PanelUserRole_User_Role_Scope` | یک نقش برای چند شعبه/شرکت قابل انتساب باشد | R7 — بخش ۲.۲ |

## ۴. `PanelMenu`

| فیلد | قدیم | جدید | برای چیه | بر اساس کدام سند |
|---|---|---|---|---|
| `Id, ParentId, Title, EnTitle, Url, IconName, …, IsActive, Description` | ✓ | همان | — | — |
| `RequiredPermissionId` | — | جدید (FK به `Permission`) | تب فقط وقتی دیده شود که کاربر مجوز «مشاهده»اش را دارد؛ تب غیرمجاز کاملاً مخفی | R2 — معیار دسترسی ۱؛ §۴ |
| `SortOrder` | — | جدید | ترتیب تب‌ها مثل سند/Figma | §۴؛ Figma |

## ۵. `RolePanelMenu`

| قدیم | جدید | برای چیه | بر اساس کدام سند |
|---|---|---|---|
| دسترسی = «نقش این منو را دارد» | **دست‌نخورده**؛ فقط `MainMenu` قدیمی از آن می‌خواند | دکمه‌ها کلید نداشتند و منو داخل JWT بود؛ جایش `RolePermission` آمد. بعد از رفتن فرانت به `PanelMenu` حذف‌شدنی است | §۱ (منو از RolePanelMenu، دکمه بدون کلید)؛ R3 — تعریف شعبهٔ دیجیتال |

## ۶. `ActiveToken`

| فیلد | قدیم | جدید | برای چیه | بر اساس کدام سند |
|---|---|---|---|---|
| `Id, Token, MobileNumber, DeviceInfo, Version, Ip, TimeStamp, IsActive` | ✓ | همان | — | — |
| `PanelUserId` | — | جدید | نشست به کاربر پنل وصل شود تا «خروج همهٔ نشست‌ها» ممکن باشد | R9 — معیار دسترسی ۶ |
| `SessionId` | — | جدید | شناسهٔ نشست داخل توکن برای ابطال تکی | R9 |
| `PermissionVersion` | — | جدید | نسخهٔ دسترسی هنگام ورود؛ اگر با کاربر فرق کند ← ۴۰۱ | R9 — معیار دسترسی ۶؛ §۱ («JWT منوها را دارد، معیار ۶ برآورده نمی‌شود») |
| `RevokedAt`, `RevokeReason` | — | جدید | چرا و کی نشست بسته شد (خروج، تغییر دسترسی، غیرفعال‌سازی، ریست رمز) | R9، R11 |

## ۷. `Permission` — جدید

| فیلد | برای چیه | بر اساس کدام سند |
|---|---|---|
| `Key` (یکتا، مثل `facility.loans.create`) | واحد دسترسی به‌ازای هر عملیات به‌جای منو | ماتریس سند §۳؛ R4 |
| `ServiceName` | مجوزهای Admin و Facility در یک کاتالوگ | §۲ مدل جدید |
| `ParentId`, `Kind` (گروه / مشاهده / عملیات) | درخت تب ← دکمه برای چک‌باکس‌ها | R4 — US-A3؛ R3 |
| `Title`, `Description`, `SortOrder`, `IsActive` | نمایش در صفحهٔ «دسترسی‌ها» | Figma (`UserManagement/Accesses`) |
| `CreatedAt` | — | فنی |

## ۸. `RolePermission` — جدید

| فیلد | برای چیه | بر اساس کدام سند |
|---|---|---|
| `RoleId`, `PermissionId` (یکتا با هم) | هر تیک ماتریس نقش | R4 — US-A3، نکات تکمیلی؛ R8 (دیجیتال فقط مجوز read) |
| `CreatedAt`, `CreatedByPanelUserId` | چه کسی تیک زد | R10 — بخش ۵.۸ |

## ۹. `PanelUserPermission` — جدید

| فیلد | برای چیه | بر اساس کدام سند |
|---|---|---|
| `PanelUserId`, `PermissionId` | دسترسی جدا به‌ازای هر کاربر، علاوه بر نقش | R6 — نکات تکمیلی؛ US-A3 (سلب یک مجوز) |
| `Effect` (Allow / Deny؛ Deny مقدم) | دادن یا گرفتن یک مجوز از یک کاربر خاص | R6 |
| `ScopeType`, `ScopeId` | استثنا هم دامنه دارد | R7 — بخش ۲.۲ |
| `CreatedAt`, `CreatedByPanelUserId` | ثبت در گزارش | R10 |

## ۱۰. `PanelSecurityAuditLog` — جدید

| فیلد | برای چیه | بر اساس کدام سند |
|---|---|---|
| `Action` (`Login.Failed`، `User.Updated`، `Role.PermissionsChanged`، …) | گزارش تغییرات با فیلتر «کاربر» | R10 — بخش ۵.۸؛ Q16 |
| `ActorPanelUserId`, `TargetType`, `TargetId` | چه کسی روی چه چیزی | R10 |
| `BeforeJson`, `AfterJson` | مقدار قبلی و جدید | R10؛ US-A4 |
| `Ip`, `UserAgent` | ردیابی ورودهای ناموفق | R1 — جدول ۶.۱؛ فنی |
| `EventId`, `CreatedAt` | یکتایی و ترتیب | فنی |

## ۱۱. `OutboxMessage` — جدید

| فیلد | برای چیه | بر اساس کدام سند |
|---|---|---|
| `Type`, `Payload`, `EventId`, `OccurredAt` | ثبت رویداد در همان تراکنش تا اگر حذف نشست از Redis خطا داد، دوباره انجام شود | A6.5 (`facility-admin-tasks-v2.md`)؛ R9 |
| `ProcessedAt`, `Attempts`, `LastError` | تلاش مجدد و ثبت خطا | فنی |

⚠ فقط جدول و Configuration ساخته شده؛ هنوز کدی در آن نمی‌نویسد یا از آن نمی‌خواند (Story-Gap-Report: A6.5 / A12.3).

---

## داده‌ای که روی Entityها عوض شد

| Entity | قدیم | جدید | برای چیه | بر اساس کدام سند |
|---|---|---|---|---|
| `Role` | نقش‌های موجود (SuperAdmin، Admin، …) | می‌مانند و همهٔ مجوزها را می‌گیرند | چیزی از کار نیفتد | فنی (سازگاری) |
| `Role` + `RolePermission` | — | ۵ نقش سیستمی با ماتریس پیش‌فرض | نقش‌های سند | ماتریس سند §۳؛ Q18 |
| `ChangePasswordUserManagmentLog` | `LastPassword`/`NewPassword` پر | NULL می‌شود (`01`، دستی) | رمز نباید در لاگ بماند | فنی (امنیت) |

## تصمیم‌های باز که روی Entity اثر دارند

| کد | موضوع | وضعیت فعلی |
|---|---|---|
| D3 | `PanelUser.PersonId` اختیاری شود؟ | الزامی ماند؛ Person خودکار ساخته می‌شود |
| D4 | `Email` الزامی؟ | اختیاری شد |
| D6 | منبع فهرست شعب | `BranchCode` آزاد + Validator |
