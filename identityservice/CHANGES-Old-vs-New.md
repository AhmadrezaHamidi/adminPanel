# IdentityService — Entityها: قدیم (Base) در برابر جدید

«قدیم» = Base (export پروژه، شاخهٔ `identityservice-base`)؛ «جدید» = این نسخه.
فقط Entityهای پنل ادمین Identity. **هیچ ستون، جدول یا ردیفی از Base حذف نشده**؛ تنها تغییر غیرافزودنی NULL‌پذیر شدن `PanelUser.Email` است.

**منابع ارجاع:**
- **سند** = سند نیازمندی پنل (جدول‌ها، «معیار دسترسی»، «نکات تکمیلی»، User Storyها مثل US-A3)
- **R1..R11** = `Docs/AdminPanel-Requirements-Spec.md`
- **D3..D6** = تصمیم‌های باز در `Docs/adminpanel-analysis.md`
- **فنی** = در سند نیست؛ برای امنیت یا درستی پیاده‌سازی

| Entity | وضعیت |
|---|---|
| `PanelUser` | ۵ ستون اضافه شد؛ `Email` اختیاری |
| `Role` | ۲ ستون اضافه شد |
| `PanelMenu` | ۱ ستون اضافه شد (`PermissionKey`) |
| `RolePanelMenu` | دست‌نخورده؛ **ماتریس نقش × مجوز همین است** |
| `PanelUserRole` | دست‌نخورده |
| `ActiveToken` | دست‌نخورده |
| `PanelUserMenu` | جدید (دسترسی جدای کاربر) |
| `PanelSecurityAuditLog` | جدید |

---

## ۱. `PanelUser`

| فیلد | قدیم | جدید | برای چیه | سند |
|---|---|---|---|---|
| `Id, PersonId, UserName, PasswordHash, IsActive, CreationTime` | ✓ | همان | — | — |
| `PersonId` | الزامی | همان | فرم کد ملی و موبایل ندارد؛ Person خودکار ساخته می‌شود | R5، D3 (باز) |
| `Email` | الزامی، یکتا بین کاربران فعال | **اختیاری**؛ یکتا بین ایمیل‌های پر کاربران فعال | فرم «تعریف کاربر» ایمیل ندارد | R5، D4 |
| `FullName` | — | جدید | «نام و نام خانوادگی کاربر» | R5 — جدول ۶.۹ |
| `UserCode` | — | جدید، یکتا وقتی پر است | «کد کاربر» | R5 — جدول ۶.۹ |
| `BranchCode`, `BranchName` | — | جدید | شعبهٔ کاربر؛ برای نقش شعبه همین دامنه است (هر کاربر شعبه یک شعبه) | R5، R7 — بخش ۲.۲ |
| `CompanyId` | — | جدید | شرکت کاربر برای مدیر و منابع انسانی شرکت (یک شرکت) | R7 — بخش ۲.۲ |

## ۲. `Role` (نقش و گروه، با `Kind`)

| فیلد | قدیم | جدید | برای چیه | سند |
|---|---|---|---|---|
| `Id, Title, PersianTitle, IsActive, Description, CreatedAt, CreatedByPanelUserId, Kind` | ✓ | همان | — | — |
| `AllowedScopeType` | — | جدید: ۰ سراسری، ۱ شعبه، ۲ شرکت | کاربر شعبه فقط شعبهٔ خودش، کاربر شرکت فقط شرکت خودش | R7 — بخش ۲.۲ |
| `IsSystem` | — | جدید | ۵ نقش سند و ادمین‌های فعلی غیرفعال یا تغییر دامنه نشوند | ماتریس سند |
| ایندکس `UX_Role_Title` | یکتا | همان | — | — |

## ۳. `PanelMenu` (= کاتالوگ مجوز)

