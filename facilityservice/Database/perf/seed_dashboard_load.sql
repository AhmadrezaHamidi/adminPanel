/* =====================================================================
   دادهٔ حجیم برای تست کارایی داشبورد Facility (فقط توسعه/تست — روی دیتابیس واقعی اجرا نکن)

   پیش‌نیاز: دیتابیس خالی با اسکیمای panel، یعنی بعد از اجرای facility_panel_migrations.sql
   (طرح نگین میثاق و ۳۰ طرح آن در همان Migration ساخته می‌شود).

   اجرا (sqlcmd با -I برای QUOTED_IDENTIFIER):
     sqlcmd -S .\SQLEXPRESS -E -C -Q "CREATE DATABASE FacilityPerf"
     sqlcmd -S .\SQLEXPRESS -E -C -I -d FacilityPerf -i facilityservice\Database\facility_panel_migrations.sql
     sqlcmd -S .\SQLEXPRESS -E -C -I -d FacilityPerf -i facilityservice\Database\perf\seed_dashboard_load.sql

   همهٔ ردیف‌های این اسکریپت با AgreementNumber = 'PERF-…' علامت می‌خورند؛ برای پاک‌کردن @Cleanup = 1 بگذار.
   اجرای دوباره‌ی seed وقتی دادهٔ PERF هست، چیزی اضافه نمی‌کند.
   ===================================================================== */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Cleanup            bit = 0;     -- 1 = فقط دادهٔ PERF را پاک کن
DECLARE @Companies          int = 300;   -- تعداد شرکت
DECLARE @PersonnelPerCompany int = 60;   -- پرسنل هر شرکت
DECLARE @LoansPerCompany    int = 400;   -- درخواست وام هر شرکت (۳۰۰ × ۴۰۰ = ۱۲۰٬۰۰۰)
DECLARE @Branches           int = 10;    -- شعبه‌ها: 150000 … 150009
DECLARE @Today              datetime2 = '2026-10-12T06:00:00';   -- «امروز» تست‌های Facility

IF SCHEMA_ID(N'panel') IS NULL OR OBJECT_ID(N'panel.LoanRequests') IS NULL
    THROW 50001, N'اول facility_panel_migrations.sql را روی این دیتابیس اجرا کن.', 1;

/* ---------------- پاک‌سازی ---------------- */
IF @Cleanup = 1
BEGIN
    BEGIN TRAN;
    DELETE lr FROM panel.LoanRequests lr JOIN panel.Companies c ON c.Id = lr.CompanyId WHERE c.AgreementNumber LIKE N'PERF-%';
    DELETE lb FROM panel.LoanBatches  lb JOIN panel.Companies c ON c.Id = lb.CompanyId WHERE c.AgreementNumber LIKE N'PERF-%';
    DELETE p  FROM panel.Personnel    p  JOIN panel.Companies c ON c.Id = p.CompanyId  WHERE c.AgreementNumber LIKE N'PERF-%';
    DELETE FROM panel.Companies WHERE AgreementNumber LIKE N'PERF-%';   -- MonthlyBalances و CompanyPlans با CASCADE
    COMMIT;
    PRINT N'دادهٔ PERF پاک شد.';
    RETURN;
END;

IF EXISTS (SELECT 1 FROM panel.Companies WHERE AgreementNumber LIKE N'PERF-%')
BEGIN
    PRINT N'دادهٔ PERF از قبل هست؛ seed انجام نشد (برای ساخت دوباره @Cleanup = 1 را اجرا کن).';
    RETURN;
END;

DECLARE @Scheme int = (SELECT TOP (1) Id FROM panel.Schemes ORDER BY Id);
IF @Scheme IS NULL THROW 50002, N'طرح (panel.Schemes) خالی است؛ Migration کامل اجرا نشده.', 1;

DECLARE @Registrar nvarchar(400) =
    N'{"panelUserId":1,"userName":"perf","userCode":null,"branchName":null,"branchCode":null}';

