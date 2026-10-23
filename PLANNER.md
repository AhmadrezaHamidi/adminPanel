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
- رفع ترتیب ابطال کش مجوز نقش (2026-10-17): `RolePermissionsUpdater.ApplyAsync` دیگر نسخه را بالا نمی‌برد؛ Handlerهای `UpdateRolePermissions` و `UpdateAccessMatrix` بعد از `SaveChanges` `InvalidateSessionsAsync` را صدا می‌زنند (با `CancellationToken.None`). سه تست ترتیب/شکست ذخیره؛ همان رفع در `UpdatePermissionCommandHandler` (فقط وقتی فعال/غیرفعال عوض شود) و `SetRoleActiveCommandHandler` با ۴ تست ترتیب؛ Identity Application 83، Domain 39.

- تصمیم‌های بیزنس (2026-10-16): شعبهٔ دیجیتال فقط مشاهده (Q1/Q2/Q8)، حذف «تأیید شعبهٔ دیجیتال» از کاربر شعبه (Q9 — seed، mock، تست، و IdentityDev محلی)، داشبورد فقط شعبه (Q13)، بازگردانی فعلاً ساخته نمی‌شود؛ بعداً فقط ویرایش شرکت/پرسنل و تنظیمات طرح (Q16)

- تصمیم‌های بیزنس (2026-10-16، دوم): Q3 مدیر شرکت مشاهده + مدیریت پرسنل، Q4 کاربر شعبه تب پرسنل را نمی‌بیند، Q6 لغو فقط مدیر شرکت و ادمین، Q12 درخواست منابع انسانی برای مدیر شرکت هم دیده می‌شود، Q14 مرحلهٔ دیجیتال در اطلاعات پایه طرح، Q18 ۷ نقش نمونه اختیاری — همه با پیش‌فرض فعلی کد یکی است؛ در `Docs/AdminPanel-Matrix-Mapping.md` ثبت شد

- انتقال Identity به `identityservice/` با سولوشن خودش (`IdentityService.sln`)، مثل `facilityservice/`؛ کد و ProjectReferenceهای داخل Identity دست نخورد (فاصلهٔ نسبی `Admin.Api` ↔ `src` ↔ `Database` حفظ شد). اصلاح مسیر در `AdminPanel.sln`، `FacilityService.sln`، تست Facility (`PanelPermissionsTests` و csproj)، `tools/*.py`، `.claude/launch.json` و سندها؛ پوشه‌های خالی باقی‌مانده (`src/FacilityService.*`، `FacilityPanel.Api/`، `bin/`، `obj/`) پاک شد. تست: Identity 37 + 75، Facility 56 + 1 Skip، build ریشه 0 خطا (2026-10-16)
- دو میکروسرویس کاملاً جدا: `AdminPanel.sln` ریشه حذف شد؛ ارجاع `IdentityService.Domain` از `FacilityService.sln` و تست Facility برداشته شد (تست مقایسهٔ نوع کلیدها حذف شد؛ هم‌خوانی کلیدها همچنان با `Every_key_is_seeded_in_sql_05` روی اسکریپت ۰۵ Identity چک می‌شود)؛ پیدا کردن ریشهٔ ریپو در تست‌ها و `FacilityErDoc` با `facilityservice/FacilityService.sln`. تست: Identity 112، Facility 55 + 1 Skip (2026-10-16)

