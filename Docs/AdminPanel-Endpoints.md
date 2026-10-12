# AdminPanel — Endpointها بر اساس سند نیازمندی‌ها

> **فهرست به‌روز هر دو سرویس (Admin ۳۹ + Facility ۵۴) از روی کد:** `Docs/API-Catalog.md`.
> این فایل تحلیل اولیهٔ ۳۷ Endpoint Admin است؛ بعد از آن `PUT UserManagement/AccessMatrix` و `POST Internal/Authorization/Resolve` اضافه شد.

منبع هر Endpoint:
**📄 سند** = مستقیم از سند نیازمندی‌ها · **🎨 Figma** = از طرح موجود (کامنت‌های کد) · **🔧 فنی** = سند صریح نگفته ولی بدون آن نیاز سند اجرا نمی‌شود

## ۱. نیازهای سند که به AdminPanel مربوط‌اند

| # | نیاز سند | بخش سند |
|---|---|---|
| R1 | ورود با نام کاربری، رمز (و کپچا) | جدول ۶.۱ |
| R2 | هر نقش فقط تب‌های مجاز را ببیند؛ بقیه کاملاً مخفی | معیار دسترسی ۱ |
| R3 | دکمه‌های عملیاتی برای نقش «فقط مشاهده» نمایش داده نشود | تعریف شعبهٔ دیجیتال |
| R4 | ادمین نقش تعریف کند و دسترسی هر بخش را با چک‌باکس به نقش بدهد/بگیرد | US-A3، نکات تکمیلی |
| R5 | تعریف کاربر: نام کاربری، رمز، نام کامل، کد کاربر، نام و کد شعبه، نقش | نکات تکمیلی، جدول ۶.۹ |
| R6 | چک‌باکس دسترسی به هر بخش و سرویس **به‌ازای هر کاربر** | نکات تکمیلی |
| R7 | کاربر شعبه فقط شعبهٔ خودش؛ کاربر شرکت فقط شرکت خودش | ۲.۲ شخصی‌سازی |
| R8 | شعبهٔ دیجیتال ماتریس دسترسی و فهرست کاربران را فقط ببیند | US-C4 |
| R9 | تغییر دسترسی ← کاربر خارج شود و دوباره وارد شود | معیار دسترسی ۶ |
| R10 | گزارش تغییرات با فیلتر «کاربر» | ۵.۸ |
| R11 | غیرفعال‌سازی کاربر | ماتریس اولیهٔ سند (ستون شعبهٔ دیجیتال) |

## ۲. لیست Endpointها (۳۷ عدد)

🟢 موجود بدون تغییر · 🟠 موجود با تغییر · 🆕 جدید

### Authentication — `Authentication/*`

| # | متد | مسیر | وضعیت | منبع | نیاز | مجوز |
|---|---|---|---|---|---|---|
| 1 | POST | `Login` | 🟠 | 📄 | R1 | Anonymous |
| 2 | GET | `Generate` | 🟢 | 📄 | R1 | Anonymous |
| 3 | GET | `Me` | 🆕 | 🔧 | R3 | لاگین |
| 4 | GET | `MainMenu` | 🟠 | 📄 | R2 | لاگین |
| 5 | POST | `ChangePassword` | 🆕 | 🔧 | — | لاگین |
| 6 | POST | `Logout` | 🟠 (GET→POST) | 🔧 | R9 | لاگین |

### UserManagement — دسترسی‌ها `UserManagement/Accesses*`

| # | متد | مسیر | وضعیت | منبع | نیاز | مجوز |
|---|---|---|---|---|---|---|
| 7 | GET | `Accesses` | 🟠 | 🎨 | R4 | `admin.permissions.read` |
| 8 | GET | `Accesses/Tree` | 🆕 | 📄 | R4، R6 | `permissions.read` یا `roles.read` یا `users.read` |
| 9 | GET | `Accesses/{id}` | 🟠 | 🎨 | — | `admin.permissions.read` |
| 10 | PUT | `Accesses/{id}` | 🟠 (فقط نمایشی) | 🎨 | — | `admin.permissions.write` |

### UserManagement — نقش‌ها `UserManagement/Roles*`

