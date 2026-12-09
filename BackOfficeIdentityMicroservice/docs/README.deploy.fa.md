# راهنمای استقرار Stage و Production (برای دواپس)

این راهنما برای کسی است که BackOffice.Identity، FacilityContracts، ResourceSample و Kong را روی Stage یا Production بالا می‌آورد.
قاعدهٔ اصلی: **همهٔ mockها فقط در `ASPNETCORE_ENVIRONMENT=Development` هستند.** هر محیط دیگری با سرویس‌های واقعی کار می‌کند
و اگر تنظیمی کم باشد یا تنظیم مخصوص Development در آن باشد، سرویس اصلاً بالا نمی‌آید و فهرست کامل مشکل‌ها را در لاگ شروع می‌نویسد.

## ۱. Development چه چیزهایی را mock می‌کند

| سرویس | در Development | در Stage و Production |
|---|---|---|
| کد ورود (OTP) | همیشه `123456` | ۶ رقم تصادفی (CSPRNG) |
| پیامک | ارسال نمی‌شود، فقط یک خط لاگ `[mock]` | API واقعی پیامک (`Sms:*`) |
| شاهکار | همیشه «تطبیق دارد» | API واقعی شاهکار (`Shahkar:*`) |
| Redis | لازم نیست (کش حافظه) | اجباری |
| Migration و ادمین اولیه | خودکار (`Development:ApplyMigrations`، `Development:SeedData`) | دستی، بخش ۵ و ۶ |
| قراردادهای تسهیلات (FacilityContracts) | قراردادهای نمونه (`UseSampleSource`) | منبع واقعی لازم است، بخش ۴ |

کد: `Infrastructure.Services/Development/DevelopmentMocks.cs` (mockها) و `ExternalServicesGuard.cs` (بررسی شروع).
توسعه‌دهنده‌ای که بخواهد از سیستم خودش پیامک و شاهکار واقعی را امتحان کند، `Development:UseMocks=false` می‌گذارد.

## ۲. چک‌لیست راه‌اندازی (به ترتیب)

1. Secretها در secret store یا متغیر محیطی گذاشته شوند (بخش ۷)، نه در `appsettings.json`.
2. SQL Server و Redis آماده باشند؛ Redis مشترک بین BackOffice.Identity، FacilityContracts و ResourceSample.
3. Migration با `--migrate` اجرا شود (بخش ۵).
4. دسترسی‌ها و ادمین اولیه ساخته شوند (بخش ۶، هنوز تصمیم باز است).
5. BackOffice.Identity با `ASPNETCORE_ENVIRONMENT=Staging` یا `Production` بالا بیاید و لاگ شروع خطای `configuration is not ready` نداشته باشد.
6. Kong با `kong.yml` همین مخزن، **ip-restriction روشن** (بخش ۸) و origin واقعی پنل در CORS.
7. nginx یا Kong گواهی TLS داشته باشد؛ پنل فقط روی HTTPS (بخش ۹).
8. Probeها روی پورت داخلی سرویس (بخش ۱۰).
9. Smoke test (بخش ۱۲).

## ۳. تنظیمات BackOffice.Identity

متغیر محیطی همان کلید است با `__` به‌جای `:`؛ مثلاً `ConnectionStrings:Redis` می‌شود `ConnectionStrings__Redis`.
ستون «شروع» یعنی بدون آن سرویس بالا نمی‌آید (`ExternalServicesGuard`).

