# برنامه کارهای باقی‌مانده (PLANNER) — ورود و امنیت BackOffice.Identity

آخرین به‌روزرسانی: ۱۸ آذر ۱۴۰۵ (2026-12-09). مخزن: https://github.com/AhmadrezaHamidi/adminPanel ، شاخه `v3` ، پوشه `BackOfficeIdentityMicroservice`.
این فایل برای تحویل کار به یک AI یا برنامه‌نویس دیگر است. جدول بند به بند گزارش ورود: [README.remaining-work.fa.md](README.remaining-work.fa.md). (برنامهٔ قدیمی دامنه که همه‌اش انجام شده: [PLANNER.fa.md](PLANNER.fa.md).)

## قواعد کار مهسا
- تغییر کم و کوچک؛ DateTime.Now (نه UtcNow)؛ تغییر دیتابیس فقط با EF Core migration؛ Common را بدون پرسیدن عوض نکن.
- هر کار روی شاخهٔ جدید از `v3` و یک PR؛ توضیح PR فارسی.

## انجام و merge شده (روی v3)
- #74 تغییر نام به BackOffice.Identity، #75/#76/#77 رفع ایرادهای QA، #78 همگام‌سازی Common با میلاد
- #79 mock فقط در Development، #80 رفع build، #81 نشست ۲ ساعته، #82 سقف OTP و پیامک هر کاربر، #84 گزارش باقی‌مانده

## PR باز
| PR | کار | بند | نکته |
|---|---|---|---|
| #83 | محدودیت IP پنل (Kong و سرویس) | ۱ | دواپس رنج‌ها را پر کند |
| #85 | کپچای اتمیک، بستن نشست با تغییر دستگاه | ۹، ۱۰ | بدون migration |
| #86 | هشدار امنیتی و پیامک اطلاع‌رسانی | ۶ | enum رویداد ۱۷–۱۹، `SendNoticeAsync` |
| #87 | رمز موقت ساخته‌شده توسط سرور با انقضا | ۷ | |
| #88 | OTP قبل از تغییر رمز موقت | ۳ | `SendNoticeAsync` (مشترک با 86/90) |
| #89 | Kong با Redis و تشخیص spraying | ۱۱ | |
| #90 | **پیش‌نویس**: پیامک به شمارهٔ قدیم هنگام تغییر موبایل (فقط طرح، ۸ گام در [README.mobile-change-sms.fa.md](README.mobile-change-sms.fa.md) روی شاخهٔ همان PR) | ۸ | بعد از 86 پیاده شود |

## ترتیب پیشنهادی merge (برای کم شدن conflict)
1. **#85** (مستقل، کوچک)
2. **#83** (appsettings و deploy)
3. **#86** (پایهٔ `SendNoticeAsync` و enum)؛ بعد از آن #88 و #90 را روی v3 جدید rebase کنید
4. **#88**
5. **#87**
6. **#89** (appsettings و remaining-work)
7. **#90** (پیاده‌سازی ۸ گام، پس از 86 و 88)

conflict قابل انتظار: `SendNoticeAsync` (86/88/90)، مقدارهای enum `ESecurityEventType` ۱۷–۱۹ (86 و کارهای بعدی؛ شمارهٔ تکراری نده)، `appsettings.json` (83/85/86/89)، `README.deploy.fa.md` و `README.remaining-work.fa.md` (۸۸ و ۸۹ هر دو ویرایش می‌کنند؛ بعد از هر merge جدول وضعیت را به‌روز کن).

## در حال انجام
- بند ۱۲ تأیید هویت دوباره (step-up): thread در حال پیاده‌سازی، هنوز PR ندارد.
- اجرای محلی روی سیستم مهسا (thread جدا).

## متوقف (اولویت کم)
۱۳ سیاست رمز · ۱۴ WebAuthn (طرح موجود) · ۱۶ otpTracker در کوکی · ۱۷ CSRF وابسته به نشست.

## موانع Production
1. **ادمین اولیه:** بیرون از Development هیچ seed اجرا نمی‌شود؛ باید `--bootstrap-admin` ساخته شود یا داده از Identity فعلی منتقل شود (تصمیم باز).
2. **FacilityContracts:** adapter سامانهٔ واقعی قرارداد نیست و بیرون از Development بالا نمی‌آید؛ منتظر مستند API.

## کارهای دواپس
`IpRestriction:AllowedNetworks` و ip-restriction کونگ (شعب، ستاد، VPN) · `ForwardedHeaders:KnownNetworks` در stage/prod · `AdminPanel__BaseUrl` ← `BackOfficeIdentity__BaseUrl` · Redis برای rate limit کونگ · `Sms:BaseUrl` و `Shahkar:BaseUrl` واقعی. جزئیات: [README.deploy.fa.md](README.deploy.fa.md).

## منتظر تصمیم مهسا
باز کردن PR مخزن میلاد (`sync/adminpanel-common`) · پاک‌سازی appsettings · rate limit endpointهای داخلی و رمزهای پیش‌فرض · مشخصات API قرارداد.

## تغییرات برای فرانت
فهرست تغییر ورودی/خروجی APIها: [frontend-api-changes.fa.md](frontend-api-changes.fa.md) (تا ۲۰۲۶-۱۱-۲۴؛ جریان ورود پیامکی و تغییر رمز؛ تغییرهای PRهای باز بالا را پس از merge به آن اضافه کن).

## سیستم محلی
- بعد از `git pull` روی `v3`: `docker compose up -d --build` در پوشه `BackOfficeIdentityMicroservice`.
- Kong: `http://localhost:8000` ، مسیرها `/gateway/adminpanel/...` و `/gateway/facility-contracts/...` ؛ Scalar: `http://localhost:8000/gateway/adminpanel/scalar/v1`.
- ورود: `panel.owner` ، رمز موقت `Change1234` ، کد پیامک `123456`.
