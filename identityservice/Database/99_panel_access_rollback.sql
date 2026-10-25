/* ============================================================================
   99_panel_access_rollback.sql — برگرداندن 02b، 02 و 01 (به همین ترتیب)
   ----------------------------------------------------------------------------
   چند بار اجرا شود ضرری ندارد. دادهٔ Base که قبل از 01/02 بوده دست نمی‌خورد:
     - کاربران تست: UserName = '*.test' و Email = '<UserName>@panel.test' (+ Person و نشست‌هایشان)
     - نقش شخصی hr2.test:personal
     - ۵ نقش سند فقط اگر 02 ساخته باشد (Description = N'نقش سند ماتریس دسترسی')؛
       نقش هم‌نام قبلی Base فقط ارتباطش با سرویس‌های 02 حذف می‌شود
     - ردیف‌های سرویس (IsInternalMenu = 1، Url خالی، کلید facility./admin.)
     - ردیف تب: کلید ActionName پاک می‌شود (NULL)؛ خود ردیف فقط وقتی حذف می‌شود که 02 ساخته باشد
       (همان Url، عنوان و کلید 02، بدون فرزند). ⚠ مقدار قبلی ActionName تب‌های Base قابل بازیابی نیست؛
       ارتباط نقش‌های قبلی Base با تب‌های Base که 02 اضافه کرده از ارتباط قبلی قابل تشخیص نیست و می‌ماند.
     - ستون‌ها، پیش‌فرض، ایندکس و قید 01
     - سه ایندکس 04 (اول از همه)
   ============================================================================ */
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET NOCOUNT ON;
GO

/* ---------- ۰. ایندکس‌های 04 (04_panel_access_indexes.sql) ---------- */
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RolePanelMenu_RoleId' AND object_id = OBJECT_ID(N'dbo.RolePanelMenu'))
    DROP INDEX IX_RolePanelMenu_RoleId ON dbo.RolePanelMenu;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RolePanelMenu_PanelMenuId' AND object_id = OBJECT_ID(N'dbo.RolePanelMenu'))
    DROP INDEX IX_RolePanelMenu_PanelMenuId ON dbo.RolePanelMenu;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PanelUserRole_RoleId' AND object_id = OBJECT_ID(N'dbo.PanelUserRole'))
    DROP INDEX IX_PanelUserRole_RoleId ON dbo.PanelUserRole;
GO

/* ---------- ۱. کاربران تست (02b) ---------- */
IF OBJECT_ID('tempdb..#TestUsers') IS NOT NULL DROP TABLE #TestUsers;
SELECT u.Id, u.PersonId, p.MobileNumber
INTO #TestUsers
FROM dbo.PanelUser u
JOIN dbo.Person p ON p.Id = u.PersonId
WHERE u.UserName LIKE N'%.test' AND u.Email = u.UserName + N'@panel.test';

DELETE ur FROM dbo.PanelUserRole ur JOIN #TestUsers t ON t.Id = ur.PanelUserId;

IF OBJECT_ID('dbo.ActiveToken') IS NOT NULL
    EXEC (N'DELETE a FROM dbo.ActiveToken a WHERE a.MobileNumber IN (SELECT MobileNumber FROM #TestUsers);');

DELETE u FROM dbo.PanelUser u JOIN #TestUsers t ON t.Id = u.Id;

DELETE p FROM dbo.Person p
JOIN #TestUsers t ON t.PersonId = p.Id
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUser x WHERE x.PersonId = p.Id);

-- نقش شخصی
DELETE rm FROM dbo.RolePanelMenu rm JOIN dbo.Role r ON r.Id = rm.RoleId WHERE r.Title = 'hr2.test:personal';
DELETE ur FROM dbo.PanelUserRole ur JOIN dbo.Role r ON r.Id = ur.RoleId WHERE r.Title = 'hr2.test:personal';
DELETE FROM dbo.Role WHERE Title = 'hr2.test:personal';
DROP TABLE #TestUsers;
GO

/* ---------- ۲. نقش‌ها، ماتریس و کلیدها (02) ---------- */
DECLARE @Roles TABLE (Title VARCHAR(100));
INSERT @Roles VALUES ('admin'), ('digital_branch'), ('branch_user'), ('company_manager'), ('company_hr');

DECLARE @Tabs TABLE (Url VARCHAR(200), Title NVARCHAR(200), [Key] VARCHAR(50));
INSERT @Tabs VALUES
 ('/basic-info',       N'اطلاعات پایه طرح',  'facility.basic-info.view'),
 ('/companies',        N'مدیریت شرکت‌ها',    'facility.companies.view'),
 ('/personnel',        N'پرسنل شرکت',        'facility.personnel.view'),
 ('/loan-allocation',  N'تخصیص وام',         'facility.loans.view'),
 ('/manager-approval', N'تأیید مدیر شرکت',   'facility.manager-approval.view'),
 ('/credit-approval',  N'تأیید اعتبارات',    'facility.credit-approval.view'),
 ('/dashboard',        N'داشبورد مدیریتی',   'facility.dashboard.view'),
 ('/user-management',  N'مدیریت کاربران',    'admin.users.read'),
 ('/change-log',       N'گزارش تغییرات',     'facility.audit.view');

