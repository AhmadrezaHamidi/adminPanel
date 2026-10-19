/* =====================================================================
   08 — کاربران تست پنل (فقط دیتابیس توسعه/تست، نه عملیاتی)
   ---------------------------------------------------------------------
   پیش‌نیاز: 01b تا 05 روی Identity، و facilityservice/Database/02_test_data.sql روی Facility
   idempotent: کاربری که هست دوباره ساخته نمی‌شود؛ فقط نقشش اضافه می‌شود.

   هفت کاربر، یکی برای هر نقش و دامنهٔ سند (همان کاربران تست‌های خودکار و فرانت):
     test.admin      ادمین             سراسری
     test.digital    شعبهٔ دیجیتال     سراسری
     test.branch     کاربر شعبه        شعبهٔ 150002  (شرکت آلفا و بتا)
     test.branch2    کاربر شعبه        شعبهٔ 150003  (شرکت گاما)
     test.manager    مدیر شرکت         شرکت آلفا
     test.hr         منابع انسانی      شرکت آلفا
     test.manager3   مدیر شرکت         شرکت گاما

   دامنه روی خود کاربر است: کاربر شعبه ← BranchCode، مدیر/منابع انسانی ← CompanyId.

   ⚠ قبل از اجرا سه مقدار را تنظیم کنید:
     @TemplateUserName  یک کاربر پنل موجود که رمزش را می‌دانید. هش رمزش برای همهٔ کاربران تست کپی می‌شود،
                        پس رمز همهٔ کاربران تست همان رمز اوست (الگوریتم هش در OmidBank.Common است و اینجا ساخته نمی‌شود).
     @AlfaCompanyId / @GammaCompanyId  شناسهٔ شرکت‌ها؛ خروجی 02_test_data.sql همین را چاپ می‌کند.
   ===================================================================== */

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @TemplateUserName NVARCHAR(50) = N'admin';   -- ⚠
DECLARE @AlfaCompanyId    VARCHAR(50)  = '1';        -- ⚠ شرکت آلفا در Facility
DECLARE @GammaCompanyId   VARCHAR(50)  = '3';        -- ⚠ شرکت گاما در Facility

IF COL_LENGTH('dbo.PanelUser', 'CompanyId') IS NULL OR OBJECT_ID('dbo.PanelUserMenu') IS NULL
    THROW 50801, N'اول 01b تا 03 را اجرا کنید.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.PanelMenu WHERE PermissionKey LIKE 'facility.%' AND IsInternalMenu = 1)
    THROW 50802, N'اول 04 و 05 را اجرا کنید.', 1;

DECLARE @hash VARCHAR(100) = (SELECT PasswordHash FROM dbo.PanelUser WHERE UserName = @TemplateUserName);
IF @hash IS NULL
    THROW 50803, N'کاربر @TemplateUserName پیدا نشد؛ نام یک کاربر پنل موجود را بگذارید.', 1;

BEGIN TRAN;

DECLARE @now DATETIME = GETDATE();

DECLARE @users TABLE (UserName NVARCHAR(50) PRIMARY KEY, FullName NVARCHAR(60), UserCode VARCHAR(20), BranchCode NVARCHAR(50),
                      BranchName NVARCHAR(100), Mobile VARCHAR(11), RoleTitle VARCHAR(100), CompanyId VARCHAR(50));
INSERT @users VALUES
 (N'test.admin',    N'مدیر سامانه',          'T001', N'150000', N'ستاد مرکزی',       '09990000001', 'admin',           NULL),
 (N'test.digital',  N'کارشناس شعبه دیجیتال', 'T002', N'150001', N'شعبه دیجیتال',     '09990000002', 'digital_branch',  NULL),
 (N'test.branch',   N'کارشناس شعبه بازار',   'T399', N'150002', N'شعبه بازار تهران', '09990000003', 'branch_user',     NULL),
 (N'test.branch2',  N'کارشناس شعبه ونک',     'T402', N'150003', N'شعبه ونک',         '09990000004', 'branch_user',     NULL),
 (N'test.manager',  N'مدیر شرکت آلفا',       'T501', N'150002', N'شعبه بازار تهران', '09990000005', 'company_manager', @AlfaCompanyId),
 (N'test.hr',       N'منابع انسانی آلفا',    'T502', N'150002', N'شعبه بازار تهران', '09990000006', 'company_hr',      @AlfaCompanyId),
 (N'test.manager3', N'مدیر شرکت گاما',       'T503', N'150003', N'شعبه ونک',         '09990000007', 'company_manager', @GammaCompanyId);

