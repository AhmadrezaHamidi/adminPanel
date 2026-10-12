# AdminPanel — مشخصات هر نیاز (R1 تا R11)

برای هر نیاز: Endpoint، Command/Query، ورودی، خروجی، مجوز و قواعد.
همهٔ خروجی‌ها داخل `BaseMessageResponse<T>` پروژه برمی‌گردند.
فیلدهایی که با `🚫` علامت خورده‌اند `[JsonIgnore]` هستند (از مسیر یا سرور پر می‌شوند و در Swagger نمی‌آیند).

**خطاهای مشترک:** `400` ورودی نامعتبر · `401` نشست نامعتبر/منقضی/باطل‌شده · `403` بدون مجوز · `404` پیدا نشد یا خارج از دامنه · `409` تکراری یا تغییر هم‌زمان (RowVersion)

---

## R1 — ورود با نام کاربری، رمز و کپچا
**سند:** جدول ۶.۱

### `GET Authentication/Generate` — دریافت کپچا
| | |
|---|---|
| Query | `GenerateCaptchaQuery` (موجود) |
| ورودی | — |
| خروجی | تصویر کپچا + `CaptchaToken` (موجود) |
| مجوز | Anonymous |

### `POST Authentication/Login`
| | |
|---|---|
| Query | `LoginQuery` (موجود؛ اعتبارسنجی از `LoginRequest` اضافه شود) |
| مجوز | Anonymous |

**ورودی**
| فیلد | نوع | قاعده |
|---|---|---|
| `username` | string | الزامی، ۴–۳۰، `^[a-zA-Z0-9_.-]+$` |
| `password` | string | الزامی، ≤۵۰ |
| `captchaToken` | Guid | الزامی |
| `captchaValue` | string | الزامی، ≤۱۰ |

```json
{ "username": "admin", "password": "P@ssw0rd!", "captchaToken": "3f2a…", "captchaValue": "7KQ9" }
```

**خروجی** — `LoginResultDto`
| فیلد | نوع |
|---|---|
| `userName` | string |
| `fullName` | string? |
| `expiresAt` | DateTime |

توکن فقط در کوکی HttpOnly ست می‌شود (در بدنه نیست).

**قواعد:** کپچا اتمیک و یک‌بارمصرف · قفل موقت بعد از N تلاش ناموفق (🔒 عدد N) · پیام خطای «کاربر نیست»، «رمز اشتباه» و «غیرفعال» یکسان · چک `IsActive` بعد از چک رمز · ثبت `Login.Succeeded` / `Login.Failed` در لاگ امنیتی.

---

## R2 — تب‌های غیرمجاز کاملاً مخفی
**سند:** معیار دسترسی ۱

### `GET Authentication/MainMenu`
| | |
|---|---|
| Query | `MainMenuQuery` (موجود) — 🚫 `Token` از کوکی |
| ورودی | — |
| خروجی | درخت منو (مدل فعلی `PanelMenuModel`) |
| مجوز | لاگین (قبلاً Anonymous بود) |

**قاعده:** منو فقط اگر کاربر `RequiredPermission` آن را در حداقل یک دامنه داشته باشد برمی‌گردد؛ منوی والدی که هیچ فرزند مجاز ندارد هم حذف می‌شود.

---

## R3 — دکمه‌ها برای نقش «فقط مشاهده» نمایش داده نشود
**سند:** تعریف شعبهٔ دیجیتال

### `GET Authentication/Me`
| | |
|---|---|
| Query | `GetMeQuery` |
| ورودی | — |
| مجوز | لاگین |

**خروجی** — `MeDto`
| فیلد | نوع | توضیح |
|---|---|---|
| `id` | int | |
| `userName` | string | |
| `fullName` | string? | |
| `userCode` | string? | |
| `roles[]` | `MeRoleDto` | `roleId`، `persianTitle`، `scopeType`، `scopeId` |
| `permissions[]` | `MePermissionDto` | `key` + `scopes[]` (`scopeType`، `scopeId`) |
| `permissionVersion` | int | فرانت اگر عوض شد، `Me` را دوباره بگیرد |

```json
{ "permissions": [
    { "key": "admin.users.read",  "scopes": [ { "scopeType": 0, "scopeId": null } ] },
    { "key": "admin.users.write", "scopes": [ { "scopeType": 0, "scopeId": null } ] } ] }
```

**قاعده فرانت:** دکمه‌ای که کلیدش در `permissions` نیست **رندر نشود** (نه disabled). این فقط ظاهر است؛ چک واقعی سمت سرور با `[RequirePermission]` انجام می‌شود.