| # | متد | مسیر | وضعیت | منبع | نیاز | مجوز |
|---|---|---|---|---|---|---|
| 11 | GET | `Roles` | 🟠 | 📄 | R4 | `admin.roles.read` |
| 12 | GET | `Roles/{id}` | 🟠 | 📄 | R4 | `admin.roles.read` |
| 13 | POST | `Roles` | 🟠 | 📄 | R4 | `admin.roles.write` |
| 14 | PUT | `Roles/{id}` | 🟠 | 📄 | R4 | `admin.roles.write` |
| 15 | PUT | `Roles/{id}/Permissions` | 🆕 | 📄 | R4، R9 | `admin.roles.write` |
| 16 | PUT | `Roles/{id}/Active` | 🆕 | 🔧 | R9 | `admin.roles.write` |
| 17 | GET | `AccessMatrix` | 🟠 | 📄 | R8 | `roles.read` یا `groups.read` |

### UserManagement — گروه‌ها `UserManagement/Groups*` (🔒 D1)

| # | متد | مسیر | وضعیت | منبع | مجوز |
|---|---|---|---|---|---|
| 18 | GET | `Groups` | 🟠 | 🎨 | `admin.groups.read` |
| 19 | GET | `Groups/{id}` | 🟠 | 🎨 | `admin.groups.read` |
| 20 | POST | `Groups` | 🟠 | 🎨 | `admin.groups.write` |
| 21 | PUT | `Groups/{id}` | 🟠 | 🎨 | `admin.groups.write` |
| 22 | PUT | `Groups/{id}/Permissions` | 🆕 | 🎨 | `admin.groups.write` |
| 23 | PUT | `Groups/{id}/Active` | 🆕 | 🎨 | `admin.groups.write` |

### UserManagement — کاربران پنل `UserManagement/PanelUsers*`

| # | متد | مسیر | وضعیت | منبع | نیاز | مجوز |
|---|---|---|---|---|---|---|
| 24 | GET | `PanelUsers` | 🟠 | 📄 | R8 | `admin.users.read` |
| 25 | GET | `PanelUsers/{id}` | 🟠 | 📄 | R8 | `admin.users.read` |
| 26 | POST | `PanelUsers` | 🆕 | 📄 | R5، R7 | `users.write` یا `users.assign` |
| 27 | PUT | `PanelUsers/{id}` | 🆕 | 📄 | R5 | `admin.users.write` |
| 28 | PUT | `PanelUsers/{id}/Active` | 🟠 | 📄 | R11، R9 | `admin.users.write` |
| 29 | PUT | `PanelUsers/{id}/Assignments` | 🆕 | 📄 | R5، R7، R9 | `admin.users.assign` |
| 30 | PUT | `PanelUsers/{id}/Permissions` | 🆕 | 📄 | R6، R9 | `admin.users.assign` |
| 31 | GET | `PanelUsers/{id}/EffectivePermissions` | 🆕 | 📄 | R6 | `admin.users.read` |
| 32 | POST | `PanelUsers/{id}/ResetPassword` | 🆕 | 🔧 | — | `admin.users.reset-password` |
| 33 | POST | `PanelUsers/{id}/RevokeSessions` | 🆕 | 🔧 | R9 | `admin.users.revoke-sessions` |

### لاگ و Lookup

| # | متد | مسیر | وضعیت | منبع | نیاز | مجوز |
|---|---|---|---|---|---|---|
| 34 | GET | `UserManagement/SecurityAudit` | 🆕 | 📄 | R10 | `admin.audit.read` |
| 35 | GET | `Lookups/Roles` | 🆕 | 🔧 | R5 | `users.write` یا `users.assign` |
| 36 | GET | `Lookups/Branches` | 🆕 🔒 D6 | 📄 | R5 («نام و کد شعبه») | `users.write` یا `users.assign` |
| 37 | GET | `Lookups/Companies` | 🆕 | 🔧 | R7 | `users.write` یا `users.assign` |

**پوشش نیازها:** R1 تا R11 همه پوشش دارند.

## ۳. مقایسه با لیست قبلی (zip)

