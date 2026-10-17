# گزارش فاصلهٔ پیاده‌سازی با Business Storyها

تاریخ: 2026-10-16 — مرور فقط‌خواندنی توسط سه گروه (بک‌اند، فرانت، تست).
منابع: `Docs/UserStory-Tests.md`، `Docs/Panel-Assessment.md`، `Docs/facility-admin-tasks-v2.md`، تصمیم‌های Q1–Q18 در `Docs/AdminPanel-Matrix-Mapping.md` (تصمیم‌ها بر متن قدیمی Story مقدم‌اند).
هیچ تستی در این مرور اجرا نشد؛ همهٔ موارد از خواندن کد است.

## ۱. خلاف تصمیم بیزنس (اولویت اول)

| # | مورد | نقش | شاهد | مشکل |
|---|---|---|---|---|
| C1 | Q12 / قاعدهٔ ۱ (F-R5.8) | کاربر شعبه | `facilityservice/src/FacilityService.Application/Handler/Loans/Queries/SearchLoanRequests/SearchLoanRequestsQueryHandler.cs:16` | لیست وام فقط با شعبه فیلتر می‌شود نه وضعیت؛ کاربر شعبه درخواست‌های «در انتظار مدیر شرکت» را می‌بیند. |
| C2 | Q16 — بازگردانی فعلاً ساخته نمی‌شود | ادمین | بک: `.../ChangeLogs/Commands/RestoreChange/RestoreChangeCommandHandler.cs:20-38`، `Controllers/V2/ChangeLogs/ChangeLogsController.cs:27-28` — فرانت: `frontend/src/pages/ChangeLogPage.tsx:33` | Restore برای تغییر مانده و حذف پرسنل فعال است و دکمه‌اش در UI نمایش داده می‌شود. |

## ۲. کمبودهای مهم بک‌اند

| مورد | نقش | شاهد | مشکل |
|---|---|---|---|
| US-A6 / F-R8.9 تصمیم ادمین با توضیح + فایل | ادمین | `.../Approvals/Commands/DecideLoanRequests/DecideLoanRequestsCommandHandler.cs:23,37-39` | فایل اختیاری است و توضیح فقط برای رد اجباری است. |
| F-R5.10 / F-R8.10 جلوگیری از ثبت تکراری | منابع انسانی/مدیر/شعبه | `CreateLoanRequestsCommandHandler.cs:14-46` | Idempotency-Key وجود ندارد؛ ارسال دوباره اعتبار شرکت را دو بار رزرو می‌کند. |
| Q4 تغییرات پرسنل برای شعبه | کاربر شعبه | `.../ChangeLogs/Shared/ChangeLogHandlerBase.cs:15-16` | جست‌وجوی گزارش تغییرات بر اساس دسته فیلتر نمی‌شود؛ شعبه نام پرسنل را در لاگ می‌بیند. |
| F-R7.3 ثابت ماندن تنظیم تأیید دیجیتال برای هر درخواست | دیجیتال/شعبه | `DecideLoanRequestsCommandHandler.cs:35,49`، `Domain/Entity/Loans/LoanRequest.cs:78` | تنظیم هنگام تأیید اعتبارات خوانده می‌شود؛ تغییرش روی درخواست‌های در جریان اثر دارد. |
| F-R5.5 وضعیت اولیه بسته به ثبت‌کننده | مدیر شرکت | `LoanRequest.cs:47` | درخواست خود مدیر هم در صف تأیید خودش می‌رود. |
| F-C3.2 تاریخچهٔ نسخهٔ مانده | شعبه | `Domain/Entity/Companies/MonthlyBalance.cs` | مقدار رونویسی می‌شود. |
| F-0.3.x اعتبارسنجی فایل | شعبه/منابع انسانی | `FacilityService.Contracts/Common/FileRules.cs:20-28` | فقط پسوند و حجم؛ بدون بررسی محتوا، محدودیت zip، یا `[RequestSizeLimit]`. |
| حذف شرکت با وام باز | ادمین | `DeleteCompanyCommandHandler.cs:16-19` | وام‌های در انتظار شرکت حذف‌شده هنوز قابل تأییدند. |
| A4.1 مصرف اتمیک کپچا | همه | `identityservice/.../LoginHandler.cs:55-56` | خواندن و حذف دو مرحله است؛ دو ورود موازی با یک کپچا ممکن است. |
| A4.11 لاگ ورود ناموفق | همه | `LoginHandler.cs:59` | کپچای غلط قبل از ثبت Audit برمی‌گردد. |
| A6.5 / A12.3 Outbox | ادمین | `IdentityService.Domain/Entity/OutboxMessageEntity.cs` | جدول هست، نویسنده و خواننده ندارد. |
| A3.4 Deny در `Me` | کاربر دارای استثنا | `.../Queries/GetMe/GetMeQueryHandler.cs:25` | فقط Allow برمی‌گردد؛ دکمه نمایش داده می‌شود و سرور 403 می‌دهد. |

## ۳. کمبودهای فرانت