| فیلد | قدیم | جدید | برای چیه | سند |
|---|---|---|---|---|
| همهٔ ستون‌ها | ✓ | همان | — | — |
| `PermissionKey` | — | جدید، یکتا وقتی پر است | کلید ثابت (`facility.loans.create`) برای کد، `Me` و Facility. ردیف بدون کلید (منوهای فعلی) دست‌نخورده می‌ماند | ماتریس سند؛ R4 |
| `IsInternalMenu` | ✓ | همان، با معنی | ۰ = تب (کلید مشاهده)، ۱ = سرویس/دکمه زیر تب | R4 — US-A3 |

## ۴. `RolePanelMenu` — دست‌نخورده

هر تیک ماتریس یک ردیف است (همان کاری که در Base بود). `MainMenu` و JWT فعلی هم از همین می‌خوانند، پس منوی قدیم و پنل جدید همیشه هم‌خوان‌اند.
ذخیرهٔ ماتریس فقط ردیف‌های کلیددار را عوض می‌کند؛ منوهای فعلی نقش‌ها (بدون کلید) حفظ می‌شوند.

## ۵. `PanelUserMenu` — جدید

| فیلد | برای چیه | سند |
|---|---|---|
| `PanelUserId`, `PanelMenuId` (یکتا با هم) | دسترسی جدا به‌ازای کاربر، علاوه بر نقش | R6 — نکات تکمیلی؛ US-A3 |
| `Effect` (۱ اعطا / ۲ سلب) | سلب کلید را از نقش برمی‌دارد | R6 |
| `CreatedAt`, `CreatedByPanelUserId` | چه کسی داد/گرفت | R10 |

دامنهٔ جدا ندارد؛ همان دامنهٔ کاربر است (هر کاربر یک شعبه یا یک شرکت).

## ۶. `PanelSecurityAuditLog` — جدید

| فیلد | برای چیه | سند |
|---|---|---|
| `Action` (`Login.Failed`، `Login.Succeeded`، `User.Updated`، `Role.PermissionsChanged`، …) | گزارش تغییرات؛ «آخرین ورود» هم از همین خوانده می‌شود | R10 — بخش ۵.۸؛ R1 |
| `ActorPanelUserId`, `TargetType`, `TargetId` | چه کسی روی چه چیزی | R10 |
| `BeforeJson`, `AfterJson` | مقدار قبلی و جدید | R10؛ US-A4 |
| `Ip`, `UserAgent`, `CreatedAt` | ردیابی | فنی |

---

## آنچه در نسخهٔ قبلی v2 بود و حذف شد (از Base چیزی کم نمی‌کند)

| مورد | چرا لازم نیست |
|---|---|
| `Permission`، `RolePermission`، `PanelUserPermission` | همان `PanelMenu`، `RolePanelMenu`، `PanelUserMenu`؛ دو منبع حقیقت از هم جدا می‌شدند |
| `PanelUserRole.ScopeType/ScopeId` | هر کاربر یک شعبه یا یک شرکت دارد؛ دامنه روی کاربر است |
| `PermissionVersion` (کاربر و `ActiveToken`)، `SessionId`، `RevokedAt` | نشست در Redis؛ تغییر دسترسی با کش ۳۰ ثانیه‌ای اعمال می‌شود |
| `RowVersion`، `UpdatedAt/By` | تغییرات در `PanelSecurityAuditLog` ثبت می‌شود؛ ذخیرهٔ هم‌زمان نادر است |
| `LastLoginAt`، `LastPermissionChangeAt` | از لاگ امنیتی خوانده می‌شود |
| `OutboxMessage` | هیچ کدی از آن استفاده نمی‌کرد |
| `PanelMenu.RequiredPermissionId`، `SortOrder` | خود ردیف منو مجوز است؛ ترتیب با `Id` |
| `01_deletions_data.sql` | دادهٔ Base را پاک می‌کرد |

## تصمیم‌های باز

| کد | موضوع | وضعیت |
|---|---|---|
| D3 | `PanelUser.PersonId` اختیاری شود؟ | الزامی ماند؛ Person خودکار |
| D4 | `Email` الزامی؟ | اختیاری شد |
| D6 | منبع فهرست شعب | `BranchCode` آزاد + Validator |
