## راهنمای Flowها — ترتیب صدا زدن Endpointها

**احراز هویت:** بعد از `Login` کوکی HttpOnly خودکار با هر درخواست می‌رود (در فرانت `withCredentials: true`). توکن در بدنهٔ پاسخ نیست.

**آدرس پایه:** Identity (Admin.Api) = `http://localhost:5079`؛ مسیرهای `/Internal/...` فقط سرویس‌به‌سرویس‌اند. همهٔ مسیرهای این سند کامل و نسبت به همین آدرس نوشته شده‌اند.

**قواعد عمومی فرانت**

| پاسخ | معنی | کار فرانت |
|---|---|---|
| `401` | نشست نامعتبر، منقضی یا **باطل‌شده بعد از تغییر دسترسی** | پاک کردن وضعیت و رفتن به صفحهٔ ورود |
| `403` | کاربر این مجوز را ندارد | پیام «دسترسی ندارید»؛ دکمه‌اش اصلاً نباید نمایش داده شده باشد |
| پیام «هم‌زمان تغییر کرده» | RowVersion قدیمی است | دوباره GET و نمایش فرم با داده‌های جدید |

**RowVersion:** هر GET جزئیات (نقش، کاربر) `rowVersion` برمی‌گرداند؛ در PUT همان را بی‌تغییر برگردان.

---

### F1 — ورود و بارگذاری پنل (R1، R2، R3)
1. `GET /Authentication/Generate` ← تصویر کپچا + `captchaToken`
2. `POST /Authentication/Login` ← `{ username, password, captchaToken, captchaValue }`
   - کپچا یک‌بارمصرف است؛ بعد از خطا دوباره `Generate`.
   - بعد از ۵ تلاش ناموفق، ورود موقتاً قفل می‌شود.
3. `GET /Authentication/Me` ← نقش‌ها و `permissions[].key`
4. `GET /Authentication/MainMenu` ← تب‌های مجاز
5. فرانت هر دکمه را فقط وقتی **رندر** می‌کند که کلیدش در `Me.permissions` باشد (نه disabled).

### F2 — خروج
1. `POST /Authentication/Logout` ← کوکی پاک می‌شود. (قبلاً GET بود.)

### F3 — تغییر رمز خود کاربر
1. `POST /Authentication/ChangePassword` ← `{ currentPassword, newPassword, confirmNewPassword }`
2. بقیهٔ نشست‌های کاربر (مرورگرهای دیگر) 401 می‌گیرند؛ همین نشست باز می‌ماند.

---

### F4 — تعریف نقش جدید (R4)
1. `GET /UserManagement/Accesses/Tree` ← درخت چک‌باکس‌ها
2. `POST /UserManagement/Roles` ← `{ title, persianTitle, description, allowedScopeType, permissionIds[] }`
   - `allowedScopeType`: 0 سراسری، 1 شعبه، 2 شرکت.
   - فقط مجوزهایی را می‌توانی بدهی که خودت داری.
3. پاسخ = جزئیات نقش (با `rowVersion`).

### F5 — ویرایش چک‌باکس‌های یک نقش (R4، R9)
1. `GET /UserManagement/Roles/{id}` ← `permissionIds[]` + `rowVersion`
2. `GET /UserManagement/Accesses/Tree`
3. `PUT /UserManagement/Roles/{id}/Permissions` ← `{ permissionIds[] (لیست کامل), rowVersion }`
4. **همهٔ کاربران این نقش** در درخواست بعدی 401 می‌گیرند و باید دوباره وارد شوند.

### F5b — جدول دسترسی همهٔ نقش‌ها با یک دکمه (نمونهٔ پنل)
1. `GET /UserManagement/AccessMatrix?kind=0` ← نقش‌ها با `permissionIds[]` و `rowVersion` + مجوزها
2. `PUT /UserManagement/AccessMatrix` ← `{ roles: [ { roleId, permissionIds[] (لیست کامل), rowVersion } ] }` فقط نقش‌های تغییرکرده
3. همه یا هیچ: اگر یک نقش خطا داشته باشد هیچ نقشی تغییر نمی‌کند.

### F6 — غیرفعال کردن نقش
1. `PUT /UserManagement/Roles/{id}/Active` ← `{ isActive: false }` (نقش سیستمی ممکن نیست)

---

