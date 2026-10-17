# PLANNER

## Current status
- شاخهٔ کاری: `main` (`refactor/facility-structure` ادغام شد).
- ریپوهای واقعی OmidBank روی این کامپیوتر نیستند (`D:` وجود ندارد)؛ مسیر محلی ریپوی مرجع را کاربر می‌دهد.
- پشتهٔ محلی: فرانت `:5173`، Identity (`identityservice/Admin.Api`) `:5079` روی SQL Server Express محلی (`IdentityDev`)، Facility `:5089` با SQLite و دادهٔ نمونه.
  اجرای Facility: `dotnet run --project facilityservice/src/FacilityService.Api --urls http://localhost:5089` (Seed نمونه در Development خودکار روشن است؛ برای Seed تازه فایل `facility-panel.db` را پاک کن).
- دو میکروسرویس مستقل در ریشه: `identityservice/` (Admin.Api، src، test، Database، Stubs، `IdentityService.sln`) و `facilityservice/` (src، test، tools، Database، docs، `FacilityService.sln`)؛ سولوشن مشترک در ریشه نیست و بین دو سرویس ProjectReference نیست.
- تست‌ها: .NET سبز (Identity 37 + 75، Facility 55 + 1 Skip)، فرانت 65 تست.
- ⚠ Visual Studio باز: سولوشن را ببند و `identityservice/IdentityService.sln` یا `facilityservice/FacilityService.sln` را باز کن.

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

- تصمیم‌های بیزنس (2026-10-16، دوم): Q3 مدیر شرکت مشاهده + مدیریت پرسنل، Q4 کاربر شعبه تب پرسنل را نمی‌بیند، Q6 لغو فقط مدیر شرکت و ادمین، Q12 درخواست منابع انسانی برای مدیر شرکت هم دیده می‌شود، Q14 مرحلهٔ دیجیتال در اطلاعات پایه طرح، Q18 ۷ نقش نمونه اختیاری — همه با پیش‌فرض فعلی کد یکی است؛ در `Docs/AdminPanel-Matrix-Mapping.md` ثبت شد

- انتقال Identity به `identityservice/` با سولوشن خودش (`IdentityService.sln`)، مثل `facilityservice/`؛ کد و ProjectReferenceهای داخل Identity دست نخورد (فاصلهٔ نسبی `Admin.Api` ↔ `src` ↔ `Database` حفظ شد). اصلاح مسیر در `AdminPanel.sln`، `FacilityService.sln`، تست Facility (`PanelPermissionsTests` و csproj)، `tools/*.py`، `.claude/launch.json` و سندها؛ پوشه‌های خالی باقی‌مانده (`src/FacilityService.*`، `FacilityPanel.Api/`، `bin/`، `obj/`) پاک شد. تست: Identity 37 + 75، Facility 56 + 1 Skip، build ریشه 0 خطا (2026-10-16)
- دو میکروسرویس کاملاً جدا: `AdminPanel.sln` ریشه حذف شد؛ ارجاع `IdentityService.Domain` از `FacilityService.sln` و تست Facility برداشته شد (تست مقایسهٔ نوع کلیدها حذف شد؛ هم‌خوانی کلیدها همچنان با `Every_key_is_seeded_in_sql_05` روی اسکریپت ۰۵ Identity چک می‌شود)؛ پیدا کردن ریشهٔ ریپو در تست‌ها و `FacilityErDoc` با `facilityservice/FacilityService.sln`. تست: Identity 112، Facility 55 + 1 Skip (2026-10-16)