/* ردیف‌شمار ۱..N برای تولید دادهٔ مجموعه‌ای (بدون حلقه) */
IF OBJECT_ID('tempdb..#N') IS NOT NULL DROP TABLE #N;
SELECT TOP (CASE WHEN @LoansPerCompany > @PersonnelPerCompany THEN @LoansPerCompany ELSE @PersonnelPerCompany END)
       ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i
INTO #N
FROM sys.all_objects a CROSS JOIN sys.all_objects b;

IF OBJECT_ID('tempdb..#C') IS NOT NULL DROP TABLE #C;
SELECT TOP (@Companies) i AS n INTO #C FROM #N ORDER BY i;   -- اگر @Companies > حجم #N بود، #N را بزرگ‌تر کن

BEGIN TRAN;

/* ---------------- شرکت‌ها ----------------
   ContractDate در فروردین ۱۴۰۵ (2026-03-21 تا 2026-04-19) تا ماه‌های میانگین ۱۴۰۵/۰۱.. در ContractMonths بیفتند.
   هر ۲۵ام لغو (Status=2) و هر ۴۰ام حذف‌شده (Status=4) تا بخش «شرکت‌های حذف‌شده» هم داده داشته باشد. */
INSERT INTO panel.Companies
    (SchemeId, Name, NationalId, AgreementNumber, AccountNumber, ContractDate, AccountOpeningDate, SalaryFromSepah,
     BranchCode, Status, Registrar, CreatedAt, AgreementFileId, DeletedAt, DeleteDescription, BalancesVersion, Version)
SELECT @Scheme,
       N'شرکت تست ' + CAST(n AS nvarchar(10)),
       '9' + RIGHT('0000000000' + CAST(n AS varchar(10)), 10),
       N'PERF-' + CAST(n AS nvarchar(10)),
       '1' + RIGHT('00000000000' + CAST(n AS varchar(11)), 11),
       DATEADD(day, n % 30, '2026-03-21'),
       DATEADD(day, n % 30, '2026-03-21'),
       CASE WHEN n % 2 = 0 THEN 1 ELSE 0 END,
       '15000' + CAST(n % @Branches AS varchar(2)),
       CASE WHEN n % 40 = 0 THEN 4 WHEN n % 25 = 0 THEN 2 ELSE 1 END,
       @Registrar, @Today, NULL,
       CASE WHEN n % 40 = 0 THEN @Today END,
       CASE WHEN n % 40 = 0 THEN N'حذف برای تست کارایی' END,
       1, 1
FROM #C;

IF OBJECT_ID('tempdb..#Co') IS NOT NULL DROP TABLE #Co;
SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS n, BranchCode
INTO #Co FROM panel.Companies WHERE AgreementNumber LIKE N'PERF-%';

/* ---------------- طرح‌های هر شرکت (۲ طرح) ---------------- */
IF OBJECT_ID('tempdb..#Pl') IS NOT NULL DROP TABLE #Pl;
SELECT Id, ROW_NUMBER() OVER (ORDER BY Id) AS rn, COUNT(*) OVER () AS cnt
INTO #Pl FROM panel.SchemePlans WHERE SchemeId = @Scheme AND IsActive = 1;

INSERT INTO panel.CompanyPlans (CompanyId, PlanId)
SELECT c.Id, p.Id
FROM #Co c JOIN #Pl p ON p.rn IN ((c.n % p.cnt) + 1, ((c.n + 7) % p.cnt) + 1)
GROUP BY c.Id, p.Id;

/* ---------------- میانگین موجودی ماهانه (۱۴۰۵/۰۱ تا ۱۴۰۵/۰۶) ---------------- */
INSERT INTO panel.MonthlyBalances (CompanyId, Month, Amount, EditedBy, EditedAt)
SELECT c.Id, m.k, 50000000 + (ABS(CHECKSUM(c.Id, m.k)) % 950) * 100000000, @Registrar, @Today
FROM #Co c CROSS JOIN (VALUES ('1405/01'),('1405/02'),('1405/03'),('1405/04'),('1405/05'),('1405/06')) m(k);

