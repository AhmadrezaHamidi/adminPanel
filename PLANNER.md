# PLANNER

## Current status
- شاخهٔ کاری: `refactor/facility-structure` (هنوز با `main` ادغام نشده؛ PR ساخته نشده).
- پشتهٔ محلی: فرانت `:5173`، Identity (`Admin.Api`) `:5079` روی SQL Server Express محلی (`IdentityDev`)، Facility `:5089` با SQLite و دادهٔ نمونه.
  اجرای Facility: `dotnet run --project facilityservice/src/FacilityService.Api --urls http://localhost:5089` (با `FacilityPanel__SeedSampleData=true`).
- Facility الان یک سرویس جدا در `facilityservice/` است (سولوشن، src، test، tools، Database، docs)؛ سولوشن ریشه هر دو را دارد.
- تست‌ها: .NET سبز (Identity 37 + 74، Facility 56 + 1 Skip)، فرانت 65 تست.
- ⚠ Visual Studio باز: بعد از جابه‌جایی پوشه‌ها `AdminPanel.sln` یا `facilityservice/FacilityService.sln` را دوباره باز کن.

## Done
- اجرای کامل پشته روی SQLEXPRESS و تأیید هم‌خوانی UI با DB برای ۵ نقش
- سند ارزیابی داستان‌های کاربری و امتیازدهی: `Docs/Panel-Assessment.md`
- ورود سریع توسعه (۷ کاربر نمونه) + ریدایرکت بعد از ورود به اولین تب مجاز
- بازچینی Facility مثل identityservice: Contracts و IoC، یک پوشه برای هر Command/Query + Handler، `Configuration/<Context>`، `Controllers/V2/<Context>` — `Docs/Architecture.md`
- بازطراحی UI/UX فرانت (سایدبار راست، تم روشن/تیره، ورود دوپنله، داشبورد، اسکلت بارگذاری) — `frontend/DESIGN.md`
- راهنمای `/guide` برای هر دو API (Flowها، ترتیب کار، فهرست Endpointها) و کوتاه‌کردن توضیح Swagger — `python3 tools/build-api-guide.py`
- سند همهٔ جدول‌ها (۳۰ جدول، ۲۷۳ فیلد، دلیل ایجاد، آدرس سولوشن): `Docs/Database-Tables.md` — `python3 tools/build-db-doc.py`
- PDF همهٔ md ها در `pdf/` (Flowها با Route کامل و ترتیب فراخوانی) — `python3 tools/build-pdfs.py`؛ Routeهای Flowها با کنترلرها تطبیق داده و اصلاح شد
- رفع باگ خروج: `IPanelSessionStore.Remove` ← `Revoke` (علامت «revoked» در Redis به‌جای حذف)، تا توکن بعد از خروج رد شود؛ تست `Token_is_rejected_after_logout`؛ پچ `IdentityMerge/` هم به‌روز شد (2026-10-16). ⚠ اگر Redis پاک شود، توکن‌های خارج‌شده تا انقضا دوباره معتبرند.
- جداکردن Facility در `facilityservice/` با نام‌های `FacilityService.Api|Application|Contracts|Domain|Infrastructure|IoC`

- تصمیم‌های بیزنس (2026-10-16): شعبهٔ دیجیتال فقط مشاهده (Q1/Q2/Q8)، حذف «تأیید شعبهٔ دیجیتال» از کاربر شعبه (Q9 — seed، mock، تست، و IdentityDev محلی)، داشبورد فقط شعبه (Q13)، بازگردانی فعلاً ساخته نمی‌شود؛ بعداً فقط ویرایش شرکت/پرسنل و تنظیمات طرح (Q16)

## Next task
بازچینی بخش Identity با همان سبک (پروژهٔ `Contracts` و `IoC` جدا، `Handler/<Context>`، پوشهٔ `identityservice/` مثل `facilityservice/`)، بعد ساخت PR و ادغام شاخه.

## Backlog (کارهای مانده)