| کلید | مقدار Stage/Production | شروع | توضیح |
|---|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Staging` یا `Production` | | هرگز `Development`. Dockerfile چیزی نمی‌گذارد یعنی `Production`. |
| `Kestrel:Endpoints:Http:Url` | `http://+:8080` | | `appsettings.json` روی `localhost:7095` است؛ در کانتینر باید 8080 باشد. |
| `ConnectionStrings:DefaultConnection` | رشتهٔ SQL Server (secret) | اجباری | دیتابیس `OmidBank.AdminPanel`، schema `admin`. |
| `ConnectionStrings:Redis` | مثلاً `redis:6379` (secret اگر رمز دارد) | اجباری | کپچا و اعلام logout به سرویس‌های دیگر. |
| `Sms:BaseUrl` | آدرس API پیامک | اجباری | |
| `Sms:SendPath` | پیش‌فرض `/api/sms/send-activation-code` | | نام فیلدها با API واقعی چک شود (`mobile`، `message`). |
| `Sms:ApiKey` | secret | | در هدر `X-Api-Key` فرستاده می‌شود. |
| `Sms:LoginTemplate` | پیش‌فرض `کد ورود پنل: {0}` | | پیشنهاد: «… این کد را به هیچ‌کس ندهید». |
| `PanelUsers:ShahkarEnabled` | `true` | Production: باید `true` | Stage می‌تواند `false` باشد اگر به شاهکار دسترسی ندارد. |
| `PanelUsers:TemporaryPasswordHours` | `48` | | رمز موقت (ریست ادمین یا کاربر تازه) بعد از این مدت کار نمی‌کند؛ `0` = بدون انقضا. رمز را سرور می‌سازد و پیامک می‌کند (`Sms:TemporaryPasswordTemplate`). |
| `Shahkar:BaseUrl` | آدرس API شاهکار | اجباری وقتی شاهکار روشن است | |
| `Shahkar:MatchPath` / `Shahkar:ApiKey` | پیش‌فرض `/api/shahkar/match` / secret | | |
| `IpRestriction:AllowedNetworks:0` | CIDR شبکه‌های مجاز (شعب، ستاد، استخر VPN) | اجباری | فقط این شبکه‌ها پنل را می‌بینند؛ بقیه 403. بخش ۸-۱. |
| `ForwardedHeaders:KnownNetworks:0` | CIDR شبکهٔ Kong، مثلاً `172.28.0.0/16` | | بدون آن همه کاربران IP کونگ را دارند و throttle و لاگ امنیتی IP واقعی را نمی‌بینند. |
| `Cors:Origins` | خالی | | پشت Kong، CORS فقط کار Kong است. |
| `Login:MaxSessions` | `1` | | نشست هم‌زمان هر کاربر. |
| `Login:SessionLifetimeHours` | `2` | | عمر مطلق نشست از لحظهٔ ورود (فعال یا نه). کوکی‌ها Expires ندارند و با بستن مرورگر پاک می‌شوند. |
| `Login:IdleTimeoutMinutes` | `15` | | `0` یعنی خاموش؛ خاموش نکنید. |
| `Login:StepUpMinutes` | `5` | | مدت اعتبار step-up (رمز دوباره) برای کارهای حساس ادمین؛ `0` یعنی خاموش. |
| `Login:OtpMaxWrongCodes` | `10` | | کد پیامکی اشتباه هر کاربر (در همهٔ challengeها) که در پنجرهٔ زیر قفل می‌کند؛ `0` یعنی خاموش. |
| `Login:OtpWrongCodesWindowMinutes` | `60` | | پنجرهٔ شمارش کد اشتباه از اولین اشتباه. |
| `Login:OtpLockMinutes` | `30` | | مدت قفل مرحلهٔ پیامکی کاربر، حتی با رمز درست. |
| `Login:OtpMaxSmsPerDay` | `10` | | سقف پیامک کد ورود هر کاربر در روز (تاریخ محلی سرور)؛ `0` یعنی خاموش. |
| `RateLimiting:LoginPerMinute` | `100` | | سقف داخل سرویس برای هر IP، پشت سقف Kong. |
| `Login:SprayMaxUserNames` / `Login:SprayWindowMinutes` | `10` / `15` | | password spraying: اگر از یک IP برای این تعداد نام کاربری **متفاوت** رمز اشتباه بیاید، مرحلهٔ ورود آن IP تا پایان بازه بسته می‌شود (رویداد امنیتی `IpLocked`). شمارنده در همان Redis است و فقط هش نام کاربری را نگه می‌دارد. `0` = خاموش. |
| `Password:MaxAgeDays` | `90` | | |
| `Captcha:Length` / `Captcha:ExpireSeconds` | `6` / `120` | | |
| `SessionRevocation:Channel` | `admin-panel:sessions:revoked` | | باید با `BackOfficeIdentity:RevocationChannel` دو سرویس دیگر یکی باشد. |
| `Maintenance:Enabled` / `Interval` / `DormantAfter` | `true` / `01:00:00` / `90.00:00:00` | | تعلیق خودکار کاربر بدون ورود. |
| `Sod:Conflicts` | فهرست جفت نقش‌های ناسازگار | | |

این کلیدها **نباید** بیرون از Development باشند (سرویس بالا نمی‌آید): `Otp:TestMode`، `Development:UseMocks`،
`Development:ApplyMigrations`، `Development:SeedData`، `Development:AdminPassword`.

### هشدار امنیتی و پیامک اطلاع‌رسانی

