# تحلیل AdminPanel (Admin.Api + IdentityService)

**مبنا:** کدهایی که در گفتگو فرستادی: `AuthenticationApi`، `LoginHandler`، `UserManagementController` و Entityهای `PanelMenu`، `PanelUser`، `PanelUserRole`، `Role`، `RolePanelMenu`، `UserEntity`، `UserServiceAccessEntity` و … .

**در دسترس نبود:** Handlerهای UserManagement، پیاده‌سازی `AuthenticationUserAdminByCookie` و `RequirePanelRole`، و DbContext. هر جا نتیجه به این‌ها وابسته است، با «⚠ نیاز به تأیید از کد» علامت خورده.

---

## ۱. وضعیت فعلی Endpointها (۲۰ عدد)

### Authentication — `[Route("Authentication")]`، `ApiVersion 2`

| # | متد و مسیر | محافظت فعلی | وضعیت | مشکل |
|---|---|---|---|---|
| 1 | `POST Login` | `[Anonymous]` | 🟠 اصلاح | چک کپچا کامنت شده. قفل حساب وجود ندارد. توکن هم در بدنه و هم در کوکی برمی‌گردد. `SetTokenCookie` به‌صورت `async Task` تعریف شده و await نمی‌شود. چک `IsActive` معلوم نیست (⚠ داخل `CheckPanelUserByUserNameAsync`). |
| 2 | `GET Generate` (کپچا) | `[Anonymous]` | 🟢 سالم | فقط باید مصرف کپچا در Login اتمیک باشد. |
| 3 | `GET MainMenu` | **`[Anonymous]`** | 🔴 اصلاح | با وجود استفاده از توکن کاربر، بی‌نام باز است. باید احراز هویت بخواهد. |
| 4 | `GET Logout` | Cookie | 🟠 اصلاح | تغییر وضعیت با GET (قابل سوءاستفاده با CSRF). پارامتر `LogoutQuery query` بی‌استفاده است. پاک شدن کوکی و `ActiveToken` ⚠ نیاز به تأیید. |

### UserManagement — `[Route("UserManagement")]`، `ApiVersion 2`

| # | متد و مسیر | محافظت فعلی | وضعیت | مشکل |
|---|---|---|---|---|
| 5 | `GET Accesses` | Cookie | 🟠 | بدون چک مجوز. `page/pageSize` اعتبارسنجی نمی‌شود. |
| 6 | `GET Accesses/{id}` | Cookie | 🟠 | بدون چک مجوز. |
| 7 | `POST Accesses` | Cookie | 🔴 | **هر کاربر لاگین‌کرده می‌تواند دسترسی تعریف کند.** |
| 8 | `PUT Accesses/{id}` | Cookie | 🔴 | همان مشکل؛ ثبت ویرایش‌کننده هم معلوم نیست. |
| 9 | `GET Roles` | Cookie | 🟠 | بدون چک مجوز. |
| 10 | `GET Roles/{id}` | Cookie | 🟠 | بدون چک مجوز. |
| 11 | `POST Roles` | Cookie | 🔴 | **هر کاربر می‌تواند نقش بسازد** و اگر فرم شامل «کاربران» و «دسترسی‌ها» باشد (⚠ طبق Figma)، **به خودش دسترسی بدهد.** |
| 12 | `PUT Roles/{id}` | Cookie | 🔴 | همان مشکل؛ `Token` برخلاف Create پاس داده نمی‌شود، پس ویرایش‌کننده ثبت نمی‌شود. |
| 13–16 | `Groups` (GET، GET/{id}، POST، PUT/{id}) | Cookie | 🔴 | مثل Roles (همان جدول با `Kind=1`). |
| 17 | `GET PanelUsers` | Cookie | 🟠 | بدون چک مجوز. |
| 18 | `GET PanelUsers/{id}` | Cookie | 🟠 | بدون چک مجوز. |
| 19 | `PUT PanelUsers/{id}/Active` | Cookie | 🔴 | **هر کاربر می‌تواند ادمین را غیرفعال کند.** نشست کاربر غیرفعال‌شده قطع نمی‌شود. |
| 20 | `GET AccessMatrix` | Cookie + `RequirePanelRole("SuperAdmin","Admin")` | 🟡 | تنها endpoint دارای چک مجوز، آن هم با **نام نقش** (هاردکد) به‌جای کلید مجوز. |