IF EXISTS (SELECT 1 FROM @users u WHERE NOT EXISTS (SELECT 1 FROM dbo.Role r WHERE r.Title = u.RoleTitle AND r.IsSystem = 1))
    THROW 50804, N'یکی از ۵ نقش سیستمی نیست؛ 04_seed_permissions.sql را اجرا کنید.', 1;

/* ── ۱) Person + PanelUser (PanelUser.PersonId الزامی و یکتاست؛ موبایل Person یکتاست) ── */
DECLARE @name NVARCHAR(50), @personId INT;
DECLARE u CURSOR LOCAL FAST_FORWARD FOR
    SELECT x.UserName FROM @users x WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUser p WHERE p.UserName = x.UserName);
OPEN u; FETCH NEXT FROM u INTO @name;
WHILE @@FETCH_STATUS = 0
BEGIN
    SET @personId = (SELECT p.Id FROM dbo.Person p JOIN @users x ON x.Mobile = p.MobileNumber
                     WHERE x.UserName = @name AND NOT EXISTS (SELECT 1 FROM dbo.PanelUser pu WHERE pu.PersonId = p.Id));
    IF @personId IS NULL
    BEGIN
        INSERT dbo.Person (FirstName, LastName, NationalCode, MobileNumber, BirthDate, NationalCardSeries, CreationTime, IsVerified)
        SELECT LEFT(x.FullName, CHARINDEX(N' ', x.FullName + N' ') - 1), NULLIF(LTRIM(SUBSTRING(x.FullName, CHARINDEX(N' ', x.FullName + N' '), 60)), N''),
               NULL, x.Mobile, NULL, N'', @now, NULL
        FROM @users x WHERE x.UserName = @name;
        SET @personId = SCOPE_IDENTITY();
    END;

    INSERT dbo.PanelUser (PersonId, UserName, PasswordHash, Email, IsActive, CreationTime, FullName, UserCode, BranchCode, BranchName, CompanyId)
    SELECT @personId, x.UserName, @hash, NULL, 1, @now, x.FullName, x.UserCode, x.BranchCode, x.BranchName, x.CompanyId
    FROM @users x WHERE x.UserName = @name;

    FETCH NEXT FROM u INTO @name;
END;
CLOSE u; DEALLOCATE u;

/* ── ۲) نقش (دامنه از نقش + شعبه/شرکت کاربر) ── */
INSERT dbo.PanelUserRole (PanelUserId, RoleId)
SELECT pu.Id, r.Id
FROM @users x
JOIN dbo.PanelUser pu ON pu.UserName = x.UserName
JOIN dbo.Role r ON r.Title = x.RoleTitle AND r.IsSystem = 1
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUserRole ur WHERE ur.PanelUserId = pu.Id AND ur.RoleId = r.Id);

COMMIT;

/* ── ۳) بررسی قواعد: ماتریس ۵ نقش باید دقیقاً همان کد باشد (FacilityTestHost.RoleKeys / 05) ── */
DECLARE @expected TABLE (RoleTitle VARCHAR(100), [Key] VARCHAR(150));
INSERT @expected
SELECT 'admin', PermissionKey FROM dbo.PanelMenu WHERE PermissionKey LIKE 'facility.%'
UNION ALL SELECT 'digital_branch', k FROM (VALUES ('facility.companies.view'), ('facility.companies.documents.view'), ('facility.personnel.view'),
    ('facility.loans.view'), ('facility.loans.credit.view'), ('facility.manager-approval.view'), ('facility.credit-approval.view'),
    ('facility.digital-approval.decide'), ('facility.dashboard.view'), ('facility.dashboard.export'), ('facility.audit.view'), ('facility.audit.export')) v(k)
UNION ALL SELECT 'branch_user', k FROM (VALUES ('facility.companies.view'), ('facility.companies.create'), ('facility.companies.edit'),
    ('facility.companies.balance.edit'), ('facility.companies.documents.view'), ('facility.companies.documents.upload'), ('facility.companies.contract.cancel'),
    ('facility.loans.view'), ('facility.loans.credit.view'), ('facility.credit-approval.view'), ('facility.credit-approval.approve'),
    ('facility.credit-approval.reject'), ('facility.credit-approval.stage'), ('facility.dashboard.view'), ('facility.dashboard.export'),
    ('facility.audit.view'), ('facility.audit.export')) v(k)