/* ---------------- پرسنل ---------------- */
INSERT INTO panel.Personnel
    (CompanyId, Priority, FullName, NationalCode, Mobile, PersonnelCode, HireDate, Status, RejectReason,
     CreatedAt, DecidedAt, Registrar, ImportBatchId, DeleteDescription, DeleteFileId, Version)
SELECT c.Id, t.i,
       N'پرسنل ' + CAST(c.n AS nvarchar(10)) + N'-' + CAST(t.i AS nvarchar(10)),
       RIGHT('0000000000' + CAST(c.n * 1000 + t.i AS varchar(10)), 10),
       '0912' + RIGHT('0000000' + CAST(c.n * 1000 + t.i AS varchar(7)), 7),
       'P' + CAST(c.n AS varchar(6)) + '-' + CAST(t.i AS varchar(6)),
       DATEADD(day, -(t.i * 11), '2026-01-01'),
       CASE WHEN t.i % 10 = 0 THEN 1 ELSE 2 END,
       NULL, @Today, CASE WHEN t.i % 10 = 0 THEN NULL ELSE @Today END, @Registrar, NULL, NULL, NULL, 1
FROM #Co c JOIN #N t ON t.i <= @PersonnelPerCompany;

IF OBJECT_ID('tempdb..#Pe') IS NOT NULL DROP TABLE #Pe;
SELECT p.Id, p.CompanyId, ROW_NUMBER() OVER (PARTITION BY p.CompanyId ORDER BY p.Id) AS rn
INTO #Pe FROM panel.Personnel p JOIN #Co c ON c.Id = p.CompanyId;

/* ---------------- یک دستهٔ وام برای هر شرکت (FK درخواست‌ها) ---------------- */
INSERT INTO panel.LoanBatches (CompanyId, PlanId, Mode, BaseDate, Description, Registrar, CreatedAt, BranchCode)
SELECT c.Id, (SELECT TOP (1) PlanId FROM panel.CompanyPlans WHERE CompanyId = c.Id ORDER BY PlanId),
       1, CAST(@Today AS date), N'دسته برای تست کارایی', @Registrar, @Today, c.BranchCode
FROM #Co c;

/* ---------------- درخواست‌های وام ----------------
   توزیع وضعیت: تأییدشده ۳۰٪، منتظر مدیر ۱۵٪، منتظر اعتبارات ۱۵٪، رد مدیر ۸٪، رد اعتبارات ۷٪،
   منتظر دیجیتال ۵٪، رد دیجیتال ۵٪، لغوشده ۱۵٪. تاریخ ثبت: ۱۸۰ روز اخیر. */
INSERT INTO panel.LoanRequests
    (BatchId, CompanyId, BranchCode, PersonnelId, PlanId, Amount, PaymentOrder, CreatedAt, DecidedAt, Status, PostStage,
     Description, Registrar, Version)
SELECT b.Id, c.Id, c.BranchCode, pe.Id,
       (SELECT TOP (1) PlanId FROM panel.CompanyPlans WHERE CompanyId = c.Id ORDER BY PlanId
              OFFSET (t.i % 2) ROWS FETCH NEXT 1 ROWS ONLY),
       10000000 + (ABS(CHECKSUM(NEWID())) % 400) * 10000000,
       t.i,
       d.CreatedAt, NULL, s.Status, NULL, NULL, @Registrar, 1
FROM #Co c
JOIN #N t ON t.i <= @LoansPerCompany
JOIN panel.LoanBatches b ON b.CompanyId = c.Id
JOIN #Pe pe ON pe.CompanyId = c.Id AND pe.rn = ((t.i - 1) % @PersonnelPerCompany) + 1
CROSS APPLY (SELECT ABS(CHECKSUM(NEWID())) % 100 AS r) x
CROSS APPLY (SELECT CASE WHEN x.r < 30 THEN 7 WHEN x.r < 45 THEN 1 WHEN x.r < 60 THEN 3 WHEN x.r < 68 THEN 2
                         WHEN x.r < 75 THEN 4 WHEN x.r < 80 THEN 5 WHEN x.r < 85 THEN 6 ELSE 8 END AS Status) s
