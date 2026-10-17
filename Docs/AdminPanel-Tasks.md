# AdminPanel / IdentityService — صفحهٔ تسک‌ها

وضعیت: ✅ انجام‌شده · 🟡 کد آماده، اعمال نشده · ⬜ مانده · 🔒 منتظر تصمیم
ترتیب = ترتیب اجرا. هر فاز فقط وقتی شروع می‌شود که فاز قبل بیلد و تست شده باشد.

---

## فاز ۰ — ساختار و Domain

| # | تسک | وضعیت | خروجی |
|---|---|---|---|
| 0.1 | Entityهای جدید و تغییر Entityهای موجود | ✅ | `Entity/PanelAccess/*` |
| 0.2 | کلاس‌های Authorization (`AccessScope`، `EffectivePermissions`، کلیدها) | ✅ | `Authorization/*` |
| 0.3 | مرتب‌سازی namespace (حذف `Domainv2`) | ✅ | `fix-structure.ps1` |
| 0.4 | تنظیمات EF در Infrastructure | ✅ | `Infrastructure/Configurations/AuthorizationEntityConfigurations.cs` |
| 0.5 | **بیلد بدون خطا** (`RoleEntity.cs` قدیمی جایگزین شود) | ⬜ | `dotnet build` = 0 Error |

## فاز ۱ — دیتابیس (Migration)

| # | تسک | وضعیت | فایل |
|---|---|---|---|
| 1.1 | پاک کردن رمزهای ذخیره‌شده در لاگ تغییر رمز مشتری | 🟡 | `01_deletions_data.sql` |
| 1.2 | ستون‌های جدید روی PanelUser / Role / PanelUserRole / PanelMenu (ActiveToken در پروژهٔ اصلی Mongo است؛ تغییری ندارد) | 🟡 | `02_modifications.sql` |
| 1.3 | جدول‌های Permission / RolePermission / PanelUserPermission / PanelSecurityAuditLog / OutboxMessage | 🟡 | `03_new_tables.sql` |
| 1.4 | Seed کلیدها + انتقال RolePanelMenu ← RolePermission + ۵ نقش سیستمی | 🟡 | `04_seed_permissions.sql` |
| 1.5 | اجرا روی دیتابیس **توسعه** و بررسی گزارش آخر ۰۴ («ردیف‌های منتقل‌نشده» = 0) | ⬜ | — |
| 1.6 | حذف ساختاری RolePanelMenu و ستون‌های رمز لاگ (بعد از استقرار کد جدید) | ⬜ | `05_cleanup.sql` |

## فاز ۲ — کنترل دسترسی (فوری، امنیتی)

| # | تسک | وضعیت |
|---|---|---|
| 2.1 | `RequirePermissionAttribute` + `PermissionAuthorizationFilter` | 🟡 کد آماده |
| 2.2 | `IPermissionProvider` + `PermissionProvider` + `ICurrentPanelUser` + ثبت در DI | 🟡 کد آماده |
| 2.3 | `IPanelUserRepository` / `PanelUserRepository` (با `ApplicationDBContext`) | 🟡 کد آماده |
| 2.4 | گذاشتن `[RequirePermission]` روی همهٔ ۲۰ Endpoint فعلی (جدول پایین) | ⬜ |
| 2.5 | حذف `[Anonymous]` از `MainMenu` | ⬜ |
| 2.6 | `Logout` از GET به POST | ⬜ |
| 2.7 | جایگزینی `RequirePanelRole` با کلید مجوز | ⬜ |

## فاز ۳ — Login و نشست