- `Notices:LoginEnabled` و `Notices:PasswordChangedEnabled`: پیامک به خود کاربر بعد از ورود موفق و بعد از تغییر یا ریست رمز (قالب‌ها `LoginTemplate` و `PasswordChangedTemplate`). ارسال ناموفق فقط لاگ می‌شود. پیامک اطلاع‌رسانی از همان `Sms:SendPath` می‌رود؛ دواپس باید تأیید کند که این endpoint متن آزاد را می‌پذیرد.
- `SecurityAlerts`: هر `Interval` رویدادهای `Window` اخیر با `Rules` شمرده می‌شود (مثلاً ۲۰ ورود ناموفق از یک IP). قانونی که فعال شود یک رویداد `SecurityAlert` ثبت می‌کند، لاگ `SecurityAlert` در سطح Critical می‌نویسد (برای Alert در Kibana) و اگر `SecurityAlerts:Mobiles` پر باشد به آن شماره‌ها پیامک می‌دهد. هشدار تکراری همان قانون و کلید در همان پنجره فرستاده نمی‌شود.
- `DeviceMismatch`: استفادهٔ نشست از دستگاه دیگر ثبت می‌شود (نشست بسته نمی‌شود).

## ۴. FacilityContracts و ResourceSample

| کلید | مقدار | توضیح |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Staging` یا `Production` | |
| `BackOfficeIdentity:BaseUrl` | `http://backoffice-identity:8080` (آدرس داخلی، نه از Kong) | نشست هر درخواست اینجا بررسی می‌شود. |
| `ConnectionStrings:Redis` | همان Redis | کش دسترسی و گرفتن پیام logout. |
| `BackOfficeIdentity:RevocationChannel` | `admin-panel:sessions:revoked` | مثل `SessionRevocation:Channel` بالا. |
| `BackOfficeIdentity:CacheSeconds` / `LocalCacheSeconds` | `30` / `5` | |
| `FacilityContracts:UseSampleSource` | `false` | قراردادهای نمونه mock هستند و بیرون از Development رد می‌شوند. |

**مانع فعلی:** FacilityContracts هنوز adapter سامانهٔ واقعی قرارداد را ندارد، پس روی Stage و Production بالا نمی‌آید تا آن adapter ساخته شود.

## ۵. دیتابیس و Migration

- Migrationها فقط EF Core هستند و با خود image اجرا می‌شوند، قبل از بالا آمدن نسخهٔ جدید:

  ```bash
  docker run --rm -e ConnectionStrings__DefaultConnection="<secret>" omidbank/backoffice-identity --migrate
  ```

- کاربری که `--migrate` را اجرا می‌کند اجازهٔ ساخت جدول و Trigger می‌خواهد (db_owner روی همان دیتابیس). کاربر خود سرویس فقط خواندن و نوشتن داده لازم دارد.
- Migrationهای فعلی، به ترتیب: `InitialCreate`، `AddApprovalRequest`، `AddRoleMembershipValidity`، `AddAccessReview`، `AddPasswordHistory`،
  `AddApplication`، `DropApprovalRequest`، `AddBranch`، `AddPanelSessionLastSeenAt` (idle timeout).
- جدول رویداد امنیتی Trigger «فقط افزودنی» دارد؛ UPDATE و DELETE روی آن خطا می‌دهد. پاک‌سازی دوره‌ای آن کار DBA است و Trigger را دور نزنید.
- بعد از هر استقرار: `dotnet ef migrations has-pending-model-changes` در CI باید «بدون تغییر» بگوید.

## ۶. دسترسی‌ها و ادمین اولیه (تصمیم باز)

بیرون از Development هیچ seed اجرا نمی‌شود. الان دسترسی‌ها (`PanelPermissionKeys.All`)، نقش «مدیر سیستم» و اولین ادمین فقط با
`DevelopmentDataSeeder` ساخته می‌شوند، پس روی یک دیتابیس خالی Production کسی نمی‌تواند وارد شود.
باید یکی از این دو تصمیم گرفته شود: یک فرمان جدا مثل `--bootstrap-admin` (فقط یک بار، رمز موقت با پیامک به موبایل ادمین)،
یا انتقال داده از Identity فعلی. تا آن موقع Production را بالا نبرید.

## ۷. Secretها

`ConnectionStrings:DefaultConnection`، `ConnectionStrings:Redis` (اگر رمز دارد)، `Sms:ApiKey`، `Shahkar:ApiKey`.
در secret store یا متغیر محیطی؛ هرگز در `appsettings.*.json`، `docker-compose.yml` یا لاگ. رمزهای `docker-compose.yml` و
`appsettings.Development.json` فقط برای کانتینر محلی هستند.

## ۸. Kong (کار دواپس)

### ۸-۱. پنل فقط از شبکهٔ بانک یا VPN

