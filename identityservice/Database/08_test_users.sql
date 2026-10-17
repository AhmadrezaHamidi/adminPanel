/* =====================================================================
   08 — کاربران تست پنل (فقط دیتابیس توسعه/تست، نه عملیاتی)
   ---------------------------------------------------------------------
   پیش‌نیاز: 02 تا 06 روی Identity، و facilityservice/Database/02_test_data.sql روی Facility
   idempotent: کاربری که هست دوباره ساخته نمی‌شود؛ فقط نقش و دامنه‌اش اضافه می‌شود.

   هفت کاربر، یکی برای هر نقش و دامنهٔ سند (همان کاربران تست‌های خودکار و فرانت):
     test.admin      ادمین             سراسری
     test.digital    شعبهٔ دیجیتال     سراسری
     test.branch     کاربر شعبه        شعبهٔ 150002  (شرکت آلفا و بتا)
     test.branch2    کاربر شعبه        شعبهٔ 150003  (شرکت گاما)
     test.manager    مدیر شرکت         شرکت آلفا
     test.hr         منابع انسانی      شرکت آلفا
     test.manager3   مدیر شرکت         شرکت گاما

   ⚠ قبل از اجرا دو مقدار را تنظیم کنید:
     @TemplateUserName  یک کاربر پنل موجود که رمزش را می‌دانید. هش رمزش برای همهٔ کاربران تست کپی می‌شود،
                        پس رمز همهٔ کاربران تست همان رمز اوست (الگوریتم هش در OmidBank.Common است و اینجا ساخته نمی‌شود).
     @AlfaCompanyId / @GammaCompanyId  شناسهٔ شرکت‌ها؛ خروجی 02_test_data.sql همین را چاپ می‌کند.
   ===================================================================== */

SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @TemplateUserName NVARCHAR(50) = N'admin';   -- ⚠
DECLARE @AlfaCompanyId    VARCHAR(50)  = '1';        -- ⚠ شرکت آلفا در Facility
DECLARE @GammaCompanyId   VARCHAR(50)  = '3';        -- ⚠ شرکت گاما در Facility

IF COL_LENGTH('dbo.PanelUser', 'BranchCode') IS NULL OR OBJECT_ID('dbo.RolePermission') IS NULL
    THROW 50801, N'اول 02 تا 06 را اجرا کنید.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE ServiceName = 'Facility')
    THROW 50802, N'اول 05_seed_facility_permissions.sql را اجرا کنید.', 1;

DECLARE @hash VARCHAR(100) = (SELECT PasswordHash FROM dbo.PanelUser WHERE UserName = @TemplateUserName);
IF @hash IS NULL
    THROW 50803, N'کاربر @TemplateUserName پیدا نشد؛ نام یک کاربر پنل موجود را بگذارید.', 1;

BEGIN TRAN;
DECLARE @now DATETIME = GETDATE();

DECLARE @users TABLE (UserName NVARCHAR(50) PRIMARY KEY, FullName NVARCHAR(60), UserCode VARCHAR(20), BranchCode NVARCHAR(50),
                      BranchName NVARCHAR(100), Mobile VARCHAR(11), RoleTitle NVARCHAR(100), ScopeType TINYINT, ScopeId VARCHAR(50));
INSERT @users VALUES
 (N'test.admin',    N'مدیر سامانه',          'T001', N'150000', N'ستاد مرکزی',       '09990000001', N'admin',           0, NULL),
 (N'test.digital',  N'کارشناس شعبه دیجیتال', 'T002', N'150001', N'شعبه دیجیتال',     '09990000002', N'digital_branch',  0, NULL),
 (N'test.branch',   N'کارشناس شعبه بازار',   'T399', N'150002', N'شعبه بازار تهران', '09990000003', N'branch_user',     1, '150002'),
 (N'test.branch2',  N'کارشناس شعبه ونک',     'T402', N'150003', N'شعبه ونک',         '09990000004', N'branch_user',     1, '150003'),
 (N'test.manager',  N'مدیر شرکت آلفا',       'T501', N'150002', N'شعبه بازار تهران', '09990000005', N'company_manager', 2, @AlfaCompanyId),
 (N'test.hr',       N'منابع انسانی آلفا',    'T502', N'150002', N'شعبه بازار تهران', '09990000006', N'company_hr',      2, @AlfaCompanyId),
 (N'test.manager3', N'مدیر شرکت گاما',       'T503', N'150003', N'شعبه ونک',         '09990000007', N'company_manager', 2, @GammaCompanyId);