| # | تسک | وضعیت |
|---|---|---|
| 3.1 | فعال کردن چک کپچا (اتمیک، یک‌بارمصرف) | ⬜ |
| 3.2 | قفل حساب بعد از N تلاش ناموفق | ⬜ 🔒 عدد N |
| 3.3 | نشست با `PanelUserId` و `PermissionVersion` در Redis (`IPanelSessionStore`)؛ ActiveToken (Mongo) دست نمی‌خورد | ⬜ |
| 3.4 | خروج اجباری: رد نشستی که نسخهٔ دسترسی‌اش قدیمی است | ⬜ |
| 3.5 | حذف Token از بدنهٔ پاسخ Login، اصلاح `SetTokenCookie` | ⬜ |
| 3.6 | `GET Authentication/Me` | ⬜ |
| 3.7 | `MainMenu` بر اساس `RequiredPermission` | ⬜ |
| 3.8 | لاگ امنیتی ورود/خروج | ⬜ |

## فاز ۴ — مدیریت کاربران (قابلیت‌های جدید)

| # | تسک | وضعیت |
|---|---|---|
| 4.1 | ساخت کاربر پنل (`POST PanelUsers`) | ⬜ 🔒 D3 (Person) |
| 4.2 | ویرایش کاربر (`PUT PanelUsers/{id}`) | ⬜ |
| 4.3 | انتساب نقش + دامنه (`PUT PanelUsers/{id}/Assignments`) | ⬜ |
| 4.4 | override مجوز کاربر (`PUT PanelUsers/{id}/Permissions`) | ⬜ |
| 4.5 | مجوزهای مؤثر (`GET PanelUsers/{id}/EffectivePermissions`) | ⬜ |
| 4.6 | ویرایش مجوزهای نقش/گروه (`PUT Roles/{id}/Permissions`) + ابطال نشست کاربران نقش | ⬜ |
| 4.7 | بازنشانی رمز، تغییر رمز خود کاربر | ⬜ |
| 4.8 | خروج اجباری کاربر (`POST PanelUsers/{id}/RevokeSessions`) | ⬜ |
| 4.9 | حفاظت از آخرین ادمین + جلوگیری از ارتقای غیرمجاز | ⬜ |
| 4.10 | Lookupها: نقش‌ها، شعب، شرکت‌ها | ⬜ 🔒 D6 (منبع شعب) |
| 4.11 | لاگ امنیتی (`GET SecurityAudit`) | ⬜ |
| 4.12 | Outbox Worker (ابطال نشست در Redis، ارسال لاگ به Facility) | ⬜ |

## فاز ۵ — تست

| # | تسک | وضعیت |
|---|---|---|
| 5.1 | تست `EffectivePermissions` (چند نقش با دامنهٔ متفاوت، Allow/Deny) | ⬜ |
| 5.2 | تست 401/403 روی همهٔ Endpointها | ⬜ |
| 5.3 | تست ابطال: تغییر دسترسی ← درخواست بعدی رد شود | ⬜ |

---

# لیست Endpointها

🟢 بدون تغییر · 🟠 اصلاح · 🆕 جدید · ❌ حذف/محدود

## Authentication — `[Route("Authentication")]`

| متد | مسیر | وضعیت | محافظت | فاز |
|---|---|---|---|---|
| POST | `Login` | 🟠 کپچا، قفل، SessionId، حذف Token از بدنه | Anonymous | 3 |
| GET | `Generate` (کپچا) | 🟢 | Anonymous | — |
| GET | `MainMenu` | 🟠 حذف Anonymous، فیلتر بر اساس مجوز | Authenticated | 2.5 / 3.7 |
| GET→POST | `Logout` | 🟠 | Authenticated | 2.6 |
| GET | `Me` | 🆕 | Authenticated | 3.6 |
| POST | `ChangePassword` | 🆕 | Authenticated | 4.7 |

## UserManagement — `[Route("UserManagement")]`