محدودیت IP دو جا اعمال می‌شود و **هر دو جا باید رنج‌های واقعی را داشته باشند**:

1. **Kong:** `ip-restriction` در `gateway/kong/kong.yml` الان روشن است و پیش‌فرضش فقط آدرس‌های خصوصی (`10.0.0.0/8`، `172.16.0.0/12`،
   `192.168.0.0/16`، `127.0.0.1`) است، پس اینترنت عمومی حتی بدون ویرایش بسته است. روی Stage و Production فهرست `allow` را با رنج‌های
   واقعی عوض کنید (رنج‌ها را تیم شبکه بدهد: شعب، ستاد، استخر VPN؛ هیچ‌وقت `0.0.0.0/0`):

   ```yaml
   - name: ip-restriction
     config:
       allow:
         - 10.10.0.0/16      # شبکهٔ شعب (نمونه)
         - 10.20.0.0/16      # ستاد
         - 10.99.0.0/24      # استخر آدرس VPN
       status: 403
       message: "Access denied"
   ```

2. **خود سرویس:** `IpRestriction:AllowedNetworks` (متغیر `IpRestriction__AllowedNetworks__0`، `__1`، ...) همان رنج‌ها به شکل CIDR.
   درخواستی که بدون Kong به سرویس برسد هم 403 می‌گیرد. `/health/*` برای probe باز می‌ماند. **این کلید روی Stage و Production اجباری است:**
   خالی باشد، CIDR نادرست باشد یا `0.0.0.0/0` باشد، سرویس بالا نمی‌آید. IP کاربر همانی است که `ForwardedHeaders:KnownNetworks` از
   `X-Forwarded-For` در می‌آورد، پس آن کلید هم باید شبکهٔ Kong باشد.
   رنج Kong یا nginx را هم در `IpRestriction:AllowedNetworks` نگذارید مگر خودشان کاربر باشند: سرویس IP کاربر را می‌سنجد، نه IP Kong را.

- **nginx جلوی Kong:** Kong باید IP واقعی کاربر را ببیند، وگرنه ip-restriction فقط IP nginx را می‌بیند.
  روی Kong: `KONG_TRUSTED_IPS=<IP nginx>`، `KONG_REAL_IP_HEADER=X-Forwarded-For`، `KONG_REAL_IP_RECURSIVE=on`.
  روی nginx: `proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;`. `KONG_TRUSTED_IPS` فقط IP nginx باشد،
  وگرنه کاربر با یک هدر جعلی IP خودش را عوض می‌کند.
- بررسی: از یک IP بیرون از رنج، `curl -i https://<panel>/gateway/adminpanel/api/v1/authentication/captcha` باید `403` بدهد؛
  از داخل شبکه یا VPN باید `200` با تصویر کپچا بدهد. لاگ Kong باید IP واقعی کاربر را نشان دهد، نه IP nginx.
  (در سرویس هم هر درخواست ردشده یک لاگ Warning با IP و مسیر دارد.)

### ۸-۲. بقیهٔ تنظیمات Kong

- `cors.origins`: آدرس واقعی پنل (مثلاً `https://panel.omidbank.ir`) به‌جای `http://localhost:5173`. بهتر: فرانت و `/gateway` روی یک origin پشت nginx، که CORS اصلاً لازم نیست.
- `rate-limiting`: `policy: redis`؛ شمارنده بین همهٔ نودهای Kong مشترک است (با `local` هر نود جدا می‌شمرد). در `kong.yml` (anchor `&per-ip`) `redis.host` را به Redis مشترک بدهید (`database: 1`، جدا از کش سرویس‌ها)، و روی prod `redis.password` و `redis.ssl: true` را از secret بگذارید. Kong باید به Redis دسترسی شبکه داشته باشد. `fault_tolerant: true` یعنی با قطع Redis سقف موقتاً خاموش می‌شود و درخواست‌ها رد نمی‌شوند؛ اگر سخت‌گیرانه‌تر می‌خواهید `false` کنید (ولی با قطع Redis همهٔ درخواست‌ها ۵۰۰ می‌شود).
- سقف‌ها برای هر IP: مراحل ورود ۶۰ در دقیقه و ۶۰۰ در ساعت، خواندن ۳۰۰، نوشتن ۶۰، دانلود قرارداد ۳۰ در دقیقه. کارکنان یک شعبه پشت یک NAT هستند: اگر 429 دیدید، برای IPهای NAT شعب سقف جدا بگذارید، نه سقف همه را بالا ببرید.
- `KONG_ADMIN_LISTEN=off` و `KONG_HEADERS=off` مثل `docker-compose.yml`.
- بررسی فایل: `docker run --rm -v ./gateway/kong:/k kong:3.9 kong config parse /k/kong.yml`.