- Seed کامل برای اجرای محلی (2026-10-16): `FacilityPanel:SeedSampleData` در `appsettings.Development.json` روشن شد؛ `FacilityPanelSampleData.SeedShowcaseAsync` (فقط اجرای محلی، نه تست‌های قدیمی) پرسنل بتا، درخواست تأییدشده با مرحلهٔ پس از تأیید، ردشده توسط مدیر و اعتبارات، لغوشده و ۹ لاگ تغییرات را اضافه می‌کند ← ۱۴ پرسنل، ۸ درخواست؛ تست `SampleDataTests`. بررسی همهٔ GETهای دو سرویس با ۷ کاربر نمونه: 200/403/404 مطابق ماتریس و دامنهٔ شعبه/شرکت. Facility 56 + 1 Skip.
- تستر E2E API (2026-10-16): `tools/e2e/api_tester.py` (`--direct` بدون Vite) — ۷ کاربر، ماتریس همهٔ GETها و خروجی‌ها، و ۲۳ جریان نوشتنی (اطلاعات پایه، شرکت، میانگین و مستند، پرسنل، وام تا تأیید دیجیتال و مرحلهٔ پس از تأیید، کاربر، لغو و حذف شرکت، خروج) با snapshot و diff ردیف‌به‌ردیف SQLite و `IdentityDev`؛ گزارش در `tools/e2e/out/E2E-Report.md` ← ۳۵۹/۳۵۹. باگ پیدا و رفع شد: کد ملی پرسنل رقم کنترل نداشت (F-0.4.2) ← `Domain/Helpers/NationalCode.cs` در `PersonnelData.Normalize` (فرم، ویرایش، اکسل)؛ Seed و تست‌ها و `Fixtures/personnel.xls` با کد معتبر. Facility 56 + 1 Skip.
- سناریوهای E2E به تفکیک Actor (2026-10-16): پروژهٔ `e2e/AdminPanel.E2E` (xUnit، طراحی Screenplay: Actor/Ability/Task/Question + Value Object و Builderهای دامنه، `TracedTask` با snapshot/diff دیتابیس، گزارش Observer) — ۲۱ سناریو برای ادمین، شعبهٔ دیجیتال، کاربر شعبه، مدیر شرکت، منابع انسانی و سفر کامل وام ← ۲۱/۲۱، صفر 5xx؛ گزارش `e2e/out/E2E-Report.md`؛ راهنما `e2e/README.md`. اجرا: `dotnet test e2e/AdminPanel.E2E` (بدون سرویس‌ها Skip).
- مرور Business Storyها با سه گروه بک‌اند/فرانت/تست (2026-10-16): `Docs/Story-Gap-Report.md` — ۲ مورد خلاف تصمیم (Q12: شعبه درخواست‌های «در انتظار مدیر» را می‌بیند؛ Q16: بازگردانی فعال است)، ۱۲ کمبود بک، ۱۲ کمبود فرانت، ۱۲ Story با تست ضعیف/بدون تست.

- رفع دو مورد خلاف تصمیم (2026-10-17، نوشته شد، **تست .NET اجرا نشد** چون حافظه تمام شد): Q12 — `ViewableLoans`/`CanSeeStage` در `FacilityPanelHandlerBase`، استفاده در `SearchLoanRequests` و `GetLoanRequest` (درخواست مرحلهٔ مدیر فقط برای دارندهٔ `manager-approval.view` یا `loans.create`)؛ تست `Q12_branch_user_does_not_see_requests_still_waiting_for_the_company_manager`. Q16 — `RestoreEnabled = false` در `ChangeLogHandlerBase` (DTO و Handler)، دکمه از `ChangeLogPage.tsx` برداشته شد و mock رد می‌کند؛ تست‌های `DashboardAndBasicInfoTests`/`PersonnelStoryTests` و `admin.stories.test.tsx` عوض شد. فرانت: typecheck و ۶۵ تست سبز.

- مستندسازی ریشهٔ پروژه (2026-10-17، Technical Writer): `README.md` ریشه با ساختار فعلی هم‌خوان شد — مسیرهای تو‌در‌توی اشتباه `facilityservice/facilityservice/...` اصلاح، `e2e/` و `.claude/launch.json` به درخت اضافه، بخش «اجرای محلی» (پورت‌ها، دستورها، Seed، ورود سریع، `/guide`) و جدول «سندها» اضافه، شمارش تست فرانت 59←65 و دستور `e2e` و `tools/e2e/api_tester.py` اضافه شد. PDFها هم بازسازی شدند (26 فایل در `pdf/`؛ `guide.html` هر دو سرویس بدون تغییر).

- تأیید Q12/Q16 (2026-10-17): تست Facility سبز (60 پاس + 1 Skip)، فرانت 65 تست سبز.