| متد | مسیر | وضعیت | `[RequirePermission(...)]` | فاز |
|---|---|---|---|---|
| GET | `Accesses` | 🟠 | `admin.permissions.read` | 2.4 |
| GET | `Accesses/{id}` | 🟠 | `admin.permissions.read` | 2.4 |
| POST | `Accesses` | ❌ محدود (مجوزها با seed ساخته می‌شوند) | `admin.permissions.write` | 2.4 |
| PUT | `Accesses/{id}` | 🟠 فقط عنوان/توضیح/فعال‌بودن | `admin.permissions.write` | 2.4 |
| GET | `Roles` | 🟠 | `admin.roles.read` | 2.4 |
| GET | `Roles/{id}` | 🟠 | `admin.roles.read` | 2.4 |
| POST | `Roles` | 🟠 + AllowedScopeType | `admin.roles.write` | 2.4 |
| PUT | `Roles/{id}` | 🟠 + ثبت ویرایش‌کننده، RowVersion | `admin.roles.write` | 2.4 |
| PUT | `Roles/{id}/Permissions` | 🆕 | `admin.roles.write` | 4.6 |
| GET | `Groups` | 🟠 | `admin.groups.read` | 2.4 |
| GET | `Groups/{id}` | 🟠 | `admin.groups.read` | 2.4 |
| POST | `Groups` | 🟠 | `admin.groups.write` | 2.4 |
| PUT | `Groups/{id}` | 🟠 | `admin.groups.write` | 2.4 |
| PUT | `Groups/{id}/Permissions` | 🆕 | `admin.groups.write` | 4.6 |
| GET | `PanelUsers` | 🟠 فیلتر نقش/شعبه/شرکت | `admin.users.read` | 2.4 |
| GET | `PanelUsers/{id}` | 🟠 + انتساب‌ها | `admin.users.read` | 2.4 |
| POST | `PanelUsers` | 🆕 | `admin.users.write` | 4.1 |
| PUT | `PanelUsers/{id}` | 🆕 | `admin.users.write` | 4.2 |
| PUT | `PanelUsers/{id}/Active` | 🟠 + ابطال نشست، حفاظت آخرین ادمین | `admin.users.write` | 2.4 / 4.9 |
| PUT | `PanelUsers/{id}/Assignments` | 🆕 | `admin.users.assign` | 4.3 |
| PUT | `PanelUsers/{id}/Permissions` | 🆕 | `admin.users.assign` | 4.4 |
| GET | `PanelUsers/{id}/EffectivePermissions` | 🆕 | `admin.users.read` | 4.5 |
| POST | `PanelUsers/{id}/ResetPassword` | 🆕 | `admin.users.reset-password` | 4.7 |
| POST | `PanelUsers/{id}/RevokeSessions` | 🆕 | `admin.users.revoke-sessions` | 4.8 |
| GET | `AccessMatrix` | 🟠 جایگزینی RequirePanelRole | `admin.roles.read`, `admin.groups.read` | 2.7 |
| GET | `SecurityAudit` | 🆕 | `admin.audit.read` | 4.11 |

## Lookups — `[Route("Lookups")]`

| متد | مسیر | وضعیت | `[RequirePermission(...)]` | فاز |
|---|---|---|---|---|
| GET | `Roles` | 🆕 | `admin.users.write` | 4.10 |
| GET | `Branches` | 🆕 🔒 D6 | `admin.users.write` | 4.10 |
| GET | `Companies` | 🆕 (از Facility) | `admin.users.write` | 4.10 |

**جمع:** ۲۰ موجود (۱ بدون تغییر، ۱۸ اصلاح، ۱ محدود) + ۱۴ جدید.

---

## تصمیم‌های باز

| # | سؤال | روی چه تسکی اثر دارد |
|---|---|---|
| D1 | معنای «گروه» | 4.6 |
| D2 | کاربر چند نقش/چند دامنه؟ (مدل هر دو را دارد) | 4.3 |
| D3 | `Person` برای کاربر پنل الزامی بماند؟ | 4.1 |
| D5 | OTP برای ورود ادمین؟ | 3 |
| D6 | منبع فهرست شعب | 4.10 |
| — | نام نقش‌های ادمین فعلی (برای ۰۴، فرض: SuperAdmin و Admin) | 1.4 |