| تغییر | Endpoint | دلیل |
|---|---|---|
| ➕ اضافه شد | `GET Accesses/Tree` | فرم چک‌باکسی نقش و کاربر (R4، R6) کل درخت را بدون صفحه‌بندی لازم دارد؛ در لیست قبلی جا افتاده بود |
| ➕ اضافه شد | `PUT Roles/{id}/Active` | غیرفعال‌سازی نقش باید Endpoint جدا با ابطال نشست داشته باشد، نه فیلدی داخل فرم ویرایش |
| ➕ اضافه شد | `PUT Groups/{id}/Active` | همان دلیل |
| ➖ حذف شد | `POST Accesses` | مجوزها با Seed ساخته می‌شوند؛ مجوزی که از UI ساخته شود در هیچ کدی چک نمی‌شود. ⚠ اگر فرانت از آن استفاده می‌کند، باید برداشته شود |
| ✏️ تغییر | `PUT PanelUsers/{id}/Active` | `isActive` از QueryString به بدنه منتقل شد |
| ✏️ تغییر | `GET AccessMatrix` | ورودی اختیاری `Kind` و `ServiceName` |
| ✏️ تغییر | `POST PanelUsers` | مجوز: `users.write` **یا** `users.assign`؛ داخل Handler برای انتساب، `users.assign` هم چک می‌شود |

**جمع:** قبلی ۳۵ (۲۰ موجود + ۱۵ جدید) ← فعلی ۳۷ (۲۰ موجود که ۱ حذف شد + ۱۸ جدید).
در `AdminPanel-Tasks.md` عدد «۱۴ جدید» اشتباه شمرده شده بود؛ درستش ۱۵ بود.

## ۴. قراردادهای ورودی/خروجی

همهٔ ورودی‌ها Command/Query مستقیم‌اند (`[FromBody]` یا `[FromQuery]`)، در
`src/IdentityService.Application/Contracts/`:

| فایل | محتوا |
|---|---|
| `UserManagement/Common.cs` | `PagedQuery<T>` (از `BaseQuery<T>`)، `ScopeInput`، `PagedResponse<T>`، `LookupItemDto` |
| `UserManagement/PermissionContracts.cs` | جستجو، درخت، جزئیات و ویرایش مجوز |
| `UserManagement/RoleContracts.cs` | نقش/گروه، مجوزهای نقش، فعال‌سازی، ماتریس |
| `UserManagement/PanelUserContracts.cs` | کاربر، انتساب، override، مجوز مؤثر، رمز، نشست |
| `UserManagement/AuditAndLookupContracts.cs` | لاگ امنیتی و Lookupها |
| `Authentication/AuthenticationContracts.cs` | `Me`، `ChangePassword`، پیشنهاد اعتبارسنجی Login |

### چه چیزهایی `[JsonIgnore]` شده‌اند (از بدنه و Swagger حذف)

| فیلد | چرا |
|---|---|
| `Id` در همهٔ Commandهای ویرایش | از مسیر می‌آید؛ کلاینت نباید بتواند Id بدنه را با مسیر متفاوت بفرستد |
| `Kind` در نقش/گروه | از مسیر (`Roles` یا `Groups`) تعیین می‌شود |
| `CurrentToken` در `ChangeOwnPassword` | سرور از کوکی برمی‌دارد |
| کاربر جاری (ActorId، Token در Create/Update) | **کلاً از Command حذف شد**؛ Handler از `ICurrentPanelUser` می‌گیرد |

### چه چیزهایی هرگز در خروجی نیست
`PasswordHash`، رمز، توکن، کپچا، `PermissionVersion` داخلی دیگران. `RowVersion` به‌صورت رشتهٔ Base64 برمی‌گردد تا در ویرایش بعدی برگردانده شود.

### اعتبارسنجی‌ها (DataAnnotations، طبق جدول ۶.۹)
نام کاربری `^[a-zA-Z0-9_.-]+$` (۴–۳۰)، رمز (۸–۵۰، حرف بزرگ/کوچک/عدد/نماد)، نام فارسی با نیم‌فاصله (۳–۶۰)، کد کاربر `^[a-zA-Z0-9]+$` (۳–۲۰)، صفحه‌بندی حداکثر ۱۰۰.