- سناریوهای ورود (2026-10-17، Minimal Change Engineer): `e2e/AdminPanel.E2E/Scenarios/LoginScenarios.cs` — ۱۱ سناریو (ورود هر ۷ کاربر نمونه با تطبیق Me ↔ `PanelUser.PermissionVersion`/`LastLoginAt`/لاگ امنیتی/کاتالوگ `Permission` و خروج؛ رمز غلط، کپچای غلط با `Reason=captcha`، کپچای یک‌بارمصرف، بدون نشست). Build سبز؛ **روی سرویس زنده اجرا نشد** (سرویس‌ها بالا نبودند ← ۱۱ Skip).
- سناریوهای منفی E2E برای Q12/Q16 (2026-10-17): `e2e/AdminPanel.E2E/Scenarios/BusinessDecisionNegativeScenarios.cs` + Task `RestoreChange` در `Tasks/ChangeLogTasks.cs`. Q12: درخواست «در انتظار مدیر» و «ردشده توسط مدیر» در فهرست و جزئیات برای کاربر شعبه (هر دو شعبه) دیده نشود، برای مدیر و ادمین دیده شود، و بعد از تأیید مدیر برای شعبه دیده شود. Q16: `canRestore` در هیچ ردیف true نباشد، Restore ادمین رد شود (نه 5xx، بدون تغییر داده)، Restore کاربر شعبه 403.
  اجرا روی سرویس زنده (10:10): **Q16 پاس**؛ دو سناریوی Q12 در Given با 500 شکستند: `table LoanBatches has no column named IdempotencyHash` — مهاجرت `AddLoanBatchIdempotency` روی `facility-panel.db` اعمال نشده، چون Facility روی SQLite فقط `EnsureCreated` می‌زند (ستون تازه به DB موجود اضافه نمی‌شود). ← بعد از پشتیبان، `facility-panel.db` را پاک کن و Facility را دوباره اجرا کن، سپس Q12 را دوباره اجرا کن.
  رفع flake تاریخ در `RequestLoan` (`Tasks/LoanTasks.cs`): `baseDate` دیگر «امروز» نیست؛ آخرین روز تا یک ماه گذشته با همان روز شمسیِ «روز مجاز انتقال اعتبار» (`banner.allowedDayOfMonth`) — قبلاً همهٔ سناریوهای وام فقط روز ۲۴ هر ماه شمسی سبز می‌شدند (۲۱/۲۱ دیروز اتفاقی روز ۲۴ بود).
  ⚠ زیر فشار حافظه (~۳۰۰MB آزاد) Facility گاهی 503 «سرویس احراز هویت در دسترس نیست» می‌دهد: Timeout پنج‌ثانیه‌ای `IdentityAuthorizationClient`.