---

## R4 — تعریف نقش و تعیین دسترسی‌ها با چک‌باکس
**سند:** US-A3، نکات تکمیلی

### `GET UserManagement/Accesses/Tree` — درخت مجوزها برای چک‌باکس‌ها
| | |
|---|---|
| Query | `GetPermissionTreeQuery` |
| ورودی (Query) | `serviceName?` (Admin / Facility) |
| خروجی | `PermissionTreeNodeDto[]`: `id`، `key`، `kind` (0 گروه، 1 مشاهده، 2 عملیات)، `title`، `description`، `isActive`، `children[]` |
| مجوز | `admin.permissions.read` یا `admin.roles.read` یا `admin.users.read` |

### `GET UserManagement/Roles` — لیست
| | |
|---|---|
| Query | `SearchRolesQuery` — 🚫 `Kind` |
| ورودی (Query) | `term?`، `page` (۱+)، `pageSize` (۱–۱۰۰)، `isActive?` |
| خروجی | `PagedResponse<RoleListItemDto>`: `id`، `title`، `persianTitle`، `kind`، `allowedScopeType`، `isSystem`، `isActive`، `userCount`، `createdAt` |
| مجوز | `admin.roles.read` |

### `GET UserManagement/Roles/{id}` — جزئیات
| | |
|---|---|
| Query | `GetRoleQuery` — 🚫 `Id`، 🚫 `Kind` |
| خروجی | `RoleDetailsDto`: همهٔ فیلدهای لیست + `description`، `permissionIds[]`، `createdBy`، `updatedAt`، `updatedBy`، **`rowVersion`** |
| مجوز | `admin.roles.read` |

### `POST UserManagement/Roles` — ایجاد
| | |
|---|---|
| Command | `CreateRoleCommand` — 🚫 `Kind` |
| خروجی | `RoleDetailsDto` |
| مجوز | `admin.roles.write` |

| فیلد | نوع | قاعده |
|---|---|---|
| `title` | string | الزامی، ۲–۱۰۰، لاتین `^[a-zA-Z0-9_.-]+$`، یکتا به‌ازای نوع |
| `persianTitle` | string | الزامی، ۲–۱۰۰ |
| `description` | string? | ≤۵۰۰ |
| `allowedScopeType` | 0/1/2 | الزامی؛ سراسری / شعبه / شرکت |
| `permissionIds` | int[] | اختیاری |

```json
{ "title": "branch_supervisor", "persianTitle": "ناظر شعبه", "allowedScopeType": 1, "permissionIds": [12, 15] }
```

### `PUT UserManagement/Roles/{id}` — ویرایش اطلاعات
| | |
|---|---|
| Command | `UpdateRoleCommand` — 🚫 `Id`، 🚫 `Kind` |
| ورودی | `title`، `persianTitle`، `description`، `allowedScopeType`، **`rowVersion`** (از GET) |
| خروجی | `RoleDetailsDto` |
| مجوز | `admin.roles.write` |

**قواعد:** تغییر `allowedScopeType` برای نقش سیستمی یا نقشی که انتساب دارد ممنوع · RowVersion قدیمی ← `409`.

### `PUT UserManagement/Roles/{id}/Permissions` — چک‌باکس‌های نقش
| | |
|---|---|
| Command | `UpdateRolePermissionsCommand` — 🚫 `Id`، 🚫 `Kind` |
| ورودی | `permissionIds[]` (لیست کامل)، `rowVersion` |
| خروجی | `RoleDetailsDto` |
| مجوز | `admin.roles.write` |

```json
{ "permissionIds": [3, 4, 7, 12], "rowVersion": "AAAAAAAAB9E=" }
```

**قواعد:** جایگزینی کامل · مجوز غیرفعال قابل انتخاب نیست · **همهٔ کاربران این نقش خارج می‌شوند** (R9) · لاگ `Role.PermissionsChanged` با لیست قبل و بعد.

### `PUT UserManagement/Roles/{id}/Active`
| | |
|---|---|
| Command | `SetRoleActiveCommand` — 🚫 `Id`، 🚫 `Kind` |
| ورودی | `isActive` (bool) |
| خروجی | bool |
| مجوز | `admin.roles.write` |

**قواعد:** نقش سیستمی قابل غیرفعال‌سازی نیست · کاربران نقش خارج می‌شوند.

---

## R5 — تعریف کاربر (نام کاربری، رمز، نام کامل، کد کاربر، شعبه، نقش)
**سند:** نکات تکمیلی، جدول ۶.۹