-- نقش‌هایی که 02 ساخته: کامل حذف
DELETE rm FROM dbo.RolePanelMenu rm JOIN dbo.Role r ON r.Id = rm.RoleId
WHERE r.Title IN (SELECT Title FROM @Roles) AND r.Description = N'نقش سند ماتریس دسترسی';
DELETE ur FROM dbo.PanelUserRole ur JOIN dbo.Role r ON r.Id = ur.RoleId
WHERE r.Title IN (SELECT Title FROM @Roles) AND r.Description = N'نقش سند ماتریس دسترسی';
DELETE FROM dbo.Role WHERE Title IN (SELECT Title FROM @Roles) AND Description = N'نقش سند ماتریس دسترسی';

-- ردیف‌های سرویس (دکمه‌ها): هر ارتباطی با هر نقش، بعد خود ردیف
DECLARE @Services TABLE (Id INT PRIMARY KEY);
INSERT @Services
SELECT m.Id FROM dbo.PanelMenu m
WHERE m.IsInternalMenu = 1 AND m.Url IS NULL AND m.ParentId IS NOT NULL
  AND (m.ActionName LIKE 'facility.%' OR m.ActionName LIKE 'admin.%');
DELETE rm FROM dbo.RolePanelMenu rm JOIN @Services s ON s.Id = rm.PanelMenuId;
DELETE m FROM dbo.PanelMenu m JOIN @Services s ON s.Id = m.Id;

-- ردیف‌های تب: اگر 02 ساخته (همان Url، عنوان و کلید 02، بدون فرزند) ارتباط‌ها و خود ردیف حذف، وگرنه فقط کلید پاک
DECLARE @CreatedTabs TABLE (Id INT PRIMARY KEY);
INSERT @CreatedTabs
SELECT m.Id FROM dbo.PanelMenu m
JOIN @Tabs t ON t.Title = m.Title AND t.[Key] = m.ActionName
  AND (m.Url = t.Url OR (m.Url IS NULL AND m.IsInternalMenu = 1))  -- تب خودش یا زیرمنوی داخلی منوی فرانت (02 بخش ۱-ب)
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelMenu c WHERE c.ParentId = m.Id);
DELETE rm FROM dbo.RolePanelMenu rm JOIN @CreatedTabs c ON c.Id = rm.PanelMenuId;
DELETE m FROM dbo.PanelMenu m JOIN @CreatedTabs c ON c.Id = m.Id;
UPDATE m SET m.ActionName = NULL
FROM dbo.PanelMenu m JOIN @Tabs t ON t.Url = m.Url AND t.[Key] = m.ActionName
WHERE m.ParentId IS NULL;
GO

/* ---------- ۳. ساختار (01) ---------- */
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Role_AllowedScopeType')
    ALTER TABLE dbo.Role DROP CONSTRAINT CK_Role_AllowedScopeType;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_PanelUser_UserCode' AND object_id = OBJECT_ID('dbo.PanelUser'))
    DROP INDEX UX_PanelUser_UserCode ON dbo.PanelUser;

DECLARE @df SYSNAME = (SELECT d.name FROM sys.default_constraints d
                       JOIN sys.columns c ON c.object_id = d.parent_object_id AND c.column_id = d.parent_column_id
                       WHERE d.parent_object_id = OBJECT_ID('dbo.Role') AND c.name = 'AllowedScopeType');
IF @df IS NOT NULL EXEC (N'ALTER TABLE dbo.Role DROP CONSTRAINT ' + @df);

IF COL_LENGTH('dbo.Role', 'AllowedScopeType') IS NOT NULL ALTER TABLE dbo.Role DROP COLUMN AllowedScopeType;
IF COL_LENGTH('dbo.PanelUser', 'UserCode')   IS NOT NULL ALTER TABLE dbo.PanelUser DROP COLUMN UserCode;
IF COL_LENGTH('dbo.PanelUser', 'BranchCode') IS NOT NULL ALTER TABLE dbo.PanelUser DROP COLUMN BranchCode;
IF COL_LENGTH('dbo.PanelUser', 'BranchName') IS NOT NULL ALTER TABLE dbo.PanelUser DROP COLUMN BranchName;
IF COL_LENGTH('dbo.PanelUser', 'CompanyId')  IS NOT NULL ALTER TABLE dbo.PanelUser DROP COLUMN CompanyId;
GO

PRINT N'99_panel_access_rollback: 02b، 02 و 01 برگردانده شد.';