- بهبود فرم‌ها و حالت خالی/اسکلت فرانت (2026-10-17، Frontend Lead، **commit نشده**): در `components/ui.tsx` سه چیز اضافه شد: `TableState` (ردیف‌های اسکلت هنگام بارگذاری + حالت خالی با آیکون و راهنما در همهٔ جدول‌ها: شرکت‌ها، پرسنل، صف‌های تأیید، درخواست‌های وام، انتخاب پرسنل وام، گزارش تغییرات)، `SubmitButton` (چرخنده + `aria-busy` بدون تغییر متن) و `Field` با `required` (ستاره با CSS) و `error`. نوار `.form-actions` در همهٔ فرم/مودال‌ها، طرح‌ها به‌صورت کارت قابل انتخاب، اسکلت برای میانگین موجودی؛ `DESIGN.md` به‌روز شد. typecheck سبز. تست فرانت (mock فقط داخل تست‌ها): اجرای کامل با تایم‌اوت ۱۲۰ثانیه ← ۵۹ پاس و ۲ شکست از ۶۱؛ یک شکست خرابی Worker به‌خاطر حافظه (`MEM_COMMIT failed`، یک فایل تست اجرا نشد) و دیگری تست «ورود از آدرسی که در منوی کاربر نیست… اولین تب» (`acceptance.test.tsx:39`) که روی HEAD بدون این تغییرها هم شکست می‌خورد (با `git archive HEAD` در پوشهٔ موقت امتحان شد) ← از قبل بوده. **اجرای کامل ۶۵ تست دوباره لازم است** وقتی حافظه آزاد شد. پنل روی API واقعی (Vite حالت `real` روی ۵۱۷۳، Identity ۵۰۷۹، Facility ۵۰۸۹) باز شد و صفحهٔ اطلاعات پایه با دادهٔ واقعی رندر شد؛ اما پنل مرورگر مخفی بود (نشست در پنجره‌ای باز نبود) ← صفحهٔ شرکت‌ها/فرم‌ها، اسکرین‌شات، کنسول و نمای موبایل **بررسی بصری نشد**. نکته: برای کار روزمره `npm run dev:real` استفاده شود، نه `npm run dev` (mock).
  اسموک مرورگر روی پشتهٔ واقعی (2026-10-18، `playwright test -c playwright.real.config.ts e2e/tabs.spec.ts` با Chrome سیستم، `CHROMIUM_PATH`): همهٔ تب‌های ۷ کاربر ← admin/branch/branch2/manager/manager3 پاس؛ hr.alfa بار اول به‌خاطر کندی ورود شکست و بار دوم پاس. **digital در ۳ اجرا شکست خورد:** درخواست `POST /Authentication/Login` از مرورگر ~۲۰ ثانیه معلق می‌ماند (لاگ Identity: ۴۹۹ بعد از ۱۷٫۸ و ۲۱٫۷ ثانیه) و تست بعد از ۵ ثانیه رد می‌شود؛ همان ورود مستقیم به API ~۲۰۰ms و از طریق پروکسی Vite ~۵۰۰ms–۱s است، پس علت (کپچا/StrictMode دوبار `Generate`؟ کندی مرورگر زیر فشار حافظه؟) پیدا نشد؛ باید با ورود دستی در مرورگر دیده شود. این اسموک فقط ورود و باز شدن تب‌ها و نبود `role=alert` را می‌سنجد، نه فرم‌ها/حالت خالی جدید را.
- Domain Event در Facility، بخش وام (2026-10-23): `IDomainEvent`/`AggregateRoot` در Domain، رویدادهای `Domain/Events/Loans`، Dispatcher در `FacilityPanelDbContext.SaveChangesAsync` (پیش از ذخیره، همان تراکنش)، گزارش تغییرات وام از روی رویداد (`Handler/ChangeLogs/EventHandlers`) به‌جای `Log(...)` دستی؛ ۶ فراخوانی دستی حذف شد، متن/JSON ChangeLog یکسان. تست: Facility 80 سبز + 5 تست جدید (`LoanDomainEventTests`)، 1 Skip، 1 شکست قدیمی `Entity_document_matches_ef_model` (در HEAD هم شکست می‌خورد: ER سند 161 فیلد، مدل 159). طراحی: `Docs/Domain-Events-Design.md`
- طراحی DDD و Domain Eventها (فقط سند — 2026-10-22): `Docs/Domain-Events-Design.md`؛ ۴ تصمیم (Gateway/Broker/...) در §۸ سند
- Domain Event برای Companies، Employees و BasicInfo (2026-10-23): ۱۶ فراخوانی دستی `Log(...)` حذف و ChangeLog از رویداد ساخته می‌شود؛ ۶ تست `ChangeLogEventParityTests`؛ تست Facility: 86 سبز، 1 Skip، 1 شکست قدیمی ER (در HEAD هم هست). فقط `Log` در `RestoreChange` مانده (کد Unreachable، Q16)

## Next task
صف و سوییچ «تأیید شعبهٔ دیجیتال» در فرانت (Q14؛ `Docs/Story-Gap-Report.md` بخش ۳ و ۶)، سپس Idempotency-Key برای ثبت درخواست وام.

## Backlog (کارهای مانده)