IF EXISTS (SELECT 1 FROM @users u WHERE NOT EXISTS (SELECT 1 FROM dbo.Role r WHERE r.Kind = 0 AND r.Title = u.RoleTitle AND r.IsSystem = 1))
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

    INSERT dbo.PanelUser (PersonId, UserName, PasswordHash, Email, IsActive, CreationTime, FullName, UserCode, BranchCode, BranchName,
                          PermissionVersion, LastPermissionChangeAt)
    SELECT @personId, x.UserName, @hash, NULL, 1, @now, x.FullName, x.UserCode, x.BranchCode, x.BranchName, 1, SYSUTCDATETIME()
    FROM @users x WHERE x.UserName = @name;

    FETCH NEXT FROM u INTO @name;
END;
CLOSE u; DEALLOCATE u;

/* ── ۲) نقش + دامنه — ScopeType: 0 سراسری، 1 شعبه (کد شعبه)، 2 شرکت (شناسهٔ شرکت در Facility) ── */
INSERT dbo.PanelUserRole (PanelUserId, RoleId, ScopeType, ScopeId, CreatedAt)
SELECT pu.Id, r.Id, x.ScopeType, x.ScopeId, SYSUTCDATETIME()
FROM @users x
JOIN dbo.PanelUser pu ON pu.UserName = x.UserName
JOIN dbo.Role r ON r.Kind = 0 AND r.Title = x.RoleTitle AND r.IsSystem = 1
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUserRole ur
                  WHERE ur.PanelUserId = pu.Id AND ur.RoleId = r.Id AND ur.ScopeType = x.ScopeType
                    AND ISNULL(ur.ScopeId, '') = ISNULL(x.ScopeId, ''));

-- نشست‌های قبلی این کاربران با مجوز تازه بازسازی شوند
UPDATE pu SET pu.PermissionVersion = pu.PermissionVersion + 1, pu.LastPermissionChangeAt = SYSUTCDATETIME()
FROM dbo.PanelUser pu JOIN @users x ON x.UserName = pu.UserName;

COMMIT;

/* ── ۳) بررسی قواعد: ماتریس ۵ نقش باید دقیقاً همان کد باشد (FacilityTestHost.RoleKeys / 05) ── */
DECLARE @expected TABLE (RoleTitle NVARCHAR(100), [Key] VARCHAR(150));
INSERT @expected
SELECT N'admin', [Key] FROM dbo.Permission WHERE ServiceName = 'Facility' AND Kind <> 0
UNION ALL SELECT N'digital_branch', k FROM (VALUES ('facility.companies.view'), ('facility.companies.documents.view'), ('facility.personnel.view'),
    ('facility.loans.view'), ('facility.loans.credit.view'), ('facility.manager-approval.view'), ('facility.credit-approval.view'),
    ('facility.digital-approval.decide'), ('facility.dashboard.view'), ('facility.dashboard.export'), ('facility.audit.view'), ('facility.audit.export')) v(k)