**جمع‌بندی وضعیت فعلی:**
- از ۲۰ endpoint، فقط یکی کنترل مجوز دارد.
- ۹ endpoint تغییردهنده عملاً برای هر کاربر لاگین‌کرده باز هستند. این مهم‌ترین ایراد AdminPanel است و باید **قبل از هر قابلیت جدید** بسته شود.
- ⚠ اگر `AuthenticationUserAdminByCookie` خودش `MenuUrl` در claimها را با مسیر درخواست مقایسه می‌کند، شدت این ایراد کمتر است. ولی چون کلیدها URL منو هستند و نه عملیات، `GET` و `POST` یک مسیر از هم جدا نمی‌شوند. این باید از کد آن attribute تأیید شود.

### ناسازگاری‌های جزئی
- `AuthenticationApi` در namespace `V1` است ولی `ApiVersion("2")` دارد.
- کلاس پایه کامنت دارد: `BaseIdentityApplicationApi//BaseAdminApi`. معلوم نیست کدام مرجع است.
- کلید Redis نشست ادمین `CacheKey.TosanUserSessionId` است. این نام از سیستم دیگری آمده و با نشست مشتریان هم‌نام است: خطر تداخل و سردرگمی.
- `ActiveTokenModel.CreateToken(mobileNumber: user.MobileNumber)` برای کاربر پنل. معلوم نیست کاربر پنل موبایل داشته باشد. `PanelUserEntity` فیلد موبایل ندارد (از `Person` می‌آید ⚠).
- `LoginResponse.OtpTracker` و `OtpExpireTime` تعریف شده‌اند ولی هیچ‌جا پر نمی‌شوند.

---

## ۲. Endpointهای هدف (موجود، اصلاحی، جدید)

کلید مجوز پیشنهادی جلوی هر endpoint آمده. 🟢 = بدون تغییر · 🟠 = اصلاح · 🆕 = جدید

### Authentication

| متد و مسیر | وضعیت | مجوز | توضیح |
|---|---|---|---|
| `GET Authentication/Captcha` | 🟠 (تغییر نام از `Generate`، اختیاری) | Anonymous | — |
| `POST Authentication/Login` | 🟠 | Anonymous | کپچای اتمیک، قفل حساب، `SessionId` تصادفی، session و `PermissionVersion` در Redis، حذف `Token` از بدنه |
| `POST Authentication/Logout` | 🟠 (GET به POST) | Authenticated | حذف session و `ActiveToken`، پاک کردن کوکی |
| `GET Authentication/Me` | 🆕 | Authenticated | اطلاعات کاربر، نقش‌ها، مجوزهای مؤثر با دامنه |
| `GET Authentication/MainMenu` | 🟠 | Authenticated | فقط منوهایی که `RequiredPermission` آن‌ها را دارد |
| `POST Authentication/ChangePassword` | 🆕 | Authenticated | تغییر رمز توسط خود کاربر، ابطال بقیهٔ نشست‌ها |
| `GET Authentication/Sessions` | 🆕 (اختیاری) | Authenticated | نشست‌های فعال خود کاربر |

### Permissions (جایگزین Accesses)

