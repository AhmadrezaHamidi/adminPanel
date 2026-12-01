# OmidBank.ResourceSample

سرویس نمونه‌ای که توکن صادرشده توسط **AdminPanel** را می‌گیرد، اعتبارسنجی می‌کند و بر اساس کلیدهای دسترسی و
محدودهٔ داده (سراسری / شعبه / شرکت) جواب می‌دهد. هر سرویس دیگری (مثل Facility) با همان کتابخانهٔ
`OmidBank.AdminPanel.Client` و **یک خط** همین رفتار را می‌گیرد:

```csharp
builder.Services.AddAdminPanelAuthentication(builder.Configuration);
app.MapGet("api/v1/reports/branches", ...).RequirePermission("sample.reports.read");
```

## جریان

```
Frontend ──login──▶ Kong ──▶ AdminPanel  (captcha → login → otp → token)
Frontend ──Bearer token──▶ Kong ──▶ ResourceSample
   1. خواندن توکن (Authorization: Bearer یا کوکی AdminPanel.Token)
   2. اعتبارسنجی محلی JWT (امضا HS256، issuer، audience، exp) — بدون شبکه؛ توکن جعلی همین‌جا 401
   3. HybridCache: L1 حافظه (۵ ثانیه) → L2 Redis (۳۰ ثانیه) → در نبودِ هر دو: GET AdminPanel api/v1/panel-access/me
      (با X-Client-User-Agent برای بررسی دستگاه SESS-07 و X-Correlation-ID)
   4. ClaimsPrincipal: sub, name, sid, perm×N, scope_type, scope_id
   5. Authorization: perm:{key}؛ MustChangePassword = 403 برای همه
```

## تصمیم‌های طراحی

| موضوع | تصمیم | چرا |
|---|---|---|
| اعتبارسنجی | دو مرحله: JWT محلی + AdminPanel | JWT به‌تنهایی خروج و غیرفعال‌سازی را نمی‌فهمد؛ فقط AdminPanel ابطال نشست را می‌داند |
| کلید کش | `SHA-256(token + User-Agent)` | توکن خام هرگز در Redis نیست؛ مرورگر دیگر با همان توکن دوباره بررسی می‌شود |
| عمر کش | `min(30s, عمر باقی توکن)`، L1 پنج ثانیه | سقف تأخیر اعمال خروج اگر پیام لغو نرسد |
| هم‌زمانی | HybridCache (stampede protection) | ۲۰ درخواست هم‌زمان با یک توکن = ۱ تماس با AdminPanel (تست دارد) |
| ردشده | کش می‌شود | نشست بسته دوباره باز نمی‌شود |
| خطای AdminPanel | کش نمی‌شود، 503 + Retry-After | کاربر بی‌دلیل بیرون انداخته نمی‌شود |
| Resilience | AddStandardResilienceHandler: timeout ۲s/۵s، ۲ retry، circuit breaker | GET است و تکرارش بی‌خطر |
| ابطال فوری | Redis Pub/Sub کانال `admin-panel:sessions:revoked` → `RemoveByTag(panel-user:{id})` | همهٔ نمونه‌ها در کمتر از یک ثانیه |
| Redis قطع | `AbortOnConnectFail=false` | سرویس بالا می‌ماند و با L1 کار می‌کند؛ `/health/ready` قرمز می‌شود |
| داده | گزارش به ازای هر محدوده کش می‌شود (برچسب `reports:branch-summary`) | کاربرهای یک شعبه یک مدخل مشترک دارند |

## اجرا

```bash
dotnet test OmidBank.ResourceSample.slnx                                  # ۲۲ تست؛ ۳ تست Redis جدا:
REDIS_TEST_CONNECTION=localhost:6379 dotnet test OmidBank.ResourceSample.slnx   # ۲۵ تست
dotnet run --project src/OmidBank.ResourceSample.Api                      # Development: Redis localhost، AdminPanel :5080
```

با Docker همه‌چیز از پوشهٔ `AdminPanelMicroservice`: `docker compose up -d --build` و بعد از Kong روی
`http://localhost:8000/api/v1/reports/branches`.

تنظیمات stage/prod: `ConnectionStrings:Redis`، `AdminPanel:BaseUrl` (آدرس داخلی)، `AdminPanel:SigningKey`
(همان Secret که AdminPanel دارد).

## ابطال فوری از طرف AdminPanel

هر بار که یک نشست در AdminPanel بسته می‌شود (خروج، ورود جدید، تغییر یا ریست رمز، غیرفعال‌سازی، تغییر نقش، ادمین)،
رویداد `PanelSessionEnded` بعد از SaveChanges شناسهٔ کاربر را روی `admin-panel:sessions:revoked` منتشر می‌کند
(`SessionRevocation:Channel`؛ فقط وقتی `ConnectionStrings:Redis` تنظیم شده). اگر Redis موقتاً نباشد خطا فقط لاگ می‌شود
و سقف تأخیر همان `CacheSeconds` است. تغییر کلیدهای یک دسترسی (بدون بستن نشست) هم حداکثر بعد از `CacheSeconds` اعمال می‌شود.
