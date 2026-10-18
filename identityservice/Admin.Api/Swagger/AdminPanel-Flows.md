## راهنمای Flowها — ترتیب صدا زدن Endpointها

**احراز هویت:** بعد از `Login` کوکی HttpOnly خودکار با هر درخواست می‌رود (در فرانت `withCredentials: true`). توکن در بدنهٔ پاسخ نیست.

**قواعد عمومی فرانت**

| پاسخ | معنی | کار فرانت |
|---|---|---|
| `401` | نشست نامعتبر، منقضی یا **بسته‌شده** (غیرفعال‌سازی، ریست رمز، خروج اجباری) | پاک کردن وضعیت و رفتن به صفحهٔ ورود |
| `403` | کاربر این مجوز را ندارد | پیام «دسترسی ندارید»؛ دکمه‌اش اصلاً نباید نمایش داده شده باشد |

**تغییر دسترسی** (نقش، ماتریس، انتساب، استثنای کاربر) بدون خروج اعمال می‌شود: همین سرور در درخواست بعدی، سرورهای دیگر حداکثر ۳۰ ثانیه بعد (کش مجوز).
`rowVersion` دیگر لازم نیست؛ اگر فرانت بفرستد نادیده گرفته می‌شود.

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
1. `GET /PanelUserManagement/Accesses/Tree` ← درخت چک‌باکس‌ها
2. `POST /PanelUserManagement/Roles` ← `{ title, persianTitle, description, allowedScopeType, permissionIds[] }`
   - `allowedScopeType`: 0 سراسری، 1 شعبه، 2 شرکت.
   - فقط مجوزهایی را می‌توانی بدهی که خودت داری.
3. پاسخ = جزئیات نقش.

### F5 — ویرایش چک‌باکس‌های یک نقش (R4، R9)
1. `GET /PanelUserManagement/Roles/{id}` ← `permissionIds[]`
2. `GET /PanelUserManagement/Accesses/Tree`
3. `PUT /PanelUserManagement/Roles/{id}/Permissions` ← `{ permissionIds[] (لیست کامل) }`
   - `permissionIds` = شناسهٔ ردیف‌های `PanelMenu` که `PermissionKey` دارند؛ منوهای فعلی پروژه (بدون کلید) روی نقش دست نمی‌خورند.
4. مجوز همهٔ کاربران این نقش بدون خروج عوض می‌شود.

### F5b — جدول دسترسی همهٔ نقش‌ها با یک دکمه (نمونهٔ پنل)
1. `GET /PanelUserManagement/AccessMatrix?kind=0` ← نقش‌ها با `permissionIds[]` + مجوزها
2. `PUT /PanelUserManagement/AccessMatrix` ← `{ roles: [ { roleId, permissionIds[] (لیست کامل) } ] }` فقط نقش‌های تغییرکرده
3. همه یا هیچ: اگر یک نقش خطا داشته باشد هیچ نقشی تغییر نمی‌کند.

### F6 — غیرفعال کردن نقش
1. `PUT /PanelUserManagement/Roles/{id}/Active` ← `{ isActive: false }` (نقش سیستمی ممکن نیست)

---

### F7 — تعریف کاربر شعبه (R5، R7)
1. `GET /Lookups/Roles` ← نقش‌ها با `allowedScopeType`
2. کاربر نقش «کاربر شعبه» (`allowedScopeType = 1`) را انتخاب می‌کند ← فرم فیلد شعبه نشان می‌دهد.
3. نام و کد شعبه را کاربر وارد می‌کند (نمونهٔ پنل)؛ `GET /Lookups/Branches` فقط اگر منبع شعب مشخص شد (D6).
4. `POST /PanelUserManagement/PanelUsers`
```json
{ "userName": "ali.rezaei", "password": "Str0ng!Pass", "fullName": "علی رضایی", "userCode": "U10234",
  "branchCode": "150002", "branchName": "شعبه بازار تهران",
  "assignments": [ { "roleId": 3, "scope": { "scopeType": 1, "scopeId": "150002" } } ] }
```
هر کاربر شعبه یک شعبه دارد: `scopeId` باید همان `branchCode` باشد. همهٔ نقش‌های یک کاربر یک نوع دامنه دارند.