| متد و مسیر | وضعیت | مجوز | توضیح |
|---|---|---|---|
| `GET UserManagement/Permissions` | 🟠 (از `Accesses`) | `admin.permissions.read` | کاتالوگ مجوزها، به‌صورت درخت سرویس ← تب ← عملیات |
| `GET UserManagement/Permissions/{id}` | 🟠 | `admin.permissions.read` | — |
| `PUT UserManagement/Permissions/{id}` | 🟠 | `admin.permissions.write` | فقط `Title`، `Description` و `IsActive`. **کلید قابل تغییر نیست.** |
| `POST UserManagement/Permissions` | ⚠ حذف یا محدود | — | مجوزها با seed و migration ساخته می‌شوند، چون کد باید آن‌ها را بشناسد. ساخت از UI فقط برای منوهای بدون عملیات معنا دارد. |

### Roles و Groups

| متد و مسیر | وضعیت | مجوز | توضیح |
|---|---|---|---|
| `GET Roles`، `GET Roles/{id}` | 🟠 | `admin.roles.read` | + `AllowedScopeType`، تعداد کاربران |
| `POST Roles` | 🟠 | `admin.roles.write` | + `AllowedScopeType`؛ ثبت سازنده |
| `PUT Roles/{id}` | 🟠 | `admin.roles.write` | ثبت ویرایش‌کننده؛ نقش سیستمی محافظت‌شده؛ `RowVersion` |
| `PUT Roles/{id}/Permissions` | 🆕 (یا داخل PUT بالا) | `admin.roles.write` | چک‌باکس‌ها؛ افزایش `PermissionVersion` کاربران نقش |
| `PUT Roles/{id}/Active` | 🆕 | `admin.roles.write` | غیرفعال‌سازی نقش + ابطال |
| `Groups/*` | 🟠 | `admin.groups.*` | ⚠ تصمیم معنای گروه (بخش ۳.۳) |
| `GET AccessMatrix` | 🟠 | `admin.roles.read` | جایگزینی `RequirePanelRole` با کلید مجوز |

### PanelUsers

| متد و مسیر | وضعیت | مجوز | توضیح |
|---|---|---|---|
| `GET PanelUsers` | 🟠 | `admin.users.read` | + فیلتر نقش، شعبه و شرکت؛ اعتبارسنجی صفحه‌بندی |
| `GET PanelUsers/{id}` | 🟠 | `admin.users.read` | + انتساب‌ها و دامنه‌ها |
| `POST PanelUsers` | 🆕 | `admin.users.write` | ساخت کاربر طبق جدول ۶.۹ |
| `PUT PanelUsers/{id}` | 🆕 | `admin.users.write` | ویرایش اطلاعات پایه |
| `PUT PanelUsers/{id}/Assignments` | 🆕 | `admin.users.assign` | نقش + دامنه (شعبه یا شرکت)؛ چک ارتقای غیرمجاز |
| `PUT PanelUsers/{id}/Permissions` | 🆕 | `admin.users.assign` | override با Allow یا Deny و دامنه |
| `GET PanelUsers/{id}/EffectivePermissions` | 🆕 | `admin.users.read` | نمایش وضعیت چک‌باکس‌ها |
| `PUT PanelUsers/{id}/Active` | 🟠 | `admin.users.write` | + ابطال نشست؛ حفاظت از آخرین ادمین |
| `POST PanelUsers/{id}/ResetPassword` | 🆕 | `admin.users.reset-password` | + ابطال نشست |
| `POST PanelUsers/{id}/RevokeSessions` | 🆕 | `admin.users.write` | خروج اجباری |

### Audit و Lookup

| متد و مسیر | وضعیت | مجوز | توضیح |
|---|---|---|---|
| `GET SecurityAudit` | 🆕 | `admin.audit.read` | لاگ امنیتی (ورود، تغییر دسترسی، کاربر) |
| `GET Lookups/Branches` | 🆕 | `admin.users.write` | برای انتخاب دامنهٔ شعبه (منبع: سرویس شعب ⚠) |
| `GET Lookups/Companies` | 🆕 | `admin.users.write` | از Facility (سرویس‌به‌سرویس + چک مجوز کاربر) |

**جمع:** ۲۰ endpoint موجود ← ۱ بدون تغییر، ۱۸ اصلاحی، ۱ حذف یا محدود. ۱۴ endpoint جدید.