### F7 — تعریف کاربر شعبه (R5، R7)
1. `GET /Lookups/Roles` ← نقش‌ها با `allowedScopeType`
2. کاربر نقش «کاربر شعبه» (`allowedScopeType = 1`) را انتخاب می‌کند ← فرم فیلد شعبه نشان می‌دهد.
3. نام و کد شعبه را کاربر وارد می‌کند (نمونهٔ پنل)؛ `GET /Lookups/Branches` فقط اگر منبع شعب مشخص شد (D6).
4. `POST /UserManagement/PanelUsers`
```json
{ "userName": "ali.rezaei", "password": "Str0ng!Pass", "fullName": "علی رضایی", "userCode": "U10234",
  "branchCode": "150002", "branchName": "شعبه بازار تهران",
  "assignments": [ { "roleId": 3, "scope": { "scopeType": 1, "scopeId": "150002" } } ] }
```
`branchCode/branchName` پروفایل و «ثبت‌کننده» است؛ دسترسی از `scope` انتساب می‌آید.

### F8 — تعریف کاربر شرکت (مدیر شرکت / منابع انسانی) (R5، R7)
1. `GET /Lookups/Roles` ← نقش با `allowedScopeType = 2`
2. `GET /Lookups/Companies?term=...` ← شرکت‌ها از سرویس Facility
3. `POST /UserManagement/PanelUsers` با `scope: { scopeType: 2, scopeId: "<شناسهٔ شرکت>" }`

### F9 — ویرایش اطلاعات کاربر
1. `GET /UserManagement/PanelUsers/{id}` ← `rowVersion`
2. `PUT /UserManagement/PanelUsers/{id}` ← `{ fullName, userCode, branchCode, branchName, email, rowVersion }`

### F10 — تغییر نقش‌ها/دامنه‌های کاربر (R7، R9)
1. `GET /UserManagement/PanelUsers/{id}` ← `roles[]` + `rowVersion`
2. `GET /Lookups/Roles` (+ `Branches` یا `Companies`)
3. `PUT /UserManagement/PanelUsers/{id}/Assignments` ← `{ assignments[] (لیست کامل), rowVersion }`
4. کاربر فوراً خارج می‌شود.

### F11 — چک‌باکس دسترسی به‌ازای کاربر (R6، R9)
1. `GET /UserManagement/PanelUsers/{id}` ← `overrides[]` + `rowVersion`
2. `GET /UserManagement/PanelUsers/{id}/EffectivePermissions` ← مجوزهای فعلی با منبع (نقش / استثنا)
3. `GET /UserManagement/Accesses/Tree`
4. `PUT /UserManagement/PanelUsers/{id}/Permissions`
```json
{ "overrides": [ { "permissionId": 41, "effect": 2, "scope": { "scopeType": 1, "scopeId": "1234" } } ],
  "rowVersion": "AAAAAAAACAE=" }
```
   `effect`: 1 اعطا، 2 سلب (سلب بر نقش غلبه می‌کند).

### F12 — غیرفعال کردن کاربر (R11، R9)
1. `PUT /UserManagement/PanelUsers/{id}/Active` ← `{ isActive: false }` (قبلاً QueryString بود)
   - خودت را نمی‌توانی غیرفعال کنی؛ آخرین ادمین غیرفعال نمی‌شود.

### F13 — بازنشانی رمز / خروج اجباری (R9)
- `POST /UserManagement/PanelUsers/{id}/ResetPassword` ← `{ newPassword }`
  - رمز خودت را با این Endpoint عوض نکن (خطا)؛ از `ChangePassword` استفاده کن.
  - رمز کاربری را که مجوزی دارد که تو نداری نمی‌توانی بازنشانی کنی (ضد ارتقا).
- `POST /UserManagement/PanelUsers/{id}/RevokeSessions`

---

### F14 — شعبهٔ دیجیتال: فقط مشاهده (R8)
1. `Me` ← فقط کلیدهای `*.read`؛ هیچ دکمهٔ ثبت/ویرایش رندر نمی‌شود.
2. `GET /UserManagement/AccessMatrix` ← ماتریس نقش × مجوز
3. `GET /UserManagement/PanelUsers` و `GET /UserManagement/PanelUsers/{id}`

### F15 — گزارش تغییرات کاربران (R10)
1. `GET /UserManagement/SecurityAudit?targetType=PanelUser&from=...&to=...&page=1&pageSize=20`
   - فیلترها: `action` (مثل `User.Created`، `Role.PermissionsChanged`، `Login.Failed`)، `targetType`، `targetId`، `actorPanelUserId`.

---

**کلیدهای مجوز:** `admin.permissions.read|write` · `admin.roles.read|write` · `admin.groups.read|write` · `admin.users.read|write|assign|reset-password|revoke-sessions` · `admin.audit.read`

---

### F16 — سرویس Facility (سرویس‌به‌سرویس)
`POST /Internal/Authorization/Resolve` با هدر `X-Api-Key` ← `{ token }` → کاربر، شعبه، نسخهٔ دسترسی و `grants[]`.
Facility با همین پاسخ هر Endpoint را با کلید و دامنهٔ شرکت/شعبه چک می‌کند. Flowهای تب‌های دیگر در Swagger سرویس Facility است.
