# PLANNER

## Current status
پشتهٔ محلی بالا می‌آید (فرانت 5173، Admin.Api 5079 روی SQL Server Express محلی، FacilityPanel.Api 5089 با SQLite و دادهٔ نمونه).
ارزیابی نقش‌ها نوشته شد: `Docs/Panel-Assessment.md`.

## Done
- اجرای کامل پشته روی SQLEXPRESS و تأیید هم‌خوانی UI با DB (کاربران، شرکت‌ها، اطلاعات پایه)
- سند ارزیابی داستان‌های کاربری، امتیازدهی و فهرست کمبودها

- ورود سریع توسعه (۷ کاربر نمونه روی صفحهٔ ورود) و ریدایرکت بعد از ورود به اولین تب مجاز

## Next task
تصمیم بیزنس برای Q1، Q2، Q8، Q9، Q16 و کنترل صفحه‌بندی در UI (موارد ۲ و ۳ سند ارزیابی)

## Backlog
- داشبورد با Query تجمیعی در دیتابیس
- صفحهٔ ساخت/ویرایش نقش و گروه‌بندی ماتریس نقش
- Worker صف Outbox، تست بار، تست روی SQL Server
- اسکلت بارگذاری و واکنش‌گرایی
- پاک کردن کاربر آزمایشی `uitest` از IdentityDev
- (اختیاری) تغییر connection string در `Admin.Api/appsettings.Development.json` به SQLEXPRESS

Last updated: 2026-10-13 13:40