---

## ۳. مدل Domain

### ۳.۱ وضعیت فعلی

```
PersonEntity ─┬─ PanelUserEntity (UserName, PasswordHash, Email*, IsActive)
              │        └── PanelUserRoleEntity ── RoleEntity (Kind: 0=Role, 1=Group)
              │                                        └── RolePanelMenuEntity ── PanelMenuEntity (درخت منو، Url = کلید دسترسی)
              └─ UserEntity (مشتری) ── UserServiceAccessEntity، UserCivilRegistry، …
ActiveTokenModel (Token, MobileNumber, DeviceInfo, Ip, TimeStamp)
Redis: TosanUserSessionId:{token}
```

\* `Email` در `PanelUserEntity` الزامی (`null!`) است، ولی در فرم کاربر سند ایمیل وجود ندارد.

**ایرادهای مدل فعلی:**
1. **کلید دسترسی = URL منو.** مجوز عملیاتی بدون منو تعریف نمی‌شود. خواندن و نوشتن یک صفحه از هم جدا نیستند. تغییر URL منو یعنی شکستن دسترسی.
2. **دامنهٔ داده وجود ندارد.** نه روی کاربر، نه روی نقش. کاربر شعبه و شرکت قابل مدل‌سازی نیست.
3. **override به‌ازای کاربر وجود ندارد**، در حالی که سند صریحاً چک‌باکس دسترسی به‌ازای کاربر می‌خواهد.
4. **ابطال نشست وجود ندارد.** نه `PermissionVersion` هست، نه اتصال `ActiveToken` به `PanelUserId`.
5. **دو مفهوم «کاربر» کنار هم:** `PanelUser` (کارمند) و `UserEntity` (مشتری با `BlockByAdmin`، `UserServiceAccess`). باید مشخص بماند که کاربران شرکتی Facility (HR و مدیر شرکت) **PanelUser** هستند، نه `UserEntity`.
6. **Group و Role در یک جدول با `Kind`.** از نظر فنی مشکلی ندارد، ولی معنای «گروه» تعریف نشده (۳.۳).
7. `PanelUser.PersonId` الزامی است: ساخت کاربر پنل نیازمند `Person` است، ولی فرم سند فیلدهای Person (کد ملی، موبایل) ندارد ⚠.

### ۳.۲ مدل هدف

```
PanelUser (UserName, PasswordHash, FullName, UserCode, Email?, IsActive, PermissionVersion, LastPermissionChangeAt)
 ├── UserRoleAssignment (RoleId, ScopeType, ScopeId)         ← جایگزین PanelUserRole
 │        └── Role (Title, Kind, AllowedScopeType, IsSystem, IsActive, RowVersion)
 │               └── RolePermission ── Permission (Key ثابت، ServiceName، Title، IsActive)
 ├── UserPermissionOverride (PermissionId, Effect: Allow|Deny, ScopeType, ScopeId)
 └── Session = ActiveToken (+ PanelUserId, SessionId, PermissionVersionAtLogin)

PanelMenu (Title, Url, Icon, ParentId, RequiredPermissionId)   ← فقط نمایش
SecurityAuditLog (EventId, Action, ActorId, TargetType, TargetId, Before, After, Ip, At)
```

| مدل | قاعدهٔ کلیدی |
|---|---|
| `Permission` | کلید منتشرشده هرگز تغییر یا حذف نمی‌شود (فقط `IsActive=false`). ساخت با seed. |
| `Role` | `AllowedScopeType` تعیین می‌کند انتساب این نقش چه دامنه‌ای می‌تواند داشته باشد. نقش `IsSystem` حذف‌شدنی نیست. |
| `UserRoleAssignment` | مجوز فقط از انتسابی گرفته می‌شود که دامنه‌اش منبع هدف را پوشش دهد. «گسترده‌ترین scope» ممنوع. |
| `UserPermissionOverride` | Deny بر Allow غلبه می‌کند، فقط در دامنهٔ خودش. |
| `PanelUser.PermissionVersion` | با هر تغییر مؤثر بر دسترسی، در همان تراکنش +۱ می‌شود. |
| `PanelMenu` | منو فقط اگر کاربر `RequiredPermission` را در دامنه‌ای داشته باشد دیده می‌شود. مجوز تب، مجوز عملیات زیرش را ضمنی نمی‌دهد. |