UNION ALL SELECT N'branch_user', k FROM (VALUES ('facility.companies.view'), ('facility.companies.create'), ('facility.companies.edit'),
    ('facility.companies.balance.edit'), ('facility.companies.documents.view'), ('facility.companies.documents.upload'), ('facility.companies.contract.cancel'),
    ('facility.loans.view'), ('facility.loans.credit.view'), ('facility.credit-approval.view'), ('facility.credit-approval.approve'),
    ('facility.credit-approval.reject'), ('facility.credit-approval.stage'), ('facility.dashboard.view'), ('facility.dashboard.export'),
    ('facility.audit.view'), ('facility.audit.export')) v(k)
UNION ALL SELECT N'company_manager', k FROM (VALUES ('facility.personnel.view'), ('facility.personnel.create'), ('facility.personnel.edit'),
    ('facility.personnel.delete'), ('facility.personnel.upload'), ('facility.personnel.approve'), ('facility.loans.view'), ('facility.loans.credit.view'),
    ('facility.loans.create'), ('facility.loans.members.edit'), ('facility.loans.cancel'), ('facility.manager-approval.view'),
    ('facility.manager-approval.approve'), ('facility.manager-approval.reject'), ('facility.dashboard.view'), ('facility.dashboard.export'),
    ('facility.audit.view'), ('facility.audit.export')) v(k)
UNION ALL SELECT N'company_hr', k FROM (VALUES ('facility.personnel.view'), ('facility.personnel.create'), ('facility.personnel.edit'),
    ('facility.personnel.delete'), ('facility.personnel.upload'), ('facility.loans.view'), ('facility.loans.credit.view'),
    ('facility.loans.create'), ('facility.loans.members.edit')) v(k);

;WITH actual AS (
    SELECT r.Title AS RoleTitle, p.[Key]
    FROM dbo.Role r JOIN dbo.RolePermission rp ON rp.RoleId = r.Id JOIN dbo.Permission p ON p.Id = rp.PermissionId
    WHERE r.Kind = 0 AND r.IsSystem = 1 AND p.ServiceName = 'Facility' AND p.Kind <> 0
      AND r.Title IN (N'admin', N'digital_branch', N'branch_user', N'company_manager', N'company_hr')
)
SELECT N'⚠ کم است' AS [وضعیت], e.RoleTitle AS [نقش], e.[Key] AS [مجوز]
FROM @expected e WHERE NOT EXISTS (SELECT 1 FROM actual a WHERE a.RoleTitle = e.RoleTitle AND a.[Key] = e.[Key])
UNION ALL
SELECT N'⚠ اضافه است', a.RoleTitle, a.[Key]
FROM actual a WHERE NOT EXISTS (SELECT 1 FROM @expected e WHERE e.RoleTitle = a.RoleTitle AND e.[Key] = a.[Key])
ORDER BY 2, 3;
-- خروجی خالی = همهٔ قواعد درست است

/* ── ۴) کاربران تست و دسترسی مؤثرشان ── */
SELECT pu.Id, pu.UserName AS [نام کاربری], pu.FullName AS [نام], r.PersianTitle AS [نقش],
       CASE ur.ScopeType WHEN 0 THEN N'سراسری' WHEN 1 THEN N'شعبه ' + ur.ScopeId ELSE N'شرکت ' + ur.ScopeId END AS [دامنه],
       (SELECT COUNT(*) FROM dbo.RolePermission rp JOIN dbo.Permission p ON p.Id = rp.PermissionId
        WHERE rp.RoleId = r.Id AND p.ServiceName = 'Facility' AND p.Kind <> 0) AS [تعداد مجوز Facility]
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
DELETE FROM dbo.ActiveToken WHERE PanelUserId IN (SELECT Id FROM @ids);
DELETE FROM dbo.PanelUserRole WHERE PanelUserId IN (SELECT Id FROM @ids);
DELETE FROM dbo.PanelUser WHERE Id IN (SELECT Id FROM @ids);          -- مجوزهای مستقیم cascade
DELETE FROM dbo.Person WHERE Id IN (SELECT PersonId FROM @ids) AND MobileNumber LIKE '0999000000_';
COMMIT;
*/