### بک‌اند — ساختار (همان دست‌خط identityservice)
- [ ] **Repository واقعی:** `IRepositories` در Domain و `Repositories/<Context>` در Infrastructure برای Facility؛ الان Handlerها مستقیم از `IFacilityPanelDbContext` می‌خوانند (دلیل در `Docs/Architecture.md` بخش ۶)
- [ ] بازچینی Identity: `Contracts/Admin/{CommandResponses,ReadModels}`، `IoC`، `Handler/<Context>/Commands|Queries/<Name>/` (الان `Handler/Admin` و قراردادها داخل Application)
- [ ] پروژهٔ `Services` (اگر سرویس بیرونی مشترک لازم شد)؛ نام stub `FacilityPanel.Api.Attribute` را با کد واقعی هماهنگ کن
- [ ] Worker صف Outbox (Identity)
- [ ] **Domain Event — ادامه** (`Docs/Domain-Events-Design.md`): Outbox/Inbox در Facility، ابطال نشست Redis از Outbox، Gateway. ⚠ تصمیم کاربر دربارهٔ Gateway (YARP و/یا Ocelot) و Broker (پیام ۲۳ اکتبر ضد و نقیض بود: «بدون Broker» در پیام قطع‌شده، «با Broker» در پیام بعدی) هنوز روشن نیست
- [ ] اعمال پچ `IdentityMerge/` روی ریپوی واقعی identityservice و اجرای اسکریپت‌های `identityservice/Database/02..07` روی دیتابیس واقعی

### امنیت (یافته‌های بازبینی 2026-10-16)
- [ ] Stub محلی `OmidBank.Common` (`identityservice/Stubs/Stubs.cs`) رمز را برگشت‌پذیر ذخیره می‌کند (`"H:" + password`)؛ در IdentityDev رمز کاربران خوانا است. فقط توسعه — پکیج واقعی Nexus هش می‌کند؛ اگر دیتابیس توسعه جایی به اشتراک گذاشته می‌شود، stub را PBKDF2 کن (یافتهٔ E2E 2026-10-16)
- [ ] **CSRF:** کوکی روی HTTPS با `SameSite=None` و Endpointهای `[FromForm]` در Facility (تصمیم وام، حذف پرسنل، لغو قرارداد) بدون Antiforgery ← فرم بین‌سایتی بدون preflight اجرا می‌شود. Antiforgery یا هدر سفارشی اجباری اضافه کن.
- [ ] قفل ورود فقط با نام کاربری ← هر کسی با ۵ تلاش (با کپچای درست) می‌تواند حساب دیگری را یک ساعت قفل کند.

- [ ] **همزمانی:** `LastAdminGuard` write-skew (دو ادمین هم‌زمان همدیگر را غیرفعال کنند ← صفر ادمین)؛ کپچا و `RedisLoginAttemptLimiter` اتمیک نیستند (GETDEL / INCR+EXPIRE)؛ `DbUpdateConcurrencyException`/ایندکس یکتا هنوز ۵۰۰ می‌شود نه ۴۰۹؛ `ChangeOwnPassword` علامت revoked را بازنویسی می‌کند

### بک‌اند — کارایی و داده
- [ ] **FluentValidation (جدید، S/M برای هر سرویس):** الان هیچ `AbstractValidator` در ریپو نیست و اعتبارسنجی با Attribute (`[Required]`/`[MaxLength]` در Contracts) و چک‌های داخل Handler پراکنده است. معیار پذیرش: (۱) پکیج FluentValidation در `FacilityService.Application` و `IdentityService.Application` با نسخهٔ ثابت از Nexus/NuGet؛ (۲) برای هر Command/Query یک `<Name>Validator` کنار خودش در پوشهٔ همان Handler؛ (۳) Pipeline Behavior در Mediator که قبل از Handler اجرا شود و خطا را همان قالب فعلی ۴۰۰ (camelCase، بدون ۵۰۰) برگرداند؛ (۴) ثبت خودکار Validatorها در `IoC` هر سرویس؛ (۵) قواعد موجود (کد ملی با رقم کنترل `NationalCode`، قواعد فایل `FileRules`، سقف طول‌ها) بدون تغییر رفتار منتقل شوند و Attributeهای تکراری حذف شوند؛ (۶) تست واحد برای هر Validator + تست Pipeline؛ تست‌های فعلی (Identity 112، Facility 60+1 Skip، E2E) سبز بمانند؛ (۷) `Docs/Architecture.md` و PLANNER به‌روز شود. شروع پیشنهادی از Facility (Commands: `CreateLoanRequests`، `UpdatePersonnel`، `UpdateCompany`، `UpdateBasicInfo`) سپس Identity. ایجنت پیشنهادی: Backend Architect (+ Minimal Change Engineer برای کنترل دامنهٔ diff)
- [ ] **Idempotency-Key** برای ثبت درخواست وام (Next task، بعد از صف دیجیتال): دو ارسال با یک کلید یک درخواست بسازند، پاسخ دوم همان نتیجه، کلید منقضی شود، تست Handler و E2E
- [ ] اجرای سناریوهای منفی E2E مربوط به Q12/Q16 با Facility روشن و کد جدید (۳ سناریو Skip ماند) و ثبت نتیجه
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
- [ ] لغو درخواست وام `Description` اصلی درخواست را با «دلیل — توضیح» جایگزین می‌کند (متن اولیه فقط در History نمی‌ماند، از خود درخواست پاک می‌شود) — عمدی است یا فیلد جدا؟