**قاعدهٔ ارزیابی:**
```
Can(user, key, resource) =
    ∃ assignment ∈ user.Assignments : assignment.Role ∋ key  ∧  covers(assignment.Scope, resource)
  ∨ ∃ override(Allow, key, scope) : covers(scope, resource)
  ∧ ¬∃ override(Deny, key, scope) : covers(scope, resource)

covers(Global, *) = true
covers(Branch:b, r) = r.BranchCode == b
covers(Company:c, r) = r.CompanyId == c
```

### ۳.۳ تصمیم‌هایی که باید گرفته شود

| # | سؤال | پیشنهاد |
|---|---|---|
| D1 | «گروه» چیست؟ (الان همان نقش با `Kind=1` است) | گروه = مجموعهٔ کاربران که **بدون دامنه** فقط مجوز می‌دهد، یا حذف مفهوم و ماندن فقط با نقش. چون سند (بخش ۲ و ۶.۹) فقط «نقش» را نام برده، پیشنهاد: **گروه را فعلاً نگه داریم ولی برای Facility استفاده نکنیم.** |
| D2 | کاربر چند نقش یا چند دامنه دارد؟ (ابهام ۲۴) | مدل از هر دو پشتیبانی می‌کند. UI فعلاً یک انتساب. |
| D3 | `Person` برای کاربر پنل الزامی بماند؟ | اگر کد ملی و موبایل لازم نیست، `PersonId` اختیاری شود. وگرنه فیلدها به فرم اضافه شوند. |
| D4 | `Email` الزامی بماند؟ | اختیاری شود، چون در سند نیست. |
| D5 | OTP برای ورود ادمین لازم است؟ (ابهام ۴۳) | `LoginResponse` فیلدهایش را دارد. اگر لازم نیست، حذف شوند. |
| D6 | منبع فهرست شعب کجاست؟ | ⚠ سرویس یا جدول موجود شعب. فعلاً `BranchCode` آزاد + Validator. |

---

## ۴. Flowها

### ۴.۱ ورود

```mermaid
flowchart TD
    A[POST Login] --> B{کپچا معتبر؟<br/>GETDEL اتمیک}
    B -- خیر --> E1[InvalidCaptcha]
    B -- بله --> C{حساب قفل است؟<br/>شمارنده Redis}
    C -- بله --> E2[پاسخ عمومی + ثبت Audit]
    C -- خیر --> D{کاربر وجود دارد و رمز درست است؟}
    D -- خیر --> F[افزایش شمارنده + پاسخ عمومی + Audit]
    D -- بله --> G{IsActive؟}
    G -- خیر --> E2
    G -- بله --> H[محاسبه مجوزهای مؤثر]
    H --> I[SessionId تصادفی + JWT با sid، iss، aud، exp]
    I --> J[Redis: session:{sid} = userId، PermissionVersion، مجوزها]
    J --> K[ActiveToken با PanelUserId و SessionId]
    K --> L[کوکی HttpOnly، Secure، SameSite + کوکی Antiforgery]
    L --> M[Audit ورود موفق + پاسخ بدون توکن]
```

**نکتهٔ ترتیب:** پیام «رمز اشتباه» و «کاربر غیرفعال» باید یکسان باشد تا وجود حساب افشا نشود. چک `IsActive` بعد از چک رمز انجام می‌شود.

### ۴.۲ درخواست محافظت‌شده (Admin و Facility)

