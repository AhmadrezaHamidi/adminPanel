# OmidBank.AdminPanel

سرویس «مدیریت کاربران پنل» (Admin Panel) به سبک DDD، با همان ساختار و قراردادهای
[ProductAndOrderMicroservice](https://github.com/AhmadrezaHamidi/ProductAndOrderMicroservice).
فقط بخش Admin.Api سرویس Identity (کاربر پنل، نقش، گروه، دسترسی، ورود و نشست) اینجا آمده است.

> این کد در محیط ابری ساخته شد که dotnet نداشت، پس **هنوز Build و اجرا نشده است**.
> اولین قدم روی سیستم خودتان: `dotnet build` و `dotnet test` و بعد
> `dotnet ef migrations has-pending-model-changes` (باید بگوید تغییری نمانده).

## لایه‌ها

```
src/
  Core/
    OmidBank.AdminPanel.Core.Domain            ← Aggregateها، Value Objectها، قوانین
    OmidBank.AdminPanel.Core.DomainService     ← IPanelSessionPolicy (کاربر + نشست‌ها)
    OmidBank.AdminPanel.Core.Contracts         ← Request/Response، Optionها، Repository interfaceها، Portها
    OmidBank.AdminPanel.Core.ApplicationService← سرویس‌های Facade، MediatR، Validatorها
  Infrastructure/
    Data/…EfSqlServer                             ← Entityها، Repositoryها، AppDbContext (schema: admin)
    Data/…EfCoreMigration                         ← Migration اولیه + Trigger فقط‌افزودنی
    Services/…Infrastructure.Services             ← bcrypt، JWT، OTP، SMS، شاهکار، کپچا
    …InversionOfControl
  Endpoints/
    …WebApi                                       ← Controllerها، فیلتر دسترسی، Middleware رویداد امنیتی
    …Host                                         ← Program، تنظیمات، Health، --migrate، داده اولیه Development
  Resource/…Resource.Globals                      ← کد و متن خطاها
tests/OmidBank.AdminPanel.UnitTest           ← دامنه و سرویس‌ها، بدون دیتابیس
tests/OmidBank.AdminPanel.IntegrationTest    ← API واقعی روی SQL Server و Redis واقعی (Testcontainers)
```

### تست Integration

به Docker نیاز دارد: `dotnet test tests/OmidBank.AdminPanel.IntegrationTest`.
یک بار برای همه تست‌ها SQL Server (`mcr.microsoft.com/mssql/server:2022-latest`) و Redis (`redis:7.2`) بالا می‌آیند،
Host با محیط Development همان Migration و ادمین اولیه را می‌سازد و هر تست با داده یکتای خودش کار می‌کند
(جدول رویداد امنیتی پاک‌شدنی نیست). فقط شاهکار جعلی است؛ کد پیامک `123456` است (`Otp:TestMode`).

## مدل دامنه

| Aggregate | نقش | نکته‌های مهم |
|---|---|---|
| `PanelUser` | کاربر پنل | `UserName` (نام‌های رزرو مثل admin ممنوع)، `NationalCode` (رقم کنترل)، `Msisdn`، `PasswordHash` (bcrypt)، `MustChangePassword`، عضویت در نقش/گروه (`PanelUserRole`)، محدوده داده (`AccessScope`) |
| `Role` | نقش یا گروه (`ERoleKind`) | `ERoleScope`: سراسری / شعبه / شرکت؛ دسترسی‌ها با `RolePermission` |
| `Permission` | منو و کلید API | `Key` مثل `admin.users.read`، والد، داخلی/خارجی |
| `PanelSession` | یک نشست به ازای هر توکن | فقط هش توکن ذخیره می‌شود؛ وابسته به مرورگر (SESS-07)؛ دلیل پایان (`ESessionEndReason`) |
| `LoginChallenge` | مرحله پیامکی ورود | کد هش‌شده، ۵ خطا = قفل، ارسال مجدد بعد از ۶۰ ثانیه، حداکثر ۵ ارسال، اعتبار کد ۳ دقیقه |
| `LoginThrottle` | تأخیر بعد از رمز اشتباه | پنجره ۲۰ دقیقه؛ بعد از ۵ خطا ۱۰ ثانیه، بعد ۶۰، ۱۲۰، ۳۰۰ ثانیه |
| `SecurityEvent` | لاگ امنیتی | فقط درج؛ توکن‌ها حذف می‌شوند؛ Trigger جلوی UPDATE/DELETE را می‌گیرد |

قوانینی که بین چند Aggregate است (ورود جدید نشست‌های قدیمی را می‌بندد، تغییر نقش همه نشست‌ها را می‌بندد)
در `PanelSessionPolicy` است و سرویس Application همه را با یک `SaveChanges` ذخیره می‌کند. Domain Event نداریم.

## جریان ورود

1. `GET api/v1/authentication/captcha` ← تصویر و توکن کپچا (یک‌بار مصرف)
2. `POST api/v1/authentication/login` ← `{userName, password, captchaToken, captchaValue}` ← `otpTracker`، `mustChangePassword`، موبایل ماسک‌شده
3. اگر `mustChangePassword`: `POST api/v1/authentication/login/change-password` ← `{otpTracker, newPassword}` (بعدش پیامک ارسال می‌شود)
4. `POST api/v1/authentication/login/otp` ← `{otpTracker, code}` ← توکن (در بدنه و کوکی HttpOnly)
5. `POST api/v1/authentication/login/otp/resend`، `POST …/logout`، `POST …/my-password`

Facility با `GET api/v1/panel-access/me` (توکن در Bearer یا کوکی و `X-Client-User-Agent`) کاربر، کلیدهای دسترسی و محدوده داده را می‌گیرد.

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
dotnet run --project src/Endpoints/OmidBank.AdminPanel.Endpoints.Host   # Development: Migration + ادمین اولیه
dotnet run --project src/Endpoints/OmidBank.AdminPanel.Endpoints.Host -- --migrate   # فقط Migration (stage/prod)
```

در Development یک کاربر `panel.owner` با رمز موقت `Change1234` ساخته می‌شود (اولین ورود رمز جدید می‌خواهد)
و کد پیامک همیشه `123456` است (`Otp:TestMode`؛ در Production اجازه داده نمی‌شود).

تنظیمات لازم برای stage/prod: `ConnectionStrings:DefaultConnection`، `ConnectionStrings:Redis` (برای کپچا وقتی چند نمونه داریم)،
`Jwt:SigningKey` (حداقل ۳۲ بایت، از Secret)، `Sms:*`، `Shahkar:*`، `Cors:Origins`.

## Gateway (Kong)

Gateway این سرویس Kong است (به‌جای Ocelot)، در حالت DB-less و با یک فایل: `gateway/kong/kong.yml`.

```bash
docker compose up -d --build     # SQL Server + AdminPanel + Kong
# همه درخواست‌ها از http://localhost:8000 می‌روند، مثلاً:
curl http://localhost:8000/api/v1/authentication/captcha
```

- مسیرها: `api/v1/authentication`، `panel-users`، `roles`، `permissions`، `panel-access`، `security-events` به سرویس `admin-panel:8080` می‌روند (`strip_path: false`).
- `POST api/v1/authentication/login`: محدودیت ۱۰ در دقیقه و ۶۰ در ساعت برای هر IP (علاوه بر `LoginThrottle` برای هر نام کاربری). بقیه APIها ۳۰۰ در دقیقه.
- CORS فقط در Kong است (`cors`)، پس `Cors:Origins` سرویس پشت Kong خالی می‌ماند تا هدر دوبار فرستاده نشود.
- هدرهای امنیتی (`response-transformer`)، حذف `Server`، `KONG_HEADERS=off`، سقف حجم درخواست ۱ مگابایت، `X-Correlation-ID`.
- `retries: 0`: Kong هیچ درخواستی را تکرار نمی‌کند (پیامک یا لاگین دوباره).
- سرویس فقط از شبکه Kong به `X-Forwarded-For` اعتماد می‌کند (`ForwardedHeaders:KnownNetworks`). Admin API کونگ بسته است.
- برای Facility یک `service` دیگر با routeهای خودش در همین فایل اضافه می‌شود.

## کارهای باز

- آدرس و بدنه واقعی API پیامک (OmidTech) و شاهکار باید با سرویس‌های واقعی چک شود؛ الان قابل تنظیم است (`Sms:SendPath`، `Shahkar:MatchPath`).
- هش‌های قدیمی SHA سرویس Identity فعلی اینجا بررسی نمی‌شوند (کدش در OmidBank.Common خصوصی است).
  یا کاربرها رمز را Reset کنند یا آن بررسی در `BcryptPasswordHasher.VerifyLegacy` اضافه شود.
- انتقال داده از جدول‌های فعلی Identity به schema جدید `admin` اینجا نیامده است.