### بک‌اند — ساختار (همان دست‌خط identityservice)
- [ ] **Repository واقعی:** `IRepositories` در Domain و `Repositories/<Context>` در Infrastructure برای Facility؛ الان Handlerها مستقیم از `IFacilityPanelDbContext` می‌خوانند (دلیل در `Docs/Architecture.md` بخش ۶)
- [ ] بازچینی Identity: `Contracts/Admin/{CommandResponses,ReadModels}`، `IoC`، `Handler/<Context>/Commands|Queries/<Name>/` (الان `Handler/Admin` و قراردادها داخل Application)
- [ ] انتقال Identity به پوشهٔ `identityservice/` (تقارن با `facilityservice/`) و به‌روزرسانی مسیرها
- [ ] پروژهٔ `Services` (اگر سرویس بیرونی مشترک لازم شد)؛ نام stub `FacilityPanel.Api.Attribute` را با کد واقعی هماهنگ کن
- [ ] Worker صف Outbox (Identity)
- [ ] اعمال پچ `IdentityMerge/` روی ریپوی واقعی identityservice و اجرای اسکریپت‌های `Database/02..07` روی دیتابیس واقعی

### امنیت (یافته‌های بازبینی 2026-10-16)
- [ ] **CSRF:** کوکی روی HTTPS با `SameSite=None` و Endpointهای `[FromForm]` در Facility (تصمیم وام، حذف پرسنل، لغو قرارداد) بدون Antiforgery ← فرم بین‌سایتی بدون preflight اجرا می‌شود. Antiforgery یا هدر سفارشی اجباری اضافه کن.
- [ ] قفل ورود فقط با نام کاربری ← هر کسی با ۵ تلاش (با کپچای درست) می‌تواند حساب دیگری را یک ساعت قفل کند.

### بک‌اند — کارایی و داده
- [ ] داشبورد با Query تجمیعی در دیتابیس (الان همهٔ شرکت‌ها و وام‌ها را در حافظه می‌خواند)
- [ ] تست بار؛ اجرای تست‌های Handler روی SQL Server (الان SQLite)
- [ ] ثبت ورود ناموفق به‌خاطر کپچای غلط/قفل موقت در `PanelSecurityAuditLog` (فقط رمز غلط ثبت می‌شود)
- [ ] تأیید اینکه ساخت کاربر در «گزارش تغییرات» (فیلتر کاربران) دیده می‌شود (Q16)
- [ ] ذخیرهٔ فایل در Minio (تست بدون سرور Skip می‌شود) و ایمپورت اکسل با فایل واقعی
- [ ] Deny دامنه‌دار در `Me` (الان فقط سمت سرور اعمال می‌شود)
- [ ] جایگزینی کلیدها و کش توسعه برای پروداکشن (`DevJwtService`، Redis درون‌حافظه، `InternalApi:Key`)

### تصمیم‌های بیزنس (نیاز به پاسخ تو)
- [ ] Q14 (تنظیم مرحلهٔ دیجیتال در اطلاعات پایه طرح)، Q18 (۷ نقش نمونه)، و بقیهٔ Qها با پیش‌فرض فعلی: `Docs/AdminPanel-Matrix-Mapping.md`

### فرانت
- [ ] کنترل صفحه‌بندی در UI (الان سقف ۱۰۰ ردیف)
- [ ] بازطراحی عمیق صفحه‌های فرم‌محور (ثبت شرکت، پرسنل، تخصیص وام، تأییدها) و حالت خالی/اسکلت برای همه
- [ ] صفحهٔ ساخت/ویرایش نقش و گروه‌بندی ماتریس نقش
- [ ] اجرای E2E پلی‌رایت روی UI جدید (اجرا نشده)؛ بررسی روی گوشی واقعی
- [ ] تست نوشتن (ثبت شرکت، تأیید وام، معرفی پرسنل) با ۴ نقش غیرادمین از UI

### عملیاتی
- [ ] ۵ پیشنهاد Dependabot (PR های #3 #4 #5 #6 #8: vite، react-router، vitest…) را بررسی و با تست فرانت ادغام کن
- [ ] بعد از هر تغییر در md ها: `python3 tools/build-pdfs.py` (PDFها دستی به‌روز نمی‌شوند)
- [ ] پاک‌کردن کاربر آزمایشی `uitest` از `IdentityDev`
- [ ] (اختیاری) تغییر connection string در `Admin.Api/appsettings.Development.json` به `.\SQLEXPRESS`
- [ ] ساخت Pull Request برای `refactor/facility-structure`
- [ ] ۲۶ آسیب‌پذیری وابستگی که GitHub روی شاخهٔ پیش‌فرض گزارش می‌دهد (Dependabot)

Last updated: 2026-10-16 15:50
