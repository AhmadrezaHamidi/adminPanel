/* ============================================================================
   02c_panel_access_more_test_users.sql — کاربران تست شرکت‌ها و شعبه‌های دادهٔ تست بیشتر Facility
   ----------------------------------------------------------------------------
   فقط دیتابیس توسعه/تست/Stage؛ هرگز روی دیتابیس عملیاتی. جای 08b قدیمی (برای مدل قبلی Identity) را می‌گیرد.
   پیش‌نیاز: deploy_panel_access.sql (یا 01 + 02) و 02b روی Identity،
             facilitymanagement/Database/03_more_test_data.sql روی Facility (شرکت‌های دلتا تا کاپا).
   چند بار اجرا شود همان نتیجه را می‌دهد. رمز همه = رمز @TemplateUserName.

     branch3.test        کاربر شعبه            150004 شعبه تجریش (زتا و اتا)
     branch.bazar2.test  کاربر شعبه            150002 (کنار branch.test)
     manager.delta.test  مدیر شرکت             دلتا
     hr.delta.test       منابع انسانی شرکت     دلتا
     manager.zeta.test   مدیر شرکت             زتا
     hr.zeta.test        منابع انسانی شرکت     زتا
     hr.gamma.test       منابع انسانی شرکت     گاما
     digital2.test       شعبهٔ دیجیتال         سراسری
     branch.old.test     کاربر شعبه            150003، غیرفعال
   ============================================================================ */
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @TemplateUserName NVARCHAR(100) = N'admin';   -- ⚠ کاربری که رمزش را می‌دانید
-- ⚠ شناسهٔ شرکت‌ها در Facility (خروجی آخر 02_test_data.sql و 03_more_test_data.sql؛ روی دیتابیس تازه: گاما=3، دلتا=4، زتا=6)
DECLARE @GammaCompanyId VARCHAR(50) = '3';
DECLARE @DeltaCompanyId VARCHAR(50) = '4';
DECLARE @ZetaCompanyId  VARCHAR(50) = '6';

IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE Title = 'company_hr')
    THROW 50201, N'02c: اول deploy_panel_access.sql (یا 01 و 02) را اجرا کنید.', 1;

DECLARE @Hash VARCHAR(100) = ISNULL((SELECT TOP 1 PasswordHash FROM dbo.PanelUser WHERE UserName = @TemplateUserName), 'SET-PASSWORD-IN-PANEL');
IF @Hash = 'SET-PASSWORD-IN-PANEL'
    PRINT N'⚠ 02c: کاربر الگو پیدا نشد؛ کاربران ساخته می‌شوند ولی با رمز نمی‌توانند وارد شوند.';

DECLARE @Users TABLE (UserName NVARCHAR(100) PRIMARY KEY, FullName NVARCHAR(100), UserCode VARCHAR(20), RoleTitle VARCHAR(100),
                      BranchCode NVARCHAR(50), BranchName NVARCHAR(100), CompanyId VARCHAR(50), IsActive BIT, Mobile VARCHAR(11));
INSERT @Users VALUES
 (N'branch3.test',       N'کارشناس شعبه تجریش',          'T011', 'branch_user',     N'150004', N'شعبه تجریش',       NULL,            1, '09120009011'),
 (N'branch.bazar2.test', N'کارشناس اعتبارات شعبه بازار', 'T012', 'branch_user',     N'150002', N'شعبه بازار تهران', NULL,            1, '09120009012'),
 (N'manager.delta.test', N'مدیر شرکت دلتا',              'T013', 'company_manager', N'150002', N'شعبه بازار تهران', @DeltaCompanyId, 1, '09120009013'),
 (N'hr.delta.test',      N'منابع انسانی دلتا',           'T014', 'company_hr',      N'150002', N'شعبه بازار تهران', @DeltaCompanyId, 1, '09120009014'),
 (N'manager.zeta.test',  N'مدیر شرکت زتا',               'T015', 'company_manager', N'150004', N'شعبه تجریش',       @ZetaCompanyId,  1, '09120009015'),
 (N'hr.zeta.test',       N'منابع انسانی زتا',            'T016', 'company_hr',      N'150004', N'شعبه تجریش',       @ZetaCompanyId,  1, '09120009016'),
 (N'hr.gamma.test',      N'منابع انسانی گاما',           'T017', 'company_hr',      N'150003', N'شعبه ونک',         @GammaCompanyId, 1, '09120009017'),
 (N'digital2.test',      N'کارشناس دوم شعبهٔ دیجیتال',   'T018', 'digital_branch',  N'150001', N'شعبهٔ دیجیتال',    NULL,            1, '09120009018'),
 (N'branch.old.test',    N'کارشناس سابق شعبه ونک',       'T019', 'branch_user',     N'150003', N'شعبه ونک',         NULL,            0, '09120009019');

BEGIN TRANSACTION;

-- شخص (هر کاربر پنل Person خودش را دارد)
INSERT dbo.Person (FirstName, LastName, MobileNumber, NationalCardSeries, CreationTime)
SELECT u.FullName, N'', u.Mobile, N'', GETDATE()
FROM @Users u
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUser p WHERE p.UserName = u.UserName)
  AND NOT EXISTS (SELECT 1 FROM dbo.Person x WHERE x.MobileNumber = u.Mobile);

-- کاربر
INSERT dbo.PanelUser (PersonId, UserName, PasswordHash, Email, IsActive, CreationTime, UserCode, BranchCode, BranchName, CompanyId)
SELECT x.Id, u.UserName, @Hash, u.UserName + N'@panel.test', u.IsActive, GETDATE(), u.UserCode, u.BranchCode, u.BranchName, u.CompanyId
FROM @Users u
CROSS APPLY (SELECT TOP (1) p.Id FROM dbo.Person p WHERE p.MobileNumber = u.Mobile ORDER BY p.Id) x
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUser p WHERE p.UserName = u.UserName);

UPDATE p SET p.UserCode = u.UserCode, p.BranchCode = u.BranchCode, p.BranchName = u.BranchName,
             p.CompanyId = u.CompanyId, p.IsActive = u.IsActive
FROM dbo.PanelUser p JOIN @Users u ON u.UserName = p.UserName;

-- نقش (فقط همین یک نقش)
DELETE ur FROM dbo.PanelUserRole ur
JOIN dbo.PanelUser p ON p.Id = ur.PanelUserId
JOIN @Users u ON u.UserName = p.UserName
JOIN dbo.Role r ON r.Id = ur.RoleId
WHERE r.Title <> u.RoleTitle;

INSERT dbo.PanelUserRole (PanelUserId, RoleId)
SELECT p.Id, r.Id FROM @Users u
JOIN dbo.PanelUser p ON p.UserName = u.UserName
JOIN dbo.Role r ON r.Title = u.RoleTitle
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUserRole x WHERE x.PanelUserId = p.Id AND x.RoleId = r.Id);

COMMIT TRANSACTION;
GO

IF OBJECT_ID(N'dbo.vw_PanelUserAccess', N'V') IS NOT NULL
    SELECT UserName, Roles, EffectiveScope, KeyCount, AccessStatus
    FROM dbo.vw_PanelUserAccess WHERE UserName LIKE N'%.test' ORDER BY PanelUserId;
PRINT N'02c_panel_access_more_test_users: کاربران تست بیشتر آماده است.';