### `POST UserManagement/PanelUsers` — ایجاد
| | |
|---|---|
| Command | `CreatePanelUserCommand` |
| خروجی | `PanelUserDetailsDto` |
| مجوز | `admin.users.write` یا `admin.users.assign` (Handler برای انتساب، `assign` را هم چک می‌کند) |

| فیلد | نوع | قاعده |
|---|---|---|
| `userName` | string | الزامی، ۴–۳۰، `^[a-zA-Z0-9_.-]+$`، یکتا |
| `password` | string | الزامی، ۸–۵۰، حرف بزرگ + کوچک + عدد + نماد |
| `fullName` | string | الزامی، ۳–۶۰، فقط فارسی (با نیم‌فاصله) |
| `userCode` | string | الزامی، ۳–۲۰، `^[a-zA-Z0-9]+$`، یکتا |
| `email` | string? | ایمیل معتبر |
| `assignments[]` | `RoleAssignmentInput` | حداقل یکی: `roleId` + `scope { scopeType, scopeId }` |

```json
{
  "userName": "ali.rezaei", "password": "Str0ng!Pass", "fullName": "علی رضایی", "userCode": "U10234",
  "assignments": [ { "roleId": 3, "scope": { "scopeType": 1, "scopeId": "1234" } } ]
}
```
(`scopeType: 1` + `scopeId: "1234"` = همان «نام و کد شعبه» سند)

**خروجی** — `PanelUserDetailsDto`
| فیلد | نوع |
|---|---|
| `id`، `userName`، `fullName`، `userCode`، `email`، `isActive` | |
| `creationTime`، `lastLoginAt`، `lastPermissionChangeAt` | DateTime |
| `roles[]` | `roleId`، `roleTitle`، `scopeType`، `scopeId`، `scopeTitle` |
| `overrides[]` | `permissionId`، `key`، `title`، `effect`، `scopeType`، `scopeId` |
| `rowVersion` | string |

**قواعد:** دامنهٔ هر انتساب باید با `allowedScopeType` نقش یکی باشد · ضد ارتقا: ویرایشگر نمی‌تواند نقشی بدهد که مجوزهایش را خودش ندارد · رمز هش می‌شود و هرگز برنمی‌گردد · 🔒 D3: آیا `Person` باید ساخته شود.

### `PUT UserManagement/PanelUsers/{id}` — ویرایش اطلاعات
| | |
|---|---|
| Command | `UpdatePanelUserCommand` — 🚫 `Id` |
| ورودی | `fullName`، `userCode`، `email?`، `rowVersion` |
| خروجی | `PanelUserDetailsDto` |
| مجوز | `admin.users.write` |

### `GET Lookups/Roles` — Dropdown نقش
| | |
|---|---|
| Query | `GetRoleLookupQuery` |
| ورودی | `kind?` (0 نقش، 1 گروه) |
| خروجی | `RoleLookupDto[]`: `id`، `persianTitle`، `kind`، `allowedScopeType` |
| مجوز | `admin.users.write` یا `admin.users.assign` |

فرانت با `allowedScopeType` می‌فهمد بعد از انتخاب نقش، فیلد «شعبه» نشان دهد یا «شرکت».

### `GET Lookups/Branches` — Dropdown شعبه 🔒 D6
| | |
|---|---|
| Query | `GetBranchLookupQuery` |
| ورودی | `term?` |
| خروجی | `LookupItemDto[]`: `id` (کد شعبه)، `title` |
| مجوز | `admin.users.write` یا `admin.users.assign` |

---

## R6 — چک‌باکس دسترسی به‌ازای هر کاربر
**سند:** نکات تکمیلی

### `GET UserManagement/PanelUsers/{id}/EffectivePermissions`
| | |
|---|---|
| Query | `GetPanelUserEffectivePermissionsQuery(id)` |
| خروجی | `EffectivePermissionsDto`: `permissionVersion`، `grants[]` |
| مجوز | `admin.users.read` |

`grants[]`: `key`، `effect` (1 اعطا، 2 سلب)، `scopeType`، `scopeId`، `source` (مثلاً «نقش: کاربر شعبه» یا «استثنای کاربر»)

### `PUT UserManagement/PanelUsers/{id}/Permissions`
| | |
|---|---|
| Command | `UpdatePanelUserPermissionsCommand` — 🚫 `Id` |
| ورودی | `overrides[]` (لیست کامل)، `rowVersion` |
| خروجی | `PanelUserDetailsDto` |
| مجوز | `admin.users.assign` |

