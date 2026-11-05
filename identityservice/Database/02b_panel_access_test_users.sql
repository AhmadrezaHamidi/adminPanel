/* ============================================================================
   02b_panel_access_test_users.sql — کاربران تست (*.test) و نقش شخصی hr2.test:personal
   ----------------------------------------------------------------------------
   فقط دیتابیس توسعه/تست؛ هرگز روی دیتابیس بانک اجرا نشود. بعد از 01 و 02 اجرا شود.
   03_panel_access_tests.sql به همین کاربران نیاز دارد. چند بار اجرا شود همان نتیجه را می‌دهد.
   ============================================================================ */
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET NOCOUNT ON;
GO

/* ---------- کاربران تست (فقط توسعه) ---------- */
-- رمز همهٔ کاربران تست = رمز این کاربر الگو (هش کپی می‌شود). اگر الگو نبود، ورود با این کاربران ممکن نیست
-- ولی تست‌های SQL (03) کار می‌کنند.
DECLARE @TemplateUserName NVARCHAR(100) = N'admin';   -- ⚠ یک کاربر پنل موجود
-- ⚠ شناسهٔ شرکت‌ها در دیتابیس Facility (خروجی آخر facilitymanagement/Database/02_test_data.sql؛ روی دیتابیس تازه 1 و 3)
DECLARE @AlfaCompanyId  VARCHAR(50) = '1';
DECLARE @GammaCompanyId VARCHAR(50) = '3';
DECLARE @Hash VARCHAR(100) = ISNULL((SELECT TOP 1 PasswordHash FROM dbo.PanelUser WHERE UserName = @TemplateUserName), 'SET-PASSWORD-IN-PANEL');
IF @Hash = 'SET-PASSWORD-IN-PANEL'
    PRINT N'⚠ 02b: کاربر الگو پیدا نشد؛ کاربران تست ساخته می‌شوند ولی با رمز نمی‌توانند وارد شوند.';

DECLARE @Users TABLE (UserName NVARCHAR(100), FullName NVARCHAR(100), UserCode VARCHAR(20), RoleTitle VARCHAR(100),
                      BranchCode NVARCHAR(50), BranchName NVARCHAR(100), CompanyId VARCHAR(50), IsActive BIT, Mobile VARCHAR(11));
INSERT @Users VALUES
 (N'admin.test',    N'ادمین تست',            'T001', 'admin',           N'150000', N'ستاد مرکزی',       NULL, 1, '09120009001'),
 (N'digital.test',  N'شعبهٔ دیجیتال تست',    'T002', 'digital_branch',  N'150001', N'شعبهٔ دیجیتال',     NULL, 1, '09120009002'),
 (N'branch.test',   N'کاربر شعبه بازار',     'T003', 'branch_user',     N'150002', N'شعبه بازار تهران', NULL, 1, '09120009003'),
 (N'branch2.test',  N'کاربر شعبه ونک',       'T004', 'branch_user',     N'150003', N'شعبه ونک',         NULL, 1, '09120009004'),
 (N'manager.test',  N'مدیر شرکت آلفا',       'T005', 'company_manager', N'150002', N'شعبه بازار تهران', @AlfaCompanyId,  1, '09120009005'),
 (N'hr.test',       N'منابع انسانی آلفا',    'T006', 'company_hr',      N'150002', N'شعبه بازار تهران', @AlfaCompanyId,  1, '09120009006'),
 (N'manager3.test', N'مدیر شرکت گاما',       'T007', 'company_manager', N'150003', N'شعبه ونک',         @GammaCompanyId,  1, '09120009007'),
 (N'inactive.test', N'کاربر غیرفعال',        'T008', 'branch_user',     N'150002', N'شعبه بازار تهران', NULL, 0, '09120009008'),
 (N'noscope.test',  N'کاربر شعبه بدون شعبه', 'T009', 'branch_user',     NULL,      NULL,               NULL, 1, '09120009009'),
 (N'hr2.test',      N'منابع انسانی محدود',   'T010', 'hr2.test:personal', N'150002', N'شعبه بازار تهران', @AlfaCompanyId, 1, '09120009010');

-- نقش شخصی (US-A3: اعطا/سلب جدا برای یک کاربر بدون جدول جدید): کپی نقش منابع انسانی، بدون «ثبت درخواست وام»
IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE Title = 'hr2.test:personal')
    INSERT dbo.Role (Title, PersianTitle, IsActive, Description, CreatedAt, Kind, AllowedScopeType)
    VALUES ('hr2.test:personal', N'دسترسی شخصی hr2.test', 1, N'نقش شخصی: منابع انسانی بدون ثبت وام', SYSDATETIME(), 2, 2);
DELETE rm FROM dbo.RolePanelMenu rm JOIN dbo.Role r ON r.Id = rm.RoleId WHERE r.Title = 'hr2.test:personal';
INSERT dbo.RolePanelMenu (RoleId, PanelMenuId)
SELECT p.Id, rm.PanelMenuId
FROM dbo.Role p
JOIN dbo.Role b ON b.Title = 'company_hr'
JOIN dbo.RolePanelMenu rm ON rm.RoleId = b.Id
JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId
WHERE p.Title = 'hr2.test:personal' AND m.ActionName <> 'facility.loans.create';

-- شخص (هر کاربر پنل Person خودش را دارد: UX_PanelUser_PersonId)
INSERT dbo.Person (FirstName, LastName, MobileNumber, NationalCardSeries, CreationTime)
SELECT u.FullName, N'', u.Mobile, N'', GETDATE()
FROM @Users u
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUser p WHERE p.UserName = u.UserName)
  AND NOT EXISTS (SELECT 1 FROM dbo.Person x WHERE x.MobileNumber = u.Mobile);

-- کاربر (Email در فرم سند نیست ولی ستون Base الزامی و یکتاست ← <نام‌کاربری>@panel.test)
INSERT dbo.PanelUser (PersonId, UserName, PasswordHash, Email, IsActive, CreationTime, UserCode, BranchCode, BranchName, CompanyId)
SELECT x.Id, u.UserName, @Hash, u.UserName + N'@panel.test', u.IsActive, GETDATE(), u.UserCode, u.BranchCode, u.BranchName, u.CompanyId
FROM @Users u
JOIN dbo.Person x ON x.MobileNumber = u.Mobile
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUser p WHERE p.UserName = u.UserName);

UPDATE p SET p.UserCode = u.UserCode, p.BranchCode = u.BranchCode, p.BranchName = u.BranchName,
             p.CompanyId = u.CompanyId, p.IsActive = u.IsActive
FROM dbo.PanelUser p JOIN @Users u ON u.UserName = p.UserName;

-- نقش کاربر (فقط همین یک نقش)
DELETE ur FROM dbo.PanelUserRole ur JOIN dbo.PanelUser p ON p.Id = ur.PanelUserId
JOIN @Users u ON u.UserName = p.UserName JOIN dbo.Role r ON r.Id = ur.RoleId
WHERE r.Title <> u.RoleTitle;
INSERT dbo.PanelUserRole (PanelUserId, RoleId)
SELECT p.Id, r.Id FROM @Users u
JOIN dbo.PanelUser p ON p.UserName = u.UserName
JOIN dbo.Role r ON r.Title = u.RoleTitle
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUserRole x WHERE x.PanelUserId = p.Id AND x.RoleId = r.Id);
GO

PRINT N'02b_panel_access_test_users: کاربران تست آماده است.';