- Seed کامل برای اجرای محلی (2026-10-16): `FacilityPanel:SeedSampleData` در `appsettings.Development.json` روشن شد؛ `FacilityPanelSampleData.SeedShowcaseAsync` (فقط اجرای محلی، نه تست‌های قدیمی) پرسنل بتا، درخواست تأییدشده با مرحلهٔ پس از تأیید، ردشده توسط مدیر و اعتبارات، لغوشده و ۹ لاگ تغییرات را اضافه می‌کند ← ۱۴ پرسنل، ۸ درخواست؛ تست `SampleDataTests`. بررسی همهٔ GETهای دو سرویس با ۷ کاربر نمونه: 200/403/404 مطابق ماتریس و دامنهٔ شعبه/شرکت. Facility 56 + 1 Skip.
- تستر E2E API (2026-10-16): `tools/e2e/api_tester.py` (`--direct` بدون Vite) — ۷ کاربر، ماتریس همهٔ GETها و خروجی‌ها، و ۲۳ جریان نوشتنی (اطلاعات پایه، شرکت، میانگین و مستند، پرسنل، وام تا تأیید دیجیتال و مرحلهٔ پس از تأیید، کاربر، لغو و حذف شرکت، خروج) با snapshot و diff ردیف‌به‌ردیف SQLite و `IdentityDev`؛ گزارش در `tools/e2e/out/E2E-Report.md` ← ۳۵۹/۳۵۹. باگ پیدا و رفع شد: کد ملی پرسنل رقم کنترل نداشت (F-0.4.2) ← `Domain/Helpers/NationalCode.cs` در `PersonnelData.Normalize` (فرم، ویرایش، اکسل)؛ Seed و تست‌ها و `Fixtures/personnel.xls` با کد معتبر. Facility 56 + 1 Skip.
- سناریوهای E2E به تفکیک Actor (2026-10-16): پروژهٔ `e2e/AdminPanel.E2E` (xUnit، طراحی Screenplay: Actor/Ability/Task/Question + Value Object و Builderهای دامنه، `TracedTask` با snapshot/diff دیتابیس، گزارش Observer) — ۲۱ سناریو برای ادمین، شعبهٔ دیجیتال، کاربر شعبه، مدیر شرکت، منابع انسانی و سفر کامل وام ← ۲۱/۲۱، صفر 5xx؛ گزارش `e2e/out/E2E-Report.md`؛ راهنما `e2e/README.md`. اجرا: `dotnet test e2e/AdminPanel.E2E` (بدون سرویس‌ها Skip).
- مرور Business Storyها با سه گروه بک‌اند/فرانت/تست (2026-10-16): `Docs/Story-Gap-Report.md` — ۲ مورد خلاف تصمیم (Q12: شعبه درخواست‌های «در انتظار مدیر» را می‌بیند؛ Q16: بازگردانی فعال است)، ۱۲ کمبود بک، ۱۲ کمبود فرانت، ۱۲ Story با تست ضعیف/بدون تست.

- رفع دو مورد خلاف تصمیم (2026-10-17، نوشته شد، **تست .NET اجرا نشد** چون حافظه تمام شد): Q12 — `ViewableLoans`/`CanSeeStage` در `FacilityPanelHandlerBase`، استفاده در `SearchLoanRequests` و `GetLoanRequest` (درخواست مرحلهٔ مدیر فقط برای دارندهٔ `manager-approval.view` یا `loans.create`)؛ تست `Q12_branch_user_does_not_see_requests_still_waiting_for_the_company_manager`. Q16 — `RestoreEnabled = false` در `ChangeLogHandlerBase` (DTO و Handler)، دکمه از `ChangeLogPage.tsx` برداشته شد و mock رد می‌کند؛ تست‌های `DashboardAndBasicInfoTests`/`PersonnelStoryTests` و `admin.stories.test.tsx` عوض شد. فرانت: typecheck و ۶۵ تست سبز.

- مستندسازی ریشهٔ پروژه (2026-10-17، Technical Writer): `README.md` ریشه با ساختار فعلی هم‌خوان شد — مسیرهای تو‌در‌توی اشتباه `facilityservice/facilityservice/...` اصلاح، `e2e/` و `.claude/launch.json` به درخت اضافه، بخش «اجرای محلی» (پورت‌ها، دستورها، Seed، ورود سریع، `/guide`) و جدول «سندها» اضافه، شمارش تست فرانت 59←65 و دستور `e2e` و `tools/e2e/api_tester.py` اضافه شد. PDFها هنوز بازسازی نشده‌اند.

- تأیید Q12/Q16 (2026-10-17): تست Facility سبز (60 پاس + 1 Skip)، فرانت 65 تست سبز.

