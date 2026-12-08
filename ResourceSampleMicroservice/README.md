# OmidBank.ResourceSample

سرویس نمونه‌ای که توکن صادرشده توسط **BackOfficeIdentity** را می‌گیرد، اعتبارسنجی می‌کند و بر اساس کلیدهای دسترسی و
محدودهٔ داده (سراسری / شعبه / شرکت) جواب می‌دهد. هر سرویس دیگری (مثل Facility) با همان کتابخانهٔ
`OmidBank.BackOffice.Identity.Client` و **یک خط** همین رفتار را می‌گیرد:

```csharp
builder.Services.AddBackOfficeIdentityAuthentication(builder.Configuration);
app.MapGet("api/v1/reports/branches", ...).RequirePermission("sample.reports.read");
```

## جریان

```
Frontend ──login──▶ Kong ──▶ BackOfficeIdentity  (captcha → login → otp → کوکی‌های نشست، بدون توکن)
Frontend ──کوکی نشست (+ X-CSRF-Token در POST)──▶ Kong ──▶ ResourceSample
   1. خواندن شناسهٔ نشست فقط از کوکی __Host-AdminPanel.Sid (هدر Authorization خوانده نمی‌شود)
   2. بررسی محلی شکل شناسه (۴۳ نویسهٔ Base64Url) و CSRF برای POST/PUT/PATCH/DELETE — بدون شبکه؛ مقدار جعلی 401 و CSRF غلط 403
   3. HybridCache: L1 حافظه (۵ ثانیه) → L2 Redis (۳۰ ثانیه) → در نبودِ هر دو: GET BackOfficeIdentity api/v1/panel-access/me
      (با X-Client-User-Agent برای بررسی دستگاه SESS-07 و X-Correlation-ID)
   4. ClaimsPrincipal: sub, name, sid, perm×N, scope_type, scope_id
   5. Authorization: perm:{key}؛ MustChangePassword = 403 برای همه
```

## تصمیم‌های طراحی

| موضوع | تصمیم | چرا |
|---|---|---|
| اعتبارسنجی | فقط BackOfficeIdentity (کوکی نشست را جلو می‌بریم) | Session-based: شناسهٔ نشست چیزی ندارد؛ فقط BackOfficeIdentity نشست را می‌شناسد |
| کلید کش | `SHA-256(sessionId + User-Agent)` | شناسهٔ خام هرگز در Redis نیست؛ مرورگر دیگر با همان کوکی دوباره بررسی می‌شود |
| عمر کش | ۳۰ ثانیه، L1 پنج ثانیه | سقف تأخیر اعمال خروج یا انقضا اگر پیام لغو نرسد |
| هم‌زمانی | HybridCache (stampede protection) | ۲۰ درخواست هم‌زمان با یک نشست = ۱ تماس با BackOfficeIdentity (تست دارد) |
| ردشده | کش می‌شود | نشست بسته دوباره باز نمی‌شود |
| خطای BackOfficeIdentity | کش نمی‌شود، 503 + Retry-After | کاربر بی‌دلیل بیرون انداخته نمی‌شود |
| Resilience | AddStandardResilienceHandler: timeout ۲s/۵s، ۲ retry، circuit breaker | GET است و تکرارش بی‌خطر |
| ابطال فوری | Redis Pub/Sub کانال `admin-panel:sessions:revoked` → زمان لغو کاربر نگه داشته می‌شود و مدخل‌های قدیمی‌تر کنار می‌روند | همهٔ نمونه‌ها در کمتر از یک ثانیه |
| Redis قطع | `AbortOnConnectFail=false` | سرویس بالا می‌ماند و با L1 کار می‌کند؛ `/health/ready` قرمز می‌شود |
| داده | گزارش به ازای هر محدوده کش می‌شود (برچسب `reports:branch-summary`) | کاربرهای یک شعبه یک مدخل مشترک دارند |

## اجرا

```bash
dotnet test OmidBank.ResourceSample.slnx                                  # ۲۲ تست؛ ۳ تست Redis جدا:
REDIS_TEST_CONNECTION=localhost:6379 dotnet test OmidBank.ResourceSample.slnx   # ۲۵ تست
dotnet run --project src/OmidBank.ResourceSample.Api                      # Development: Redis localhost، BackOfficeIdentity :5080
```

با Docker همه‌چیز از پوشهٔ `BackOfficeIdentityMicroservice`: `docker compose up -d --build` و بعد از Kong روی
`http://localhost:8000/gateway/resource-sample/api/v1/reports/branches`.

تنظیمات stage/prod: `ConnectionStrings:Redis`، `BackOfficeIdentity:BaseUrl` (آدرس داخلی). کلید امضا لازم نیست (توکنی نداریم).

## ابطال فوری از طرف BackOfficeIdentity

هر بار که یک نشست در BackOfficeIdentity بسته می‌شود (خروج، ورود جدید، تغییر یا ریست رمز، غیرفعال‌سازی، تغییر نقش، ادمین)،
رویداد `PanelSessionEnded` بعد از SaveChanges شناسهٔ کاربر را روی `admin-panel:sessions:revoked` منتشر می‌کند
(`SessionRevocation:Channel`؛ فقط وقتی `ConnectionStrings:Redis` تنظیم شده). اگر Redis موقتاً نباشد خطا فقط لاگ می‌شود
و سقف تأخیر همان `CacheSeconds` است. تغییر کلیدهای یک دسترسی (بدون بستن نشست) هم حداکثر بعد از `CacheSeconds` اعمال می‌شود.