```mermaid
flowchart TD
    A[درخواست] --> B{JWT معتبر؟ امضا، iss، aud، exp}
    B -- خیر --> U[401]
    B -- بله --> C{session:{sid} در Redis هست؟}
    C -- خیر --> U
    C -- بله --> D{PermissionVersion session == نسخه جاری کاربر؟<br/>permver:{userId}، fallback DB}
    D -- خیر --> U
    D -- بله --> E{درخواست تغییردهنده است؟}
    E -- بله --> F{Antiforgery معتبر؟}
    F -- خیر --> X[403]
    E -- خیر --> G
    F -- بله --> G{RequirePermission: کلید در حداقل یک دامنه؟}
    G -- خیر --> X
    G -- بله --> H[Handler: بارگذاری منبع یا اعمال Scope روی Query قبل از صفحه‌بندی]
    H --> I{Can روی منبع هدف؟}
    I -- خیر --> N[404 بدون افشای داده]
    I -- بله --> J[اجرا + Audit عملیات حساس]
```

### ۴.۳ تغییر دسترسی (نقش، انتساب، override، فعال‌سازی)

```mermaid
flowchart TD
    A[درخواست تغییر] --> B{RequirePermission}
    B -- خیر --> X[403]
    B -- بله --> C{ضد ارتقا: ویرایشگر خودش این مجوز و دامنه را دارد؟}
    C -- خیر --> X
    C -- بله --> D{قواعد: نقش سیستمی، آخرین ادمین، سازگاری دامنه با AllowedScopeType، RowVersion}
    D -- نقض --> V[422 یا 409]
    D -- بله --> E[شروع تراکنش]
    E --> F[ثبت تغییر]
    F --> G[PermissionVersion++ برای همه کاربران متاثر]
    G --> H[SecurityAuditLog + Outbox Event]
    H --> I[Commit]
    I --> J[حذف session ها و به‌روزرسانی permver در Redis]
    J -. اگر Redis شکست خورد .-> K[Outbox تکرار می‌کند؛ تا آن موقع چک نسخه در ۴.۲ از DB جلوی دسترسی قدیمی را می‌گیرد]
```

**کاربران متأثر برای هر رویداد:**

| رویداد | کاربران متأثر |
|---|---|
| تغییر مجوزهای نقش یا گروه | همهٔ کاربران دارای آن نقش یا گروه |
| غیرفعال شدن نقش یا گروه | همان |
| تغییر انتساب یا override کاربر | همان کاربر |
| غیرفعال شدن کاربر، تغییر رمز یا Reset رمز | همان کاربر |
| غیرفعال شدن یک Permission | همهٔ کاربرانی که از هر مسیری آن را دارند |

### ۴.۴ ساخت کاربر پنل

```mermaid
flowchart TD
    A[POST PanelUsers] --> B{admin.users.write}
    B -- خیر --> X[403]
    B -- بله --> C[Validator جدول ۶.۹ + نرمال‌سازی؛ رمز نرمال نمی‌شود]
    C --> D{یکتایی UserName و UserCode}
    D -- تکراری --> V[409]
    D -- بله --> E{هر انتساب: دامنه سازگار با AllowedScopeType + ضد ارتقا}
    E -- خیر --> X
    E -- بله --> F[ساخت Person در صورت نیاز D3 + PanelUser + Assignments در یک تراکنش]
    F --> G[Audit بدون رمز]
    G --> H[201]
```

### ۴.۵ خروج

```mermaid
flowchart LR
    A[POST Logout + Antiforgery] --> B[حذف session:{sid}] --> C[غیرفعال کردن ActiveToken] --> D[پاک کردن کوکی‌ها] --> E[Audit]
```

---

## ۵. مقایسه با تحلیل AI دیگر