- مبنای Identity = Domain واقعی (base inventory، 2026-10-17): stubهای Domain عیناً شکل پروژهٔ اصلی؛ ستون‌های پنل از فایل‌های اصلی بیرون آمد و در partialهای `*.Authorization.cs` است، پس پچ فایل‌های اصلی `PanelUserEntity`/`RoleEntity`/`PanelMenuEntity`/`PanelUserRoleEntity`/`ActiveTokenModel` را دیگر تغییر نمی‌دهد (۱۴ ← ۹ فایل موجود). Repositoryهای جدید `: IBaseRepository`. بخش ۲.۵ اسکریپت ۰۲ (ALTER روی `dbo.ActiveToken`) حذف شد چون ActiveToken در Mongo است و روی دیتابیس واقعی کل ۰۲ را برمی‌گرداند. `NationalCardSeries` در Person کاربر پنل. پچ روی نسخهٔ پایه بدون reject اعمال می‌شود. ابزار `tools/export-identity-source.ps1` برای گرفتن بقیهٔ لایه‌های پروژهٔ اصلی.

- کل Domain اصلی = مبنای ریپو (2026-10-17): inventory در `identityservice/base/`؛ `tools/inventory-to-stubs.py` همهٔ ۱۳۱ تایپ را در `src/IdentityService.Domain/_base/` (همان namespace و مسیر) می‌سازد و کد پنل روی آن build می‌شود. `UserModel` واقعی جای `PanelUserLoginModel`، `IUserRepository`/`IActiveTokenRepository`/`ActiveTokenModel` واقعی جای stubهای Application؛ وابستگی‌های بیرونی (Enums، `BaseEntity`، `IBaseGenericRepository`، `ObjectId`، …) در `Stubs/`؛ `RoleMenuModel` در inventory نبود (`_stubs/MissingFromInventory.cs`). میزبان توسعه متدهای لازم IUserRepository/IActiveTokenRepository را با DispatchProxy پیاده می‌کند. Build کامل سولوشن Identity بدون خطا؛ تست: Domain 37/37، Application 75/75 (dotnet-sdk-8.0 از مخزن Ubuntu).

## Next task
خروجی `tools/export-identity-source.ps1` از پروژهٔ اصلی identityservice (Application، Infrastructure، Admin.Api) ← هم‌شکل کردن بقیهٔ پچ با مبنای واقعی. بعد: صف و سوییچ «تأیید شعبهٔ دیجیتال» در فرانت (Q14؛ `Docs/Story-Gap-Report.md` بخش ۳ و ۶)، سپس Idempotency-Key برای ثبت درخواست وام.

## Backlog (کارهای مانده)

### بک‌اند — ساختار (همان دست‌خط identityservice)
- [ ] **Repository واقعی:** `IRepositories` در Domain و `Repositories/<Context>` در Infrastructure برای Facility؛ الان Handlerها مستقیم از `IFacilityPanelDbContext` می‌خوانند (دلیل در `Docs/Architecture.md` بخش ۶)
- [ ] بازچینی Identity: `Contracts/Admin/{CommandResponses,ReadModels}`، `IoC`، `Handler/<Context>/Commands|Queries/<Name>/` (الان `Handler/Admin` و قراردادها داخل Application)
- [ ] بعد از جابه‌جایی: `python3 tools/build-pdfs.py` و `build-api-guide.py` اجرا شوند (مسیرها در اسکریپت‌ها اصلاح شد، ولی PDFها با مسیر قدیم ساخته شده‌اند؛ Python روی این کامپیوتر در PATH نیست)
- [ ] پروژهٔ `Services` (اگر سرویس بیرونی مشترک لازم شد)؛ نام stub `FacilityPanel.Api.Attribute` را با کد واقعی هماهنگ کن
- [ ] Worker صف Outbox (Identity)
- [ ] اعمال پچ `IdentityMerge/` روی ریپوی واقعی identityservice و اجرای اسکریپت‌های `identityservice/Database/02..07` روی دیتابیس واقعی

