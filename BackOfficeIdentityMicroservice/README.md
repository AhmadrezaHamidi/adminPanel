# OmidBank.BackOffice.Identity

سرویس «مدیریت کاربران پنل» (BackOffice.Identity) به سبک DDD، با همان ساختار و قراردادهای
[ProductAndOrderMicroservice](https://github.com/AhmadrezaHamidi/ProductAndOrderMicroservice).
فقط بخش Admin.Api سرویس Identity (کاربر پنل، نقش، گروه، دسترسی، ورود و نشست) اینجا آمده است.

> این کد در محیط ابری ساخته شد که dotnet نداشت، پس **هنوز Build و اجرا نشده است**.
> اولین قدم روی سیستم خودتان: `dotnet build` و `dotnet test` و بعد
> `dotnet ef migrations has-pending-model-changes` (باید بگوید تغییری نمانده).

## لایه‌ها

```
src/
  Core/
    OmidBank.BackOffice.Identity.Core.Domain            ← Aggregateها، Value Objectها، قوانین
    OmidBank.BackOffice.Identity.Core.DomainService     ← IPanelSessionPolicy (کاربر + نشست‌ها)
    OmidBank.BackOffice.Identity.Core.Contracts         ← Request/Response، Optionها، Repository interfaceها، Portها
    OmidBank.BackOffice.Identity.Core.ApplicationService← سرویس‌های Facade، MediatR، Validatorها
  Infrastructure/
    Data/…EfSqlServer                             ← Entityها، Repositoryها، AppDbContext (schema: admin)
    Data/…EfCoreMigration                         ← Migration اولیه + Trigger فقط‌افزودنی
    Services/…Infrastructure.Services             ← bcrypt، شناسهٔ نشست، OTP، SMS، شاهکار، کپچا
    …InversionOfControl
  Endpoints/
    …WebApi                                       ← Controllerها، فیلتر دسترسی، Middleware رویداد امنیتی
    …Host                                         ← Program، تنظیمات، Health، --migrate، داده اولیه Development
  Resource/…Resource.Globals                      ← کد و متن خطاها
tests/OmidBank.BackOffice.Identity.UnitTest           ← دامنه و سرویس‌ها، بدون دیتابیس
tests/OmidBank.BackOffice.Identity.IntegrationTest    ← API واقعی روی SQL Server و Redis واقعی (Testcontainers)
```

### تست Integration

به Docker نیاز دارد: `dotnet test tests/OmidBank.BackOffice.Identity.IntegrationTest`.
یک بار برای همه تست‌ها SQL Server (`mcr.microsoft.com/mssql/server:2022-latest`) و Redis (`redis:7.2`) بالا می‌آیند،
Host با محیط Development همان Migration و ادمین اولیه را می‌سازد و هر تست با داده یکتای خودش کار می‌کند
(جدول رویداد امنیتی پاک‌شدنی نیست). فقط شاهکار جعلی است؛ کد پیامک `123456` است (mock محیط Development).

## مدل دامنه

| Aggregate | نقش | نکته‌های مهم |
|---|---|---|
| `PanelUser` | کاربر پنل | `UserName` (نام‌های رزرو مثل admin ممنوع)، `NationalCode` (رقم کنترل)، `Msisdn`، `PasswordHash` (bcrypt)، `MustChangePassword`، عضویت در نقش/گروه (`PanelUserRole`)، محدوده داده (`AccessScope`) |
| `Role` | نقش یا گروه (`ERoleKind`) | `ERoleScope`: سراسری / شعبه / شرکت؛ دسترسی‌ها با `RolePermission` |
| `Permission` | منو و کلید API | `Key` مثل `admin.users.read`، والد، داخلی/خارجی |
| `PanelSession` | یک نشست به ازای هر توکن | فقط هش توکن ذخیره می‌شود؛ وابسته به مرورگر (SESS-07)؛ دلیل پایان (`ESessionEndReason`) |
| `LoginChallenge` | مرحله پیامکی ورود | کد هش‌شده، ۵ خطا = قفل، ارسال مجدد بعد از ۶۰ ثانیه، حداکثر ۵ ارسال، اعتبار کد ۳ دقیقه |
| `LoginThrottle` | تأخیر بعد از رمز اشتباه | پنجره ۲۰ دقیقه؛ بعد از ۵ خطا ۱۰ ثانیه، بعد ۶۰، ۱۲۰، ۳۰۰ ثانیه |
| `OtpThrottle` | سقف کد پیامکی هر کاربر | ۱۰ کد اشتباه در ۶۰ دقیقه (در همهٔ challengeها) = ۳۰ دقیقه قفل حتی با رمز درست؛ حداکثر ۱۰ پیامک در روز؛ فقط ورود کامل صفر می‌کند؛ قفل در لاگ امنیتی (`OtpLocked`) |
| `SecurityEvent` | لاگ امنیتی | فقط درج؛ توکن‌ها حذف می‌شوند؛ Trigger جلوی UPDATE/DELETE را می‌گیرد |

قوانینی که بین چند Aggregate است (ورود جدید نشست‌های قدیمی را می‌بندد، تغییر نقش همه نشست‌ها را می‌بندد)
در `PanelSessionPolicy` است و سرویس Application همه را با یک `SaveChanges` ذخیره می‌کند. Domain Event نداریم.

## جریان ورود

1. `GET api/v1/authentication/captcha` ← تصویر و توکن کپچا (یک‌بار مصرف)
2. `POST api/v1/authentication/login` ← `{userName, password, captchaToken, captchaValue}` ← `otpTracker`، `otpExpireTime`، `mustChangePassword`، موبایل ماسک‌شده. کد پیامکی برای **همهٔ** کاربران ارسال می‌شود، رمز موقت یا منقضی هم.
3. `POST api/v1/authentication/login/otp` ← `{otpTracker, code}`. اگر `mustChangePassword=false`: فقط کوکی‌ها، بدون توکن در بدنه (Session-based). اگر `mustChangePassword=true`: هنوز نشستی باز نشده؛ پاسخ همان `otpTracker` را با `mustChangePassword=true` برمی‌گرداند و مرحلهٔ ۴ می‌آید.
4. فقط اگر `mustChangePassword`: `POST api/v1/authentication/login/change-password` ← `{otpTracker, newPassword}`. **فقط بعد از کد پیامکی درست** پذیرفته می‌شود (قبلش `Login-Rejected`)، رمز را عوض می‌کند، نشست‌های قبلی را می‌بندد و **همین‌جا نشست باز می‌شود** (کوکی‌های زیر). بعدش `login/otp` صدا زده نمی‌شود. کوکی‌ها:
   - `__Host-AdminPanel.Sid`: شناسهٔ نشست (۳۲ بایت تصادفی)، HttpOnly، Secure، SameSite=Strict، Path=/
   - `__Host-AdminPanel.Csrf`: برای CSRF، خواندنی برای Frontend؛ در هر POST/PUT/PATCH/DELETE در هدر `X-CSRF-Token` برگردانده می‌شود
     (بدون آن 403). هدر `Authorization` دیگر خوانده نمی‌شود.
5. `POST api/v1/authentication/login/otp/resend` (تا قبل از کد درست)، `POST …/logout`، `POST …/my-password`

سرویس‌های دیگر (`OmidBank.BackOffice.Identity.Client`) با `GET api/v1/panel-access/me` (همان کوکی نشست مرورگر و `X-Client-User-Agent`) کاربر، کلیدهای دسترسی و محدوده داده را می‌گیرند.

## APIهای مدیریت

| مسیر | کلید لازم |
|---|---|
| `api/v1/panel-users` (لیست، جزئیات، ایجاد، ویرایش، `roles`، `activate`/`deactivate`، `reset-password`، `revoke-sessions`) | `admin.users.read` / `admin.users.write` |
| `api/v1/roles` (لیست، `access-matrix`، ایجاد، ویرایش، فعال/غیرفعال) | `admin.roles.read` / `admin.roles.write` |
| `api/v1/permissions` | `admin.permissions.read` / `admin.permissions.write` |
| `api/v1/security-events` | `admin.security-events.read` |

## اجرا روی سیستم خودتان

```bash
docker compose up -d                      # SQL Server محلی
dotnet run --project src/Endpoints/OmidBank.BackOffice.Identity.Endpoints.Host   # Development: Migration + ادمین اولیه
dotnet run --project src/Endpoints/OmidBank.BackOffice.Identity.Endpoints.Host -- --migrate   # فقط Migration (stage/prod)
```

در Development یک کاربر `panel.owner` با رمز موقت `Change1234` ساخته می‌شود (اولین ورود رمز جدید می‌خواهد)
و همهٔ سرویس‌های بیرونی mock هستند: کد پیامک همیشه `123456`، پیامکی فرستاده نمی‌شود و شاهکار همیشه «تطبیق دارد»
(`Infrastructure.Services/Development/`؛ `Development:UseMocks=false` برای امتحان سرویس‌های واقعی از سیستم خودتان).

**Stage و Production:** هیچ mock یا کد ثابتی ندارند و بدون تنظیمات واقعی (SQL، Redis، پیامک، شاهکار) بالا نمی‌آیند.
همهٔ کارهای دواپس (تنظیمات، secretها، Migration، Kong و ip-restriction، TLS، probe و smoke test) در
[docs/README.deploy.fa.md](docs/README.deploy.fa.md) است.

گزارش کارهای باقی‌مانده: [docs/README.remaining-work.fa.md](docs/README.remaining-work.fa.md)

برنامهٔ کارها و ترتیب merge PRها: [docs/PLANNER.remaining.fa.md](docs/PLANNER.remaining.fa.md) · تغییر APIها برای فرانت: [docs/frontend-api-changes.fa.md](docs/frontend-api-changes.fa.md)

## Gateway (Kong)

Gateway این سرویس Kong است (به‌جای Ocelot)، در حالت DB-less و با یک فایل: `gateway/kong/kong.yml`.

```bash
docker compose up -d --build     # SQL Server + Redis + BackOfficeIdentity + ResourceSample + FacilityContracts + Kong
# همه درخواست‌ها از http://localhost:8000/gateway/<نام-سرویس>/... می‌روند، مثلاً:
curl http://localhost:8000/gateway/adminpanel/api/v1/authentication/captcha
```

| مسیر عمومی | سرویس | مسیر در سرویس |
|---|---|---|
| `/gateway/adminpanel/...` | `backoffice-identity:8080` | `/...` (مثلاً `/api/v1/roles`) |
| `/gateway/facility-contracts/...` | `facility-contracts:8080` | `/...` |
| `/gateway/resource-sample/...` | `resource-sample:8080` | `/...` |

Kong بخش `/gateway/<نام-سرویس>` را برمی‌دارد (`strip_path`)، پس مسیرهای خود سرویس‌ها عوض نمی‌شوند.

- محدودیت درخواست برای هر IP: مراحل ورود (`captcha`، `login`، `login/otp`، `login/otp/resend`، `login/change-password`) ۶۰ در دقیقه و ۶۰۰ در ساعت (هر ورود ۴ تا ۶ درخواست است و کارکنان یک شعبه معمولاً پشت یک IP هستند) (علاوه بر `LoginThrottle` هر نام کاربری)؛
  خواندن (GET) BackOfficeIdentity ۳۰۰ و نوشتن ۶۰ در دقیقه؛ دانلود قرارداد (`{id}/file`، `archive`) ۳۰ در دقیقه؛ بقیه ۳۰۰ در دقیقه.
  مسیرهای ورود و دانلود با regex بدون حساسیت به حروف بزرگ و کوچک گرفته می‌شوند تا با `/Authentication/Login` دور زده نشوند.
- CORS فقط در Kong است (`cors`، origin دقیق، `credentials: true`)، پس `Cors:Origins` سرویس پشت Kong خالی می‌ماند تا هدر دوبار فرستاده نشود.
- هدرهای امنیتی و `Cache-Control: no-store` (`response-transformer`)، حذف `Server`، `KONG_HEADERS=off`، سقف حجم درخواست ۱ مگابایت، `X-Correlation-ID`.
- `proxy-cache` عمداً نیست: همهٔ GETها کاربر واردشده می‌خواهند و کلید کش Kong نشست را نمی‌شناسد.
- مجوزها (نقش، کلید دسترسی، شعبه) فقط در خود سرویس‌ها بررسی می‌شوند، نه در Kong.
- `retries: 0`: Kong هیچ درخواستی را تکرار نمی‌کند (پیامک یا لاگین دوباره).
- سرویس فقط از شبکه Kong به `X-Forwarded-For` اعتماد می‌کند (`ForwardedHeaders:KnownNetworks`). Admin API کونگ بسته است.
  اگر nginx جلوی Kong است، `KONG_TRUSTED_IPS` فقط آدرس nginx باشد.
- سرویس جدید (مثل `/gateway/{service}/{everything}` در Ocelot): فقط یک بلوک ۵ خطی زیر `services` (نمونه‌اش بالای همان
  بخش در `kong.yml` هست). تنظیمات مشترک (timeoutها، `retries: 0`) با `<<: *service-defaults` و محدودیت پیش‌فرض ۳۰۰ در دقیقه
  با `plugins: [*limit-default]` می‌آیند؛ CORS، هدرهای امنیتی، سقف حجم و Correlation-ID سراسری‌اند و کاری نمی‌خواهند.
  route جدا فقط وقتی لازم است که قاعده فرق کند (مثل ورود، نوشتن یا دانلود)؛ محدودیتِ روی route جای محدودیت سرویس را می‌گیرد.
- بررسی فایل: `docker run --rm -v ./gateway/kong:/k kong:3.9 kong config parse /k/kong.yml`.

اسکریپت‌ها از پشت Kong:

```powershell
.\scripts\powershell\New-PanelRolesAndUsers.ps1 -BaseUrl http://localhost:8000/gateway/adminpanel -UserName panel.owner -Password "<رمز>"
..\FacilityContractsMicroservice\scripts\Test-FacilityContractsE2E.ps1 -BackOfficeIdentityUrl http://localhost:8000/gateway/adminpanel -ContractsUrl http://localhost:8000/gateway/facility-contracts
```

## کارهای باز

- آدرس و بدنه واقعی API پیامک (OmidTech) و شاهکار باید با سرویس‌های واقعی چک شود؛ الان قابل تنظیم است (`Sms:SendPath`، `Shahkar:MatchPath`).
- هش‌های قدیمی SHA سرویس Identity فعلی اینجا بررسی نمی‌شوند (کدش در OmidBank.Common خصوصی است).
  یا کاربرها رمز را Reset کنند یا آن بررسی در `BcryptPasswordHasher.VerifyLegacy` اضافه شود.
- انتقال داده از جدول‌های فعلی Identity به schema جدید `admin` اینجا نیامده است.