### فرانت
- [ ] **(Next task) صف و تصمیم «تأیید شعبهٔ دیجیتال» در UI نیست** (ادغام‌شده با ردیف تکراری بخش تصمیم‌های بیزنس؛ اگر مرحله روشن شود درخواست‌ها در PendingDigital می‌مانند): بک‌اند `GET DigitalApprovals` و `POST DigitalApprovals/Decisions` (multipart) دارد ولی `HttpPanelApi`/صفحه‌ها هیچ‌کدام را صدا نمی‌زنند؛ کاربر دیجیتال از پنل نمی‌تواند مرحلهٔ خودش را انجام دهد (یافتهٔ E2E 2026-10-16)
- [ ] کنترل صفحه‌بندی در UI (الان سقف ۱۰۰ ردیف)
- [ ] بازطراحی عمیق صفحه‌های فرم‌محور — گام اول انجام شد (نشانگر الزامی، نوار دکمه، اسکلت/حالت خالی جدول‌ها)؛ مانده: اعتبارسنجی سمت کاربر کنار هر فیلد با `Field error`، گروه‌بندی بخش‌ها در فرم ثبت شرکت، فرم‌های صفحهٔ کاربران
- [ ] تست `acceptance.test.tsx:39` (ریدایرکت به اولین تب، کلاس `active`) روی HEAD هم شکست می‌خورد؛ احتمالاً مسابقهٔ زمانی (`getByRole` هم‌زمان بعد از ریدایرکت) ← `findByRole`/`waitFor`
- [ ] صفحهٔ ساخت/ویرایش نقش و گروه‌بندی ماتریس نقش
- [ ] اجرای E2E پلی‌رایت روی UI جدید (اجرا نشده)؛ بررسی روی گوشی واقعی
- [ ] تست نوشتن (ثبت شرکت، تأیید وام، معرفی پرسنل) با ۴ نقش غیرادمین از UI

### عملیاتی
- [ ] **Dependabot (یک اپیک):** ۵ PR پیشنهادی (#3 #4 #5 #6 #8: vite، react-router، vitest…) را بررسی و با تست فرانت و .NET ادغام کن؛ هدف: ۲۶ آسیب‌پذیری وابستگی که GitHub روی شاخهٔ پیش‌فرض گزارش می‌دهد صفر یا توجیه‌شده شود
- [ ] بعد از هر تغییر در md ها: `python3 tools/build-pdfs.py` (PDFها دستی به‌روز نمی‌شوند)
- [ ] پاک‌کردن کاربر آزمایشی `uitest` از `IdentityDev`
- [ ] دادهٔ آزمایشی E2E (کاربران `e2e*` غیرفعال، شرکت‌های «شرکت تست …» حذف‌شده، پرسنل/وام «پرسنل تست …») در IdentityDev و `facility-panel.db`؛ نسخهٔ پشتیبان قبل از تست: `IdentityDev-before-e2e-20261016.bak` (پوشهٔ Backup خود SQL Server)
- [ ] ⚠ حافظهٔ commit سیستم نزدیک سقف (۲٫۳ از ۲۵٫۸ گیگ آزاد، ۲۸ پروسهٔ node) ← Facility و Vite وسط کار crash کردند و UI «خطای سرور» (۵۰۰ پروکسی) نشان داد
- [ ] (اختیاری) تغییر connection string در `Admin.Api/appsettings.Development.json` به `.\SQLEXPRESS`

Last updated: 2026-10-23 12:00