### امنیت (یافته‌های بازبینی 2026-10-16)
- [ ] Stub محلی `OmidBank.Common` (`identityservice/Stubs/Stubs.cs`) رمز را برگشت‌پذیر ذخیره می‌کند (`"H:" + password`)؛ در IdentityDev رمز کاربران خوانا است. فقط توسعه — پکیج واقعی Nexus هش می‌کند؛ اگر دیتابیس توسعه جایی به اشتراک گذاشته می‌شود، stub را PBKDF2 کن (یافتهٔ E2E 2026-10-16)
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

### تصمیم‌های بیزنس
- [ ] Q5، Q7، Q10، Q11، Q15، Q17 هنوز با پیش‌فرض فعلی و بدون تأیید صریح: `Docs/AdminPanel-Matrix-Mapping.md`
- [ ] فرانت: سوییچ «مرحلهٔ تأیید شعبهٔ دیجیتال» در صفحهٔ اطلاعات پایه (بک‌اند `DigitalApprovalEnabled` را دارد، UI ندارد) — Q14
- [ ] فرانت: صف و تصمیم «تأیید شعبهٔ دیجیتال» (`GET DigitalApprovals`، `POST DigitalApprovals/Decisions` multipart) در UI نیست ← اگر مرحله روشن شود درخواست‌ها در PendingDigital می‌مانند (یافتهٔ E2E 2026-10-16)
- [ ] لغو درخواست وام `Description` اصلی درخواست را با «دلیل — توضیح» جایگزین می‌کند (متن اولیه فقط در History نمی‌ماند، از خود درخواست پاک می‌شود) — عمدی است یا فیلد جدا؟

### فرانت
- [ ] **صف و تصمیم «تأیید شعبهٔ دیجیتال» در UI نیست:** بک‌اند `GET DigitalApprovals` و `POST DigitalApprovals/Decisions` (multipart) دارد ولی `HttpPanelApi`/صفحه‌ها هیچ‌کدام را صدا نمی‌زنند؛ کاربر دیجیتال از پنل نمی‌تواند مرحلهٔ خودش را انجام دهد (یافتهٔ E2E 2026-10-16)
- [ ] کنترل صفحه‌بندی در UI (الان سقف ۱۰۰ ردیف)
- [ ] بازطراحی عمیق صفحه‌های فرم‌محور (ثبت شرکت، پرسنل، تخصیص وام، تأییدها) و حالت خالی/اسکلت برای همه
- [ ] صفحهٔ ساخت/ویرایش نقش و گروه‌بندی ماتریس نقش
- [ ] اجرای E2E پلی‌رایت روی UI جدید (اجرا نشده)؛ بررسی روی گوشی واقعی
- [ ] تست نوشتن (ثبت شرکت، تأیید وام، معرفی پرسنل) با ۴ نقش غیرادمین از UI

### عملیاتی
- [ ] ۵ پیشنهاد Dependabot (PR های #3 #4 #5 #6 #8: vite، react-router، vitest…) را بررسی و با تست فرانت ادغام کن
- [ ] بعد از هر تغییر در md ها: `python3 tools/build-pdfs.py` (PDFها دستی به‌روز نمی‌شوند)
- [ ] پاک‌کردن کاربر آزمایشی `uitest` از `IdentityDev`
- [ ] دادهٔ آزمایشی E2E (کاربران `e2e*` غیرفعال، شرکت‌های «شرکت تست …» حذف‌شده، پرسنل/وام «پرسنل تست …») در IdentityDev و `facility-panel.db`؛ نسخهٔ پشتیبان قبل از تست: `IdentityDev-before-e2e-20261016.bak` (پوشهٔ Backup خود SQL Server)
- [ ] ⚠ حافظهٔ commit سیستم نزدیک سقف (۲٫۳ از ۲۵٫۸ گیگ آزاد، ۲۸ پروسهٔ node) ← Facility و Vite وسط کار crash کردند و UI «خطای سرور» (۵۰۰ پروکسی) نشان داد
- [ ] (اختیاری) تغییر connection string در `Admin.Api/appsettings.Development.json` به `.\SQLEXPRESS`
- [ ] ۲۶ آسیب‌پذیری وابستگی که GitHub روی شاخهٔ پیش‌فرض گزارش می‌دهد (Dependabot)

Last updated: 2026-10-17 13:10