| فیلد هر override | نوع | قاعده |
|---|---|---|
| `permissionId` | int | الزامی |
| `effect` | 1/2 | اعطا یا سلب |
| `scope` | `{ scopeType, scopeId }` | الزامی |

```json
{
  "overrides": [
    { "permissionId": 41, "effect": 2, "scope": { "scopeType": 1, "scopeId": "1234" } }
  ],
  "rowVersion": "AAAAAAAACAE="
}
```
(مثال: کاربر شعبهٔ ۱۲۳۴ با وجود نقشش، اجازهٔ «لغو قرارداد» ندارد)

**قواعد:** سلب بر اعطا غلبه دارد · جایگزینی کامل · کاربر خارج می‌شود (R9) · ضد ارتقا.

درخت مجوزها برای این فرم: همان `GET Accesses/Tree` در R4.

---

## R7 — کاربر شعبه فقط شعبهٔ خودش، کاربر شرکت فقط شرکت خودش
**سند:** بخش ۲.۲

### `PUT UserManagement/PanelUsers/{id}/Assignments`
| | |
|---|---|
| Command | `UpdatePanelUserAssignmentsCommand` — 🚫 `Id` |
| ورودی | `assignments[]` (حداقل یکی، لیست کامل)، `rowVersion` |
| خروجی | `PanelUserDetailsDto` |
| مجوز | `admin.users.assign` |

```json
{
  "assignments": [
    { "roleId": 4, "scope": { "scopeType": 2, "scopeId": "57" } }
  ],
  "rowVersion": "AAAAAAAACAE="
}
```
(مدیر شرکت ۵۷)

### `GET Lookups/Companies`
| | |
|---|---|
| Query | `GetCompanyLookupQuery` |
| ورودی | `term?` |
| خروجی | `LookupItemDto[]`: `id` (شناسهٔ شرکت در Facility)، `title` |
| مجوز | `admin.users.write` یا `admin.users.assign` |
| منبع | سرویس Facility (سرویس‌به‌سرویس) |

**قواعد:** `scopeType` باید با `allowedScopeType` نقش یکی باشد (کاربر شعبه = 1، مدیر/منابع انسانی شرکت = 2) · اعمال دامنه روی داده‌ها در Facility انجام می‌شود (فیلتر Query قبل از صفحه‌بندی).

---

## R8 — شعبهٔ دیجیتال ماتریس و کاربران را فقط ببیند
**سند:** US-C4

### `GET UserManagement/AccessMatrix`
| | |
|---|---|
| Query | `GetAccessMatrixQuery` |
| ورودی (Query) | `kind?`، `serviceName?` |
| خروجی | `AccessMatrixDto`: `roles[]` (`roleId`، `persianTitle`، `kind`، `permissionIds[]`) + `permissions[]` (`PermissionListItemDto`) |
| مجوز | `admin.roles.read` یا `admin.groups.read` |

### `GET UserManagement/PanelUsers`
| | |
|---|---|
| Query | `SearchPanelUsersQuery` |
| ورودی (Query) | `term?`، `page`، `pageSize`، `roleId?`، `scopeType?`، `scopeId?`، `isActive?` |
| خروجی | `PagedResponse<PanelUserListItemDto>`: `id`، `userName`، `fullName`، `userCode`، `isActive`، `creationTime`، `lastLoginAt`، `roles[]` |
| مجوز | `admin.users.read` |

### `GET UserManagement/PanelUsers/{id}`
| | |
|---|---|
| Query | `GetPanelUserQuery(id)` |
| خروجی | `PanelUserDetailsDto` (R5) |
| مجوز | `admin.users.read` |

**قاعده:** `04_seed_permissions.sql` به نقش `digital_branch` فقط کلیدهای `*.read` و `admin.audit.read` می‌دهد؛ همهٔ Endpointهای تغییردهنده برایش `403` و دکمه‌هایشان (R3) مخفی است.

---

## R9 — تغییر دسترسی ← کاربر خارج شود
**سند:** معیار دسترسی ۶

این نیاز Endpoint اختصاصی ندارد؛ **سازوکار** است. هر عملیات زیر `PermissionVersion` کاربران متأثر را در همان تراکنش +۱ می‌کند و درخواست بعدی آن‌ها `401` می‌گیرد:

| Endpoint | کاربران متأثر |
|---|---|
| `PUT Roles/{id}/Permissions`، `PUT Groups/{id}/Permissions` | همهٔ دارندگان نقش/گروه |
| `PUT Roles/{id}/Active`، `PUT Groups/{id}/Active` | همهٔ دارندگان |
| `PUT Accesses/{id}` با `isActive = false` | همهٔ دارندگان آن مجوز |
| `PUT PanelUsers/{id}/Assignments` | همان کاربر |
| `PUT PanelUsers/{id}/Permissions` | همان کاربر |
| `PUT PanelUsers/{id}/Active` | همان کاربر |
| `POST PanelUsers/{id}/ResetPassword` | همان کاربر |
| `POST Authentication/ChangePassword` | بقیهٔ نشست‌های خود کاربر |

