# PLANNER

## Current status
پشتهٔ محلی بالا می‌آید (فرانت 5173، Admin.Api 5079 روی SQL Server Express محلی، FacilityPanel.Api 5089 با SQLite و دادهٔ نمونه).
ارزیابی نقش‌ها نوشته شد: `Docs/Panel-Assessment.md`.

## Done
- اجرای کامل پشته روی SQLEXPRESS و تأیید هم‌خوانی UI با DB (کاربران، شرکت‌ها، اطلاعات پایه)
- سند ارزیابی داستان‌های کاربری، امتیازدهی و فهرست کمبودها

- ورود سریع توسعه (۷ کاربر نمونه روی صفحهٔ ورود) و ریدایرکت بعد از ورود به اولین تب مجاز

- بازچینی Facility مثل identityservice: پروژه‌های Contracts و IoC، پوشهٔ Command/Query/Handler برای هر Endpoint، Configuration/<Context> در Infrastructure، Controllers/V2/<Context> (شاخهٔ `refactor/facility-structure`؛ تست‌ها سبز) — `Docs/Architecture.md`

- بازطراحی UI/UX فرانت (سایدبار راست، تم روشن/تیره، صفحهٔ ورود دوپنله، داشبورد، اسکلت بارگذاری، واکنش‌گرا) — `frontend/DESIGN.md`

## Next task
بازچینی بخش Identity (Contracts و IoC جدا، Handler/<Context>) مثل ریپوی واقعی؛ بعد ادغام شاخهٔ `refactor/facility-structure`

## Backlog
- داشبورد با Query تجمیعی در دیتابیس
- صفحهٔ ساخت/ویرایش نقش و گروه‌بندی ماتریس نقش
- Worker صف Outbox، تست بار، تست روی SQL Server
- صفحه‌بندی در UI؛ حالت خالی و اسکلت برای بقیهٔ صفحه‌ها؛ ماتریس نقش گروه‌بندی‌شده
- اجرای E2E پلی‌رایت روی UI جدید (اجرا نشد)
- پاک کردن کاربر آزمایشی `uitest` از IdentityDev
- (اختیاری) تغییر connection string در `Admin.Api/appsettings.Development.json` به SQLEXPRESS

Last updated: 2026-10-13 16:00
