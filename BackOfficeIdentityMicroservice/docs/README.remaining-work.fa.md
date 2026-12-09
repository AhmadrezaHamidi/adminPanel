# گزارش کارهای باقی‌مانده (۱۸ آذر ۱۴۰۵ / 2026-12-09)

برای مهسا و دواپس. هر مورد با v3 و PRهای باز بررسی شده است. ✅ انجام و merge شده، 🟡 PR باز (منتظر merge)، 🔧 در دست کار یا منتظر تأیید، ⏸ فعلاً متوقف (اولویت کم).

برنامهٔ کامل، ترتیب merge و سیستم محلی: [PLANNER.remaining.fa.md](PLANNER.remaining.fa.md)

## آدرس پروژه و اجرا

- مخزن: https://github.com/AhmadrezaHamidi/adminPanel
- شاخه: `v3`
- پوشه: `BackOfficeIdentityMicroservice` (سرویس‌های دیگر شاخه: `FacilityContractsMicroservice`، `ResourceSampleMicroservice`، `Common`)
- اجرای محلی و معماری: [README سرویس](../README.md)
- استقرار Stage و Production (برای دواپس): [README.deploy.fa.md](README.deploy.fa.md)

## ۱. بررسی امنیتی ورود (گزارش ۱۷ موردی)

گزارش کامل: https://claude.ai/artifact/DQsjVK35DPybXNq5qLkj4f

| # | موضوع | وضعیت |
|---|---|---|
| ۱ | محدودسازی IP پنل (Kong و `IpRestriction:AllowedNetworks`) | 🟡 PR #83 |
| ۲ | سقف تلاش OTP و پیامک روزانه برای هر کاربر | ✅ PR #82 |
| ۳ | اول OTP، بعد تغییر رمز موقت | 🟡 PR #88 (کد کامل و تست سبز؛ منتظر review، تغییر فرانت و اجرای اسکریپت‌های PowerShell روی سرور واقعی. مهلت تغییر رمز بعد از کد همان ۳۰ دقیقهٔ ورود است؛ کوتاه‌ترش ستون و migration می‌خواهد) |
| ۴ | `Otp:TestMode` فقط در Development | ✅ PR #79 |
| ۵ | نشست ۲ ساعته، کوکی بدون Expires | ✅ PR #81 |
| ۶ | هشدار رویداد امنیتی و پیامک اطلاع‌رسانی | 🔧 |
| ۷ | ریست ادمین با رمز موقت ساختهٔ سرور | 🔧 |
| ۸ | پیامک به شمارهٔ قبلی بعد از تغییر موبایل | 🔧 |
| ۹ | حذف اتمی کپچا | 🔧 |
| ۱۰ | بستن نشست وقتی دستگاه فرق دارد | 🔧 |
| ۱۱ | Redis برای Kong و تشخیص password spraying | 🔧 |
| ۱۲ | احراز دوباره برای کارهای حساس (step-up) | 🟡 PR #92 |
| ۱۳ | سیاست رمز (فهرست رمزهای رایج، سقف ۷۲ بایت bcrypt) | ⏸ |
| ۱۴ | WebAuthn برای ادمین‌ها | ⏸ |
| ۱۵ | throttle پیش از کپچا | ✅ PR #77 |
| ۱۶ | otpTracker در کوکی | ⏸ |
| ۱۷ | CSRF وابسته به نشست (HMAC) | ⏸ |

## ۲. موانع Production

1. **seed دسترسی‌ها و ادمین اولیه:** بیرون از Development هیچ seed اجرا نمی‌شود، پس روی دیتابیس خالی کسی نمی‌تواند وارد شود. باید فرمان `--bootstrap-admin` ساخته شود یا داده از Identity فعلی منتقل شود (تصمیم باز؛ جزئیات در بخش ۶ راهنمای استقرار).
2. **FacilityContracts:** adapter سامانهٔ واقعی قرارداد وجود ندارد و بیرون از Development بالا نمی‌آید. منتظر مستند API آن سامانه هستیم.

## ۳. کارهای دواپس (Stage و Production)

- پر کردن `IpRestriction:AllowedNetworks` و بازه‌های `ip-restriction` در Kong برای شعب، ستاد و VPN.
- تنظیم `ForwardedHeaders:KnownNetworks`.
- تغییر نام `AdminPanel__BaseUrl` به `BackOfficeIdentity__BaseUrl` در Stage و Production.
- آدرس واقعی `Sms:BaseUrl` و `Shahkar:BaseUrl`.
- PR مربوط به Common به `miladultra275/common` را خود مهسا باید باز کند.

## ۴. موارد دیگر منتظر تصمیم

- PR پاک‌سازی appsettings: منتظر تأیید مهسا.
- پیشنهاد rate limit برای endpointهای داخلی و بررسی credentialهای پیش‌فرض: منتظر تأیید.

## جزئیات مورد ۱۲ (PR #92) و برنامهٔ مورد ۱۳

**مورد ۱۲:** `POST api/v1/authentication/step-up` با `{ "password" }`؛ `PanelSession.StepUpUntil` برای `Login:StepUpMinutes` (۵؛ صفر = خاموش). `[RequireStepUp]` روی ویرایش، تغییر نقش، غیرفعال و ریست رمز کاربر و ویرایش/غیرفعال نقش و مجوز؛ بدون آن 403 با کد `Session-StepUpRequired` (فرانت: دیالوگ رمز، step-up، تکرار درخواست). `panel-access/me` فیلد `StepUpExpiresInSeconds` دارد. رمز اشتباه با `LoginThrottle` (کلید `stepup:{userId}`) شمرده می‌شود و قفل، نشست را می‌بندد. رویدادها `StepUpSucceeded=17` و `StepUpFailed=18`. تست Kong اجرا نشده.

**مورد ۱۳ (شروع نشده):** فایل‌ها: `Core.Domain/PanelUsers/PlainPassword.cs` (همهٔ مسیرها از `PlainPassword.Of` رد می‌شوند)، `PasswordOptions.cs`، `PasswordWeakException`، `DevelopmentDataSeeder.cs`، `appsettings.Development.json`.
1. حداقل ۱۲ کاراکتر (`Password:MinLength`) برای همه.
2. رد رمز بیش از ۷۲ بایت UTF-8 (سقف ۶۴ کاراکتر می‌ماند).
3. فهرست رمزهای رایج (فایل embedded حدود ۱۰۰۰ رمز؛ بدون حساسیت به حروف، بعد از حذف رقم/نماد انتهایی و leet)، رد تکرار و توالی؛ خطای `PasswordBlockedException` با پیام جدا (از `scripts/GenerateMessages.cs`).
4. رمز seed `Change1234` و حدود ۳۰ رمز ۱۰ حرفی در تست‌ها باید ۱۲ حرفی شوند.
5. رمزهای فعلی کاربران دست نمی‌خورند؛ فرانت راهنمای «حداقل ۱۲» و پیام «رمز رایج» را نشان دهد.