### `POST UserManagement/PanelUsers/{id}/RevokeSessions` — خروج اجباری دستی
| | |
|---|---|
| Command | `RevokePanelUserSessionsCommand(id)` |
| ورودی | — |
| خروجی | bool |
| مجوز | `admin.users.revoke-sessions` |

### `POST Authentication/Logout`
| | |
|---|---|
| Query | `LogoutQuery` (موجود) — 🚫 `Token` از کوکی |
| ورودی | — (پارامتر بی‌استفادهٔ قبلی حذف شد) |
| مجوز | لاگین |

**قاعده فرانت:** پاسخ `401` = انتقال به صفحهٔ ورود.

---

## R10 — گزارش تغییرات با فیلتر «کاربر»
**سند:** بخش ۵.۸

### `GET UserManagement/SecurityAudit`
| | |
|---|---|
| Query | `SearchSecurityAuditQuery` |
| مجوز | `admin.audit.read` |

**ورودی (Query)**
| فیلد | نوع | توضیح |
|---|---|---|
| `term`، `page`، `pageSize` | | |
| `action?` | string | مثل `User.Created`، `Role.PermissionsChanged`، `Login.Failed` |
| `targetType?` | string | `PanelUser`، `Role`، `Permission`، `Session` |
| `targetId?` | string | |
| `actorPanelUserId?` | int | چه کسی انجام داده |
| `from?`، `to?` | DateTime | بازهٔ زمانی |

**خروجی** — `PagedResponse<SecurityAuditItemDto>`: `id`، `action`، `actorPanelUserId`، `actorName`، `targetType`، `targetId`، `beforeJson`، `afterJson`، `ip`، `createdAt`

**قواعد:** رمز، هش، توکن و کپچا هرگز در `before/after` نیست · لاگ فقط اضافه می‌شود (ویرایش/حذف ندارد) · همین رویدادها با Outbox به Facility هم ارسال می‌شوند تا در گزارش تغییرات تجمیعی با فیلتر «کاربر» بیایند.

---

## R11 — غیرفعال‌سازی کاربر
**سند:** ماتریس اولیهٔ سند

### `PUT UserManagement/PanelUsers/{id}/Active`
| | |
|---|---|
| Command | `SetPanelUserActiveCommand` — 🚫 `Id` |
| ورودی | `isActive` (bool، **در بدنه**؛ قبلاً QueryString بود) |
| خروجی | bool |
| مجوز | `admin.users.write` |

```json
{ "isActive": false }
```

**قواعد:** غیرفعال‌سازی ← خروج فوری (R9) · آخرین ادمین فعال قابل غیرفعال‌سازی نیست · کاربر نمی‌تواند خودش را غیرفعال کند · لاگ `User.Deactivated`.

---

## Endpointهای خارج از R (Figma یا فنی)

| Endpoint | Command/Query | ورودی | خروجی | مجوز | منبع |
|---|---|---|---|---|---|
| `GET UserManagement/Accesses` | `SearchPermissionsQuery` | `term`، `page`، `pageSize`، `serviceName?`، `isActive?` | `PagedResponse<PermissionListItemDto>` | `admin.permissions.read` | Figma |
| `GET UserManagement/Accesses/{id}` | `GetPermissionQuery(id)` | — | `PermissionDetailsDto` | `admin.permissions.read` | Figma |
| `PUT UserManagement/Accesses/{id}` | `UpdatePermissionCommand` 🚫`Id` | `title`، `description`، `sortOrder`، `isActive` | `PermissionDetailsDto` | `admin.permissions.write` | Figma |
| `Groups/*` (۶ Endpoint) | همان قراردادهای نقش با `Kind = 1` | مثل R4 | مثل R4 | `admin.groups.*` | Figma 🔒 D1 |
| `POST Authentication/ChangePassword` | `ChangeOwnPasswordCommand` 🚫`CurrentToken` | `currentPassword`، `newPassword`، `confirmNewPassword` | bool | لاگین | فنی |
| `POST UserManagement/PanelUsers/{id}/ResetPassword` | `ResetPanelUserPasswordCommand` 🚫`Id` | `newPassword` | bool | `admin.users.reset-password` | فنی |