| موضوع | AI دیگر | این تحلیل | داوری |
|---|---|---|---|
| موجودی endpointها | ۱۳ گروه منطقی؛ گفته فایلی در دسترس نیست | **۲۰ endpoint دقیق** از کد فرستاده‌شده | AI دیگر کدی را که در گفتگو بود استفاده نکرد. مثلاً «ایجاد و ویرایش کاربر» را «نیازمند بررسی» زده، در حالی که از کنترلر قطعی است که **وجود ندارد**. |
| مهم‌ترین ایراد | به‌صورت کلی گفته «وجود Endpoint به معنی امنیت Handler نیست» | **۹ endpoint تغییردهنده بدون چک مجوز** مشخص شده | دقیق‌تر و قابل تیکت. |
| `MainMenu` بی‌نام | اشاره کرده | ✅ | یکسان |
| Logout با GET | اشاره کرده | ✅ + پارامتر بی‌استفاده | یکسان |
| گروه | `GroupMembership` جدا پیشنهاد داده | گروه در کد فعلی **همان `RoleEntity` با `Kind=1`** است و عضویتش همان `PanelUserRole` | AI دیگر ساختار موجود را ندیده بود. جدول جدید لازم نیست، فقط تصمیم D1. |
| Session | Entity جدید | همان `ActiveTokenModel` + Redis موجود، با دو فیلد اضافه | تغییر کمتر. |
| مشتریان (`UserEntity`، `UserServiceAccess`) | اشاره نکرده | تفکیک دو نوع کاربر | جاافتاده در تحلیل AI دیگر. |
| `Email` و `PersonId` الزامی | اشاره نکرده | D3 و D4 | جاافتاده؛ ساخت کاربر را مستقیم بلاک می‌کند. |
| `RequirePanelRole` با نام نقش | — | باید با کلید مجوز جایگزین شود | جاافتاده. |
| Audit ناقص در `UpdateRole` | — | `Token` پاس نمی‌شود | جاافتاده. |
| CSRF | در Flow نیامده | در ۴.۲ و Logout | جاافتاده در تحلیل AI دیگر. |
| ترتیب چک `IsActive` در Login | قبل از رمز | **بعد از رمز با پیام یکسان** | ترتیب AI دیگر می‌تواند وجود حساب را افشا کند. |
| Scope قبل از صفحه‌بندی | ✅ | ✅ | نکتهٔ خوب AI دیگر؛ در ۴.۲ آمده. |
| ابطال با Outbox و نسخه | ✅ | ✅ | یکسان |
| مدل دامنه‌دار و ضد ارتقا | ✅ | ✅ | یکسان |

---

## ۶. ترتیب اصلاح پیشنهادی

1. **فوری (امنیتی، مستقل از سند جدید):**
   - `RequirePermission` روی همهٔ ۲۰ endpoint با کلیدهای موقت
   - حذف `[Anonymous]` از `MainMenu`
   - Logout به POST
   - فعال کردن کپچا
   - Antiforgery
2. **مدل:**
   - `Permission` مستقل
   - `UserRoleAssignment` دامنه‌دار
   - override
   - `PermissionVersion`
   - migration امن نقش‌های قدیمی
3. **Login و نشست:** `SessionId`، چک نسخه، ابطال، Audit امنیتی.
4. **قابلیت‌های جدید:** ساخت و ویرایش کاربر، انتساب، override، Reset رمز، `Me`.
5. **اتصال به Facility:** پکیج مشترک احراز هویت، Lookup شرکت‌ها، رویدادهای Audit.

---

## ۷. فایل‌هایی که برای تأیید موارد ⚠ لازم است

- پیاده‌سازی `AuthenticationUserAdminByCookie` و `RequirePanelRole`
- Handlerهای `CreateRole`، `UpdateRole`، `SetPanelUserActive`، `MainMenuQuery`، `LogoutQuery`
- `CheckPanelUserByUserNameAsync` در `UserRepository`
- `IdentityDbContext` و کانفیگ Entityها

بعد از این فایل‌ها، ستون «⚠» به وضعیت قطعی تبدیل می‌شود و جدول هر endpoint به این شکل کامل می‌شود: Route → Handler → Entity → مجوز → Scope → Audit → ایراد → اصلاح.