### F8 — تعریف کاربر شرکت (مدیر شرکت / منابع انسانی) (R5، R7)
1. `GET /Lookups/Roles` ← نقش با `allowedScopeType = 2`
2. `GET /Lookups/Companies?term=...` ← شرکت‌ها از سرویس Facility
3. `POST /PanelUserManagement/PanelUsers` با `scope: { scopeType: 2, scopeId: "<شناسهٔ شرکت>" }`
   - کاربر شرکت فقط یک شرکت دارد (روی `PanelUser.CompanyId` ذخیره می‌شود).

### F9 — ویرایش اطلاعات کاربر
1. `GET /PanelUserManagement/PanelUsers/{id}`
2. `PUT /PanelUserManagement/PanelUsers/{id}` ← `{ fullName, userCode, branchCode, branchName, email }`
   - تغییر شعبهٔ کاربر شعبه یعنی تغییر دامنهٔ او؛ پاک کردن شعبه برای کاربر شعبه ممکن نیست.

### F10 — تغییر نقش‌ها/دامنه‌های کاربر (R7، R9)
1. `GET /PanelUserManagement/PanelUsers/{id}` ← `roles[]`
2. `GET /Lookups/Roles` (+ `Branches` یا `Companies`)
3. `PUT /PanelUserManagement/PanelUsers/{id}/Assignments` ← `{ assignments[] (لیست کامل) }`
4. مجوز کاربر بدون خروج عوض می‌شود.

### F11 — چک‌باکس دسترسی به‌ازای کاربر (R6، R9)
1. `GET /PanelUserManagement/PanelUsers/{id}` ← `overrides[]`
2. `GET /PanelUserManagement/PanelUsers/{id}/EffectivePermissions` ← مجوزهای فعلی با منبع (نقش / استثنا)
3. `GET /PanelUserManagement/Accesses/Tree`
4. `PUT /PanelUserManagement/PanelUsers/{id}/Permissions`
```json
{ "overrides": [ { "permissionId": 41, "effect": 2 } ] }
```
   `effect`: 1 اعطا، 2 سلب (سلب کلید را از نقش برمی‌دارد). استثنا دامنهٔ جدا ندارد؛ همان دامنهٔ کاربر است.

### F12 — غیرفعال کردن کاربر (R11، R9)
1. `PUT /PanelUserManagement/PanelUsers/{id}/Active` ← `{ isActive: false }` (قبلاً QueryString بود)
   - خودت را نمی‌توانی غیرفعال کنی؛ آخرین ادمین غیرفعال نمی‌شود.

### F13 — بازنشانی رمز / خروج اجباری (R9)
- `POST /PanelUserManagement/PanelUsers/{id}/ResetPassword` ← `{ newPassword }`
  - رمز خودت را با این Endpoint عوض نکن (خطا)؛ از `ChangePassword` استفاده کن.
  - رمز کاربری را که مجوزی دارد که تو نداری نمی‌توانی بازنشانی کنی (ضد ارتقا).
- `POST /PanelUserManagement/PanelUsers/{id}/RevokeSessions`

---

### F14 — شعبهٔ دیجیتال: فقط مشاهده (R8)
1. `Me` ← فقط کلیدهای `*.read`؛ هیچ دکمهٔ ثبت/ویرایش رندر نمی‌شود.
2. `GET /PanelUserManagement/AccessMatrix` ← ماتریس نقش × مجوز
3. `GET /PanelUserManagement/PanelUsers` و `GET /PanelUserManagement/PanelUsers/{id}`

### F15 — گزارش تغییرات کاربران (R10)
1. `GET /PanelUserManagement/SecurityAudit?targetType=PanelUser&from=...&to=...&page=1&pageSize=20`
   - فیلترها: `action` (مثل `User.Created`، `Role.PermissionsChanged`، `Login.Failed`)، `targetType`، `targetId`، `actorPanelUserId`.

---

**کلیدهای مجوز:** `admin.permissions.read|write` · `admin.roles.read|write` · `admin.groups.read|write` · `admin.users.read|write|assign|reset-password|revoke-sessions` · `admin.audit.read`

---

### F16 — سرویس Facility (سرویس‌به‌سرویس)
`POST /Internal/Authorization/Resolve` با هدر `X-Api-Key` ← `{ token }` → کاربر، شعبه و `grants[]` (هر کلید با دامنهٔ کاربر).
Facility با همین پاسخ هر Endpoint را با کلید و دامنهٔ شرکت/شعبه چک می‌کند. Flowهای تب‌های دیگر در Swagger سرویس Facility است.