| مورد | نقش | شاهد | مشکل |
|---|---|---|---|
| Q14/Q9 صف تأیید شعبهٔ دیجیتال | ادمین، دیجیتال | `frontend/src/pages/routes.tsx:12-25`، `pages/ApprovalPages.tsx:54` | صفحه و فراخوانی API ندارد؛ با روشن شدن مرحله، درخواست‌ها در PendingDigital گیر می‌کنند. |
| Q14 سوییچ تأیید دیجیتال | ادمین | `api/types.ts:55-59`، `pages/BasicInfoPage.tsx:9-17` | در فرم اطلاعات پایه نیست؛ `waitingPeriodDays` هم قابل ویرایش نیست. |
| Q16 / A12.5 لاگ «کاربران» | ادمین، دیجیتال | `pages/ChangeLogPage.tsx:14,21` | فقط از Facility می‌خواند و همیشه خالی است؛ Audit امنیتی Identity استفاده نمی‌شود. |
| ویرایش و حذف شرکت | ادمین، شعبه | `pages/CompaniesPage.tsx:47-51` | دکمه ندارد؛ API آماده است. |
| دانلود مستندات مانده و قرارداد | ادمین، دیجیتال، شعبه | `pages/CompaniesPage.tsx:233` | فقط فهرست، بدون لینک دانلود. |
| افزودن فرد به درخواست وام | ادمین، مدیر، منابع انسانی | `pages/LoansPage.tsx:172-174` | فقط حذف هست. |
| US-A3 ساخت نقش و استثنای دامنه‌دار | ادمین | `pages/UsersPage.tsx:117,135,143-199` | ساخت نقش نیست؛ استثنا همیشه سراسری ذخیره می‌شود. |
| A10 بازنشانی رمز، ابطال نشست، تغییر رمز خود | ادمین (+ همه) | `api/HttpPanelApi.ts:95,105-106` | Endpoint هست و UI ندارد. |
| US-A6 تصمیم ادمین | ادمین | `components/DecisionModal.tsx:29-34` | توضیح و فایل اختیاری؛ صف مدیر فیلد پیوست ندارد. |
| US-A2 دلایل رد پرسنل | ادمین | `pages/BasicInfoPage.tsx:75-79` | قابل مدیریت نیست. |
| شمارندهٔ تب | مدیر | `components/Layout.tsx:31` | تأیید پرسنل شمرده نمی‌شود. |
| صفحه‌بندی | همه | `api/HttpPanelApi.ts:13` | سقف ۱۰۰ ردیف بدون کنترل صفحه. |

## ۴. پوشش تست

| نقش | پوشش کامل | ضعیف | بدون تست |
|---|---|---|---|
| ادمین | 5 | 2 | 0 |
| شعبهٔ دیجیتال | 1 | 3 | 0 |
| کاربر شعبه | 8 | 2 | 0 |
| مدیر شرکت | 7 | 1 | 0 |
| منابع انسانی | 4 | 2 | 0 |
| بین‌نقشی (ماتریس seed، پنهان شدن تب) | 0 | 1 | 1 |

نکته‌ها:
- تست‌های `frontend/src/stories/*` روی mock اجرا می‌شوند؛ 403/404 آن‌جا قواعد mock را می‌سنجد نه سرور.
- E2E سی‌شارپ (`e2e/AdminPanel.E2E`، گزارش `e2e/out/E2E-Report.md`) در زمان مرور ۱۳ از ۲۰ بود (fixture فایل ثبت شرکت خیلی کوچک)، ولی طبق PLANNER بعداً به ۲۱/۲۱ رسید. تستر پایتون (`tools/e2e/out/E2E-Report.md`) ۳۵۹/۳۵۹.

۵ تستی که ارزش افزودن دارند:
1. تطبیق ماتریس seed: پارس `identityservice/Database/05_seed_facility_permissions.sql` و چک هر نقش × کلید با ماتریس توافق‌شده (الان drift seed گرفته نمی‌شود).
2. دامنهٔ ایمپورت منابع انسانی: `ImportPersonnelCommand` برای شرکت دیگر ← 403/404 (Handler و HTTP).
3. Restore فقط ادمین: شعبه/دیجیتال/مدیر ← 403.
4. ممنوعیت نوشتن دیجیتال در Facility و Identity + یک حالت مثبت با Allow override (US-C2).
5. تصمیم بیرون از دامنه: manager3 روی درخواست آلفا، مدیر روی `CreditApprovals/Decisions` ← 403؛ تأیید گروهی ادمین با توضیح و فایل اجباری.

## ۶. اولویت پیشنهادی

1. C1 — فیلتر وضعیت برای کاربر شعبه در جست‌وجو، جزئیات و شمارنده‌های وام.
2. C2 — غیرفعال کردن Restore در بک و پنهان کردن دکمه در فرانت (یا بازکردن Q16).
3. ~~صف و سوییچ تأیید شعبهٔ دیجیتال در فرانت.~~ ✅ انجام شد (2026-10-17).
4. Idempotency برای ثبت درخواست وام.
5. تصمیم ادمین با توضیح و فایل اجباری (بک + فرانت).
6. تست تطبیق ماتریس seed.