UNION ALL SELECT 'company_manager', k FROM (VALUES ('facility.personnel.view'), ('facility.personnel.create'), ('facility.personnel.edit'),
    ('facility.personnel.delete'), ('facility.personnel.upload'), ('facility.personnel.approve'), ('facility.loans.view'), ('facility.loans.credit.view'),
    ('facility.loans.create'), ('facility.loans.members.edit'), ('facility.loans.cancel'), ('facility.manager-approval.view'),
    ('facility.manager-approval.approve'), ('facility.manager-approval.reject'), ('facility.dashboard.view'), ('facility.dashboard.export'),
    ('facility.audit.view'), ('facility.audit.export')) v(k)
UNION ALL SELECT 'company_hr', k FROM (VALUES ('facility.personnel.view'), ('facility.personnel.create'), ('facility.personnel.edit'),
    ('facility.personnel.delete'), ('facility.personnel.upload'), ('facility.loans.view'), ('facility.loans.credit.view'),
    ('facility.loans.create'), ('facility.loans.members.edit')) v(k);

;WITH actual AS (
    SELECT r.Title AS RoleTitle, p.PermissionKey AS [Key]
    FROM dbo.Role r JOIN dbo.RolePanelMenu rm ON rm.RoleId = r.Id JOIN dbo.PanelMenu p ON p.Id = rm.PanelMenuId
    WHERE r.IsSystem = 1 AND p.PermissionKey LIKE 'facility.%'
      AND r.Title IN ('admin', 'digital_branch', 'branch_user', 'company_manager', 'company_hr')
)
SELECT N'⚠ کم است' AS [وضعیت], e.RoleTitle AS [نقش], e.[Key] AS [مجوز]
FROM @expected e WHERE NOT EXISTS (SELECT 1 FROM actual a WHERE a.RoleTitle = e.RoleTitle AND a.[Key] = e.[Key])
UNION ALL
SELECT N'⚠ اضافه است', a.RoleTitle, a.[Key]
FROM actual a WHERE NOT EXISTS (SELECT 1 FROM @expected e WHERE e.RoleTitle = a.RoleTitle AND e.[Key] = a.[Key])
ORDER BY 2, 3;
-- خروجی خالی = همهٔ قواعد درست است

/* ── ۴) کاربران تست و دامنه‌شان ── */
SELECT pu.Id, pu.UserName AS [نام کاربری], pu.FullName AS [نام], r.PersianTitle AS [نقش],
       CASE r.AllowedScopeType WHEN 0 THEN N'سراسری' WHEN 1 THEN N'شعبه ' + pu.BranchCode ELSE N'شرکت ' + pu.CompanyId END AS [دامنه],
       (SELECT COUNT(*) FROM dbo.RolePanelMenu rm JOIN dbo.PanelMenu p ON p.Id = rm.PanelMenuId
        WHERE rm.RoleId = r.Id AND p.PermissionKey LIKE 'facility.%') AS [تعداد مجوز Facility]
FROM dbo.PanelUser pu
JOIN dbo.PanelUserRole ur ON ur.PanelUserId = pu.Id
JOIN dbo.Role r ON r.Id = ur.RoleId
WHERE pu.UserName LIKE N'test.%'
ORDER BY pu.Id;

PRINT N'08 انجام شد. رمز همهٔ کاربران تست = رمز ' + @TemplateUserName;

/* =====================================================================
   پاک‌سازی کاربران تست — برای اجرا کامنت را بردارید
   =====================================================================
BEGIN TRAN;
DECLARE @ids TABLE (Id INT, PersonId INT);
INSERT @ids SELECT Id, PersonId FROM dbo.PanelUser WHERE UserName LIKE N'test.%';
DELETE FROM dbo.PanelUserRole WHERE PanelUserId IN (SELECT Id FROM @ids);
DELETE FROM dbo.PanelUser WHERE Id IN (SELECT Id FROM @ids);          -- PanelUserMenu با cascade
DELETE FROM dbo.Person WHERE Id IN (SELECT PersonId FROM @ids) AND MobileNumber LIKE '0999000000_';
COMMIT;
*/