CROSS APPLY (SELECT DATEADD(minute, -(ABS(CHECKSUM(NEWID())) % (180 * 1440)), @Today) AS CreatedAt) d;

UPDATE panel.LoanRequests SET DecidedAt = DATEADD(hour, 6, CreatedAt)
WHERE Status IN (2, 4, 6, 7, 8) AND Id IN (SELECT lr.Id FROM panel.LoanRequests lr JOIN #Co c ON c.Id = lr.CompanyId);

COMMIT;

SELECT N'شرکت' AS [جدول], COUNT(*) AS [تعداد] FROM panel.Companies WHERE AgreementNumber LIKE N'PERF-%'
UNION ALL SELECT N'پرسنل', COUNT(*) FROM panel.Personnel p JOIN panel.Companies c ON c.Id = p.CompanyId WHERE c.AgreementNumber LIKE N'PERF-%'
UNION ALL SELECT N'درخواست وام', COUNT(*) FROM panel.LoanRequests l JOIN panel.Companies c ON c.Id = l.CompanyId WHERE c.AgreementNumber LIKE N'PERF-%';

/* =====================================================================
   Queryهای تجمیعی داشبورد (همان‌هایی که EF از GroupBy تولید می‌کند)
   با   SET STATISTICS IO, TIME ON   و Actual Execution Plan اجرا کن.
   ===================================================================== */
-- DECLARE @Branch varchar(50) = '150003';   -- فیلتر دامنهٔ شعبه؛ خالی = ادمین (همه)
-- SET STATISTICS IO, TIME ON;
--
-- -- Q1) (شرکت، وضعیت) ← همهٔ KPIها و آمار شرکت‌های حذف‌شده
-- SELECT l.CompanyId, l.Status, COUNT(*) AS Cnt, SUM(l.Amount) AS Amt
-- FROM panel.LoanRequests l
-- WHERE l.Status <> 8 AND l.CompanyId IN (SELECT c.Id FROM panel.Companies c WHERE (@Branch IS NULL OR c.BranchCode = @Branch))
-- GROUP BY l.CompanyId, l.Status;
--
-- -- Q2) سهم هر طرح
-- SELECT l.PlanId, COUNT(*) AS Cnt, MIN(l.Id) AS FirstId
-- FROM panel.LoanRequests l
-- WHERE l.Status <> 8 AND l.CompanyId IN (SELECT c.Id FROM panel.Companies c WHERE (@Branch IS NULL OR c.BranchCode = @Branch))
-- GROUP BY l.PlanId ORDER BY COUNT(*) DESC, MIN(l.Id);
--
-- -- Q3) تخصیص به‌ازای (شرکت، روز) ← ماه شمسی در برنامه ساخته می‌شود
-- SELECT l.CompanyId, CAST(l.CreatedAt AS date) AS Day, COUNT(*) AS Cnt, SUM(l.Amount) AS Amt
-- FROM panel.LoanRequests l
-- WHERE l.Status NOT IN (2, 4, 6, 8) AND l.CompanyId IN (SELECT c.Id FROM panel.Companies c WHERE (@Branch IS NULL OR c.BranchCode = @Branch))
-- GROUP BY l.CompanyId, CAST(l.CreatedAt AS date);
--
-- -- مقایسه: روش قبلی (همهٔ ردیف‌ها به حافظه) ← تعداد ردیف و حجم تقریبی بایت
-- SELECT COUNT(*) AS Rows_, SUM(DATALENGTH(Description) + DATALENGTH(Registrar) + 120) / 1048576.0 AS ApproxMB
-- FROM panel.LoanRequests WHERE Status <> 8;
--
-- -- آزمایش اختیاری ایندکس پوششی (بعد از اندازه‌گیری، قبل/بعد را مقایسه کن؛ در Migration نیست):
-- -- CREATE INDEX IX_LoanRequests_Company_Status_Cover ON panel.LoanRequests (CompanyId, Status) INCLUDE (PlanId, Amount, CreatedAt);
-- -- DROP INDEX IX_LoanRequests_Company_Status_Cover ON panel.LoanRequests;