## ۹. TLS، HSTS و کوکی‌ها

- کوکی‌های نشست `__Host-AdminPanel.Sid` و `__Host-AdminPanel.Csrf` هستند: Secure، بدون Domain، Path=/. مرورگر آن‌ها را فقط روی HTTPS نگه می‌دارد، پس پنل باید HTTPS باشد.
- TLS روی nginx یا Kong تمام می‌شود. HSTS (`max-age=31536000; includeSubDomains`) و بقیهٔ هدرهای امنیتی را Kong می‌گذارد؛ nginx آن‌ها را حذف یا تکرار نکند.
- nginx هدر `X-Forwarded-Proto: https` را بفرستد تا سرویس بداند درخواست HTTPS بوده است.

## ۱۰. Health probe

| مسیر | کار | کجا |
|---|---|---|
| `/health/live` | فقط زنده بودن پروسه | liveness، مستقیم روی `:8080` |
| `/health/ready` | تنظیمات و SQL Server (حداکثر ۳ ثانیه) | readiness، مستقیم روی `:8080` |

Probe را مستقیم به پورت سرویس بزنید، نه از Kong (Kong سقف درخواست دارد).

## ۱۱. خطاهای رایج شروع

| پیام لاگ | علت |
|---|---|
| `The 'Production' configuration is not ready` + فهرست | یکی از کلیدهای بخش ۳ کم است یا کلید Development در محیط مانده. |
| `FacilityContracts:UseSampleSource (sample contracts) is for Development only` | قرارداد نمونه بیرون از Development. |
| `Facility contract source is not configured` | adapter قرارداد واقعی هنوز نیست (بخش ۴). |

## ۱۲. Smoke test بعد از استقرار

از یک سیستم داخل شبکه یا VPN، با PowerShell 7 و از پوشهٔ `BackOfficeIdentityMicroservice`:

```powershell
.\scripts\powershell\Test-KongGateway.ps1 -GatewayUrl https://<panel> -AllowedOrigin https://<panel> -SkipRateLimit
.\scripts\powershell\Test-IdleTimeout.ps1 -BaseUrl https://<panel>/gateway/adminpanel -UserName <user> -Password "<pass>"
```

- کد پیامک واقعی است؛ اسکریپت آن را می‌پرسد (`123456` فقط در Development است).
- روی Production `-SkipRateLimit` را حذف نکنید؛ تست rate limit برای چند دقیقه IP شما را می‌بندد.
- `New-PanelRolesAndUsers.ps1` و اسکریپت‌های `qa/` کاربر و نقش آزمایشی می‌سازند و فقط برای محیط تست هستند، نه Production.
- دستی: ورود کامل (کپچا، رمز، پیامک)، خروج، و اینکه بعد از خروج FacilityContracts هم 401 بدهد.

## ۱۳. کارهای باز امنیتی (از بررسی ورود، 2026-12-08)

به ترتیب اولویت؛ هیچ‌کدام هنوز ساخته نشده است:

1. سقف تلاش OTP و پیامک روزانه برای هر کاربر (الان فقط برای هر challenge).
2. ~~اول OTP، بعد تغییر رمز موقت یا منقضی~~ انجام شد: `login` برای همه پیامک می‌فرستد، `login/otp` برای رمز موقت فقط `mustChangePassword=true` می‌دهد و `login/change-password` بعد از کد درست رمز را عوض می‌کند و نشست را باز می‌کند.
3. کوتاه کردن نشست به ۸ تا ۱۲ ساعت و کوکی بدون Expires.
4. هشدار روی رویدادهای امنیتی و پیامک اطلاع‌رسانی به کاربر.
5. رمز موقت را سرور بسازد و با پیامک بفرستد، با انقضا.
6. پیامک به شمارهٔ قبلی بعد از تغییر موبایل.
7. کپچای قوی‌تر و حذف اتمی (`GETDEL`).
8. بستن نشست وقتی دستگاه فرق دارد.
9. شمارندهٔ password spraying برای هر IP و `policy: redis` در Kong.
10. احراز دوباره برای کارهای حساس (step-up).
11. فهرست رمزهای رایج و سقف ۷۲ بایت bcrypt.
12. WebAuthn یا TOTP برای ادمین‌های ارشد (بلندمدت).
13. throttle پیش از کپچا (PR #77)، tracker در کوکی پیش‌ورود، CSRF بسته به نشست.
