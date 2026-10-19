/* =====================================================================
   08b — دادهٔ تست بیشتر Identity برای همهٔ تب‌های مدیریت کاربران (فقط دیتابیس توسعه/تست)
   ---------------------------------------------------------------------
   پیش‌نیاز: 01b تا 05 و 08 روی Identity، و facilityservice/Database/03_more_test_data.sql روی Facility
   idempotent: هرچه هست دوباره ساخته نمی‌شود.

   ۱۱ کاربر دیگر (کاربران همان شرکت‌ها و شعب دادهٔ تست Facility):
     branch3          کاربر شعبه          شعبهٔ 150004 (زتا و اتا)
     branch.bazar2    کاربر شعبه          شعبهٔ 150002، با سلب «لغو قرارداد»
     manager.delta    مدیر شرکت           دلتا
     hr.delta         منابع انسانی        دلتا، با سلب «ثبت درخواست وام»
     manager.zeta     مدیر شرکت           زتا، با اعطای «مشاهدهٔ شرکت‌ها»
     hr.zeta          منابع انسانی        زتا
     secretary.alfa   منشی شرکت (نقش جدید، کپی منابع انسانی بدون حذف پرسنل و ثبت وام + داشبورد)   آلفا
     hr.gamma         منابع انسانی        گاما
     digital2         شعبهٔ دیجیتال       سراسری، با سلب «خروجی گزارش تغییرات»
     auditor          ناظر ستاد (نقش جدید، فقط مشاهده)   سراسری
     branch.old       کاربر شعبه          شعبهٔ 150003، غیرفعال
   دو گروه: «تیم اعتبارات شعب» (دامنهٔ شعبه، مشاهدهٔ پرسنل) و «گزارش ستاد» (سراسری، خروجی‌ها).
   لاگ امنیتی: ساخت کاربر و نقش، ورود موفق و ناموفق، تغییر دسترسی جدا، غیرفعال‌سازی (ستون «آخرین ورود» هم از همین است).

   ⚠ قبل از اجرا تنظیم کنید (Run-Local.ps1 و Identity توسعه خودشان می‌گذارند):
     @Prefix            پیشوند نام کاربری؛ کنار 08 همان 'test.' (Identity توسعه: '')
     @TemplateUserName  کاربری که رمزش را می‌دانید؛ هش رمزش برای همهٔ کاربران تازه کپی می‌شود
     @...CompanyId      شناسهٔ شرکت‌ها در Facility (خروجی 02 و 03)
   ===================================================================== */

SET QUOTED_IDENTIFIER ON;   -- ایندکس‌های فیلتردار PanelUser (sqlcmd بدون -I آن را خاموش می‌گذارد)
SET ANSI_NULLS ON;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Prefix           NVARCHAR(10) = N'test.';   -- ⚠
DECLARE @TemplateUserName NVARCHAR(50) = N'admin';   -- ⚠
DECLARE @AlfaCompanyId    VARCHAR(50)  = '1';        -- ⚠ شرکت آلفا در Facility
DECLARE @GammaCompanyId   VARCHAR(50)  = '3';        -- ⚠ شرکت گاما
DECLARE @DeltaCompanyId   VARCHAR(50)  = '4';        -- ⚠ شرکت دلتا
DECLARE @ZetaCompanyId    VARCHAR(50)  = '6';        -- ⚠ شرکت زتا

IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE Title = 'company_hr' AND IsSystem = 1) OR OBJECT_ID('dbo.PanelSecurityAuditLog') IS NULL
    THROW 50811, N'اول 01b تا 05 را اجرا کنید.', 1;
DECLARE @hash VARCHAR(100) = (SELECT PasswordHash FROM dbo.PanelUser WHERE UserName = @TemplateUserName);
IF @hash IS NULL THROW 50812, N'کاربر @TemplateUserName پیدا نشد؛ نام یک کاربر پنل موجود را بگذارید.', 1;

DECLARE @now DATETIME = GETDATE();
DECLARE @fresh BIT = CASE WHEN EXISTS (SELECT 1 FROM dbo.PanelUser WHERE UserName = @Prefix + N'branch3') THEN 0 ELSE 1 END;

BEGIN TRAN;

/* ── ۱) نقش‌ها و گروه‌های تازه (Kind: 0 نقش، 1 گروه؛ AllowedScopeType: 0 سراسری، 1 شعبه، 2 شرکت) ── */
DECLARE @roles TABLE (Title VARCHAR(100) PRIMARY KEY, PersianTitle NVARCHAR(100), Kind INT, Scope TINYINT, Description NVARCHAR(300));
INSERT @roles VALUES
 ('company_secretary', N'منشی شرکت',          0, 2, N'کپی منابع انسانی شرکت، بدون حذف پرسنل و ثبت وام؛ با داشبورد'),
 ('auditor',           N'ناظر ستاد',          0, 0, N'فقط مشاهده: شرکت‌ها، پرسنل، وام‌ها، داشبورد، گزارش تغییرات و کاربران'),
 ('credit_team',       N'تیم اعتبارات شعب',   1, 1, N'کارشناسان اعتبارات شعب؛ پرسنل شرکت‌های شعبهٔ خود را هم می‌بینند'),
 ('hq_reports',        N'گزارش ستاد',         1, 0, N'خروجی اکسل داشبورد و گزارش تغییرات');

INSERT dbo.Role (Title, PersianTitle, IsActive, Description, CreatedAt, CreatedByPanelUserId, Kind, AllowedScopeType, IsSystem)
SELECT r.Title, r.PersianTitle, 1, r.Description, DATEADD(DAY, -40, @now), (SELECT Id FROM dbo.PanelUser WHERE UserName = @TemplateUserName),
       r.Kind, r.Scope, 0
FROM @roles r WHERE NOT EXISTS (SELECT 1 FROM dbo.Role x WHERE x.Title = r.Title);

DECLARE @roleKeys TABLE (Title VARCHAR(100), [Key] VARCHAR(150));
INSERT @roleKeys
SELECT 'company_secretary', m.PermissionKey
FROM dbo.Role src JOIN dbo.RolePanelMenu rm ON rm.RoleId = src.Id JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId
WHERE src.Title = 'company_hr' AND m.PermissionKey IS NOT NULL AND m.PermissionKey NOT IN ('facility.personnel.delete', 'facility.loans.create')
UNION SELECT 'company_secretary', 'facility.dashboard.view'
UNION SELECT 'auditor', k FROM (VALUES ('facility.companies.view'), ('facility.companies.documents.view'), ('facility.personnel.view'),
    ('facility.loans.view'), ('facility.loans.credit.view'), ('facility.dashboard.view'), ('facility.audit.view'),
    ('admin.users.read'), ('admin.roles.read'), ('admin.groups.read'), ('admin.audit.read')) v(k)
UNION SELECT 'credit_team', k FROM (VALUES ('facility.personnel.view'), ('facility.dashboard.view')) v(k)
UNION SELECT 'hq_reports', k FROM (VALUES ('facility.dashboard.export'), ('facility.audit.export')) v(k);

INSERT dbo.RolePanelMenu (RoleId, PanelMenuId)
SELECT r.Id, m.Id
FROM @roleKeys k JOIN dbo.Role r ON r.Title = k.Title JOIN dbo.PanelMenu m ON m.PermissionKey = k.[Key]
WHERE NOT EXISTS (SELECT 1 FROM dbo.RolePanelMenu x WHERE x.RoleId = r.Id AND x.PanelMenuId = m.Id);

/* ── ۲) کاربران (ترتیب ساخت ثابت: روی Identity توسعه شناسه‌ها ۸ تا ۱۸ می‌شوند، همان ثبت‌کننده‌های 03 Facility) ── */
DECLARE @users TABLE (o INT PRIMARY KEY, UserName NVARCHAR(50), FullName NVARCHAR(60), Code VARCHAR(10), BranchCode NVARCHAR(50),
                      BranchName NVARCHAR(100), RoleTitle VARCHAR(100), CompanyId VARCHAR(50), IsActive BIT, DaysAgo INT);
INSERT @users VALUES
 ( 1, N'branch3',        N'کارشناس شعبه تجریش',          '404', N'150004', N'شعبه تجریش',       'branch_user',       NULL,            1, 60),
 ( 2, N'branch.bazar2',  N'کارشناس اعتبارات شعبه بازار', '398', N'150002', N'شعبه بازار تهران', 'branch_user',       NULL,            1, 58),
 ( 3, N'manager.delta',  N'مدیر شرکت دلتا',              '511', N'150002', N'شعبه بازار تهران', 'company_manager',   @DeltaCompanyId, 1, 55),
 ( 4, N'hr.delta',       N'منابع انسانی دلتا',           '512', N'150002', N'شعبه بازار تهران', 'company_hr',        @DeltaCompanyId, 1, 55),
 ( 5, N'manager.zeta',   N'مدیر شرکت زتا',               '521', N'150004', N'شعبه تجریش',       'company_manager',   @ZetaCompanyId,  1, 50),
 ( 6, N'hr.zeta',        N'منابع انسانی زتا',            '522', N'150004', N'شعبه تجریش',       'company_hr',        @ZetaCompanyId,  1, 50),
 ( 7, N'secretary.alfa', N'منشی شرکت آلفا',              '504', N'150002', N'شعبه بازار تهران', 'company_secretary', @AlfaCompanyId,  1, 35),
 ( 8, N'hr.gamma',       N'منابع انسانی گاما',           '505', N'150003', N'شعبه ونک',         'company_hr',        @GammaCompanyId, 1, 30),
 ( 9, N'digital2',       N'کارشناس دوم شعبهٔ دیجیتال',   '003', N'150001', N'شعبهٔ دیجیتال',    'digital_branch',    NULL,            1, 25),
 (10, N'auditor',        N'ناظر ستاد',                   '005', N'150000', N'ستاد مرکزی',       'auditor',           NULL,            1, 20),
 (11, N'branch.old',     N'کارشناس سابق شعبه ونک',       '401', N'150003', N'شعبه ونک',         'branch_user',       NULL,            0, 90);
UPDATE @users SET UserName = @Prefix + UserName, Code = CASE WHEN @Prefix = N'' THEN Code ELSE 'T' + Code END;

DECLARE @o INT = 1, @personId INT, @name NVARCHAR(50);
WHILE @o <= (SELECT MAX(o) FROM @users)
BEGIN
    SELECT @name = UserName FROM @users WHERE o = @o;
    IF NOT EXISTS (SELECT 1 FROM dbo.PanelUser WHERE UserName = @name)
    BEGIN
        -- Person.MobileNumber یکتاست؛ شمارهٔ ساختگی 09990000xxx مثل 08
        SET @personId = (SELECT p.Id FROM dbo.Person p WHERE p.MobileNumber = '09990000' + RIGHT('00' + CAST(100 + @o AS VARCHAR(3)), 3)
                         AND NOT EXISTS (SELECT 1 FROM dbo.PanelUser pu WHERE pu.PersonId = p.Id));
        IF @personId IS NULL
        BEGIN
            INSERT dbo.Person (FirstName, LastName, NationalCode, MobileNumber, BirthDate, NationalCardSeries, CreationTime, IsVerified)
            SELECT LEFT(x.FullName, CHARINDEX(N' ', x.FullName + N' ') - 1), NULLIF(LTRIM(SUBSTRING(x.FullName, CHARINDEX(N' ', x.FullName + N' '), 60)), N''),
                   NULL, '09990000' + RIGHT('00' + CAST(100 + @o AS VARCHAR(3)), 3), NULL, N'', DATEADD(DAY, -x.DaysAgo, @now), NULL
            FROM @users x WHERE x.o = @o;
            SET @personId = SCOPE_IDENTITY();
        END;
        INSERT dbo.PanelUser (PersonId, UserName, PasswordHash, Email, IsActive, CreationTime, FullName, UserCode, BranchCode, BranchName, CompanyId)
        SELECT @personId, x.UserName, @hash, NULL, x.IsActive, DATEADD(DAY, -x.DaysAgo, @now), x.FullName, x.Code, x.BranchCode, x.BranchName,
               CASE WHEN r.AllowedScopeType = 2 THEN x.CompanyId END
        FROM @users x JOIN dbo.Role r ON r.Title = x.RoleTitle WHERE x.o = @o;
    END;
    SET @o += 1;
END;

INSERT dbo.PanelUserRole (PanelUserId, RoleId)
SELECT pu.Id, r.Id
FROM @users x JOIN dbo.PanelUser pu ON pu.UserName = x.UserName JOIN dbo.Role r ON r.Title = x.RoleTitle
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUserRole ur WHERE ur.PanelUserId = pu.Id AND ur.RoleId = r.Id);

-- اعضای گروه‌ها (هم‌دامنه با نقش اصلی‌شان؛ فقط کاربران تازه تا هفت کاربر 08 دقیقاً همان ماتریس سند بمانند)
INSERT dbo.PanelUserRole (PanelUserId, RoleId)
SELECT pu.Id, r.Id
FROM (VALUES (N'branch3', 'credit_team'), (N'branch.bazar2', 'credit_team'), (N'auditor', 'hq_reports'), (N'digital2', 'hq_reports')) g(UserName, RoleTitle)
JOIN dbo.PanelUser pu ON pu.UserName = @Prefix + g.UserName
JOIN dbo.Role r ON r.Title = g.RoleTitle
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUserRole ur WHERE ur.PanelUserId = pu.Id AND ur.RoleId = r.Id);

/* ── ۳) دسترسی جدای کاربر: 1 اعطا، 2 سلب ── */
MERGE dbo.PanelUserMenu AS t
USING (SELECT pu.Id AS PanelUserId, m.Id AS PanelMenuId, c.Effect
       FROM (VALUES (N'hr.delta', 'facility.loans.create', 2), (N'branch.bazar2', 'facility.companies.contract.cancel', 2),
                    (N'manager.zeta', 'facility.companies.view', 1), (N'digital2', 'facility.audit.export', 2)) c(UserName, [Key], Effect)
       JOIN dbo.PanelUser pu ON pu.UserName = @Prefix + c.UserName
       JOIN dbo.PanelMenu m ON m.PermissionKey = c.[Key]) AS s
ON t.PanelUserId = s.PanelUserId AND t.PanelMenuId = s.PanelMenuId
WHEN NOT MATCHED THEN INSERT (PanelUserId, PanelMenuId, Effect, CreatedAt, CreatedByPanelUserId)
     VALUES (s.PanelUserId, s.PanelMenuId, s.Effect, DATEADD(DAY, -15, @now), (SELECT Id FROM dbo.PanelUser WHERE UserName = @TemplateUserName));

/* ── ۴) لاگ امنیتی (فقط بار اول) ── */
IF @fresh = 1
BEGIN
    DECLARE @admin INT = (SELECT Id FROM dbo.PanelUser WHERE UserName = @Prefix + N'admin');
    IF @admin IS NULL SET @admin = (SELECT Id FROM dbo.PanelUser WHERE UserName = @TemplateUserName);
    DECLARE @ua NVARCHAR(300) = N'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/129.0 Safari/537.36';

    INSERT dbo.PanelSecurityAuditLog (Action, ActorPanelUserId, TargetType, TargetId, BeforeJson, AfterJson, Ip, UserAgent, CreatedAt)
    -- ساخت نقش‌ها
    SELECT 'Role.Created', @admin, 'Role', CAST(r.Id AS VARCHAR(50)), NULL,
           CONCAT(N'{"title":"', r.Title, N'","persianTitle":"', r.PersianTitle, N'","kind":', r.Kind, N',"allowedScopeType":', r.AllowedScopeType, N'}'),
           '10.0.12.5', @ua, DATEADD(DAY, -40, @now)
    FROM dbo.Role r JOIN @roles x ON x.Title = r.Title
    UNION ALL
    -- ساخت کاربران
    SELECT 'User.Created', @admin, 'PanelUser', CAST(pu.Id AS VARCHAR(50)), NULL,
           CONCAT(N'{"userName":"', pu.UserName, N'","fullName":"', pu.FullName, N'","role":"', x.RoleTitle, N'"}'),
           '10.0.12.5', @ua, DATEADD(DAY, -x.DaysAgo, @now)
    FROM @users x JOIN dbo.PanelUser pu ON pu.UserName = x.UserName
    UNION ALL
    -- دسترسی جدا
    SELECT 'User.OverridesChanged', @admin, 'PanelUser', CAST(o.PanelUserId AS VARCHAR(50)), N'{"overrides":[]}',
           CONCAT(N'{"overrides":[{"key":"', m.PermissionKey, N'","effect":', o.Effect, N'}]}'), '10.0.12.5', @ua, DATEADD(DAY, -15, @now)
    FROM dbo.PanelUserMenu o JOIN dbo.PanelMenu m ON m.Id = o.PanelMenuId JOIN dbo.PanelUser pu ON pu.Id = o.PanelUserId
    WHERE pu.UserName IN (SELECT UserName FROM @users)
    UNION ALL
    -- غیرفعال‌سازی
    SELECT 'User.Deactivated', @admin, 'PanelUser', CAST(pu.Id AS VARCHAR(50)), N'{"isActive":true}', N'{"isActive":false}', '10.0.12.5', @ua, DATEADD(DAY, -12, @now)
    FROM dbo.PanelUser pu WHERE pu.UserName = @Prefix + N'branch.old'
    UNION ALL
    SELECT 'User.SessionsRevoked', @admin, 'PanelUser', CAST(pu.Id AS VARCHAR(50)), NULL, NULL, '10.0.12.5', @ua, DATEADD(MINUTE, 1, DATEADD(DAY, -12, @now))
    FROM dbo.PanelUser pu WHERE pu.UserName = @Prefix + N'branch.old'
    UNION ALL
    -- تغییر ماتریس یک نقش
    SELECT 'Role.PermissionsChanged', @admin, 'Role', CAST(r.Id AS VARCHAR(50)), N'{"added":[],"removed":[]}', N'{"added":["facility.dashboard.view"],"removed":[]}',
           '10.0.12.5', @ua, DATEADD(DAY, -34, @now)
    FROM dbo.Role r WHERE r.Title = 'company_secretary'
    UNION ALL
    -- ورودهای موفق (ستون «آخرین ورود»)؛ هر کاربر فعال چند بار در هفتهٔ اخیر
    SELECT 'Login.Succeeded', pu.Id, 'PanelUser', CAST(pu.Id AS VARCHAR(50)), NULL, NULL,
           '10.0.' + CAST(10 + pu.Id % 20 AS VARCHAR(3)) + '.' + CAST(20 + d.n AS VARCHAR(3)), @ua,
           DATEADD(MINUTE, -(d.n * 1440 + (pu.Id * 37) % 600), @now)
    FROM dbo.PanelUser pu
    CROSS JOIN (VALUES (0), (1), (3), (6)) d(n)
    WHERE pu.IsActive = 1 AND (pu.UserName IN (SELECT UserName FROM @users)
          OR pu.UserName IN (SELECT @Prefix + v FROM (VALUES (N'admin'), (N'digital'), (N'branch'), (N'branch2'), (N'manager'), (N'hr.alfa'), (N'hr'), (N'manager3')) x(v)))
      AND NOT (pu.UserName = @Prefix + N'auditor' AND d.n < 3)
    UNION ALL
    -- ورودهای ناموفق
    SELECT 'Login.Failed', NULL, 'PanelUser', v.UserName, NULL, CONCAT(N'{"userName":"', v.UserName, N'"}'), v.Ip, @ua, DATEADD(MINUTE, -v.Minutes, @now)
    FROM (VALUES (@Prefix + N'branch.old', '10.0.31.7', 600), (@Prefix + N'branch.old', '10.0.31.7', 598), (N'unknown.user', '185.12.4.9', 300),
                 (@Prefix + N'hr.delta', '10.0.22.14', 2900)) v(UserName, Ip, Minutes);
END;

COMMIT;

/* ── گزارش ── */
SELECT pu.Id, pu.UserName AS [نام کاربری], pu.FullName AS [نام], STRING_AGG(r.PersianTitle, N'، ') AS [نقش و گروه],
       CASE WHEN pu.CompanyId IS NOT NULL THEN N'شرکت ' + pu.CompanyId WHEN MAX(r.AllowedScopeType) = 1 THEN N'شعبه ' + pu.BranchCode ELSE N'سراسری' END AS [دامنه],
       CASE pu.IsActive WHEN 1 THEN N'فعال' ELSE N'غیرفعال' END AS [وضعیت]
FROM @users x JOIN dbo.PanelUser pu ON pu.UserName = x.UserName
JOIN dbo.PanelUserRole ur ON ur.PanelUserId = pu.Id JOIN dbo.Role r ON r.Id = ur.RoleId
GROUP BY pu.Id, pu.UserName, pu.FullName, pu.CompanyId, pu.BranchCode, pu.IsActive
ORDER BY pu.Id;

PRINT N'08b انجام شد. رمز همهٔ کاربران تازه = رمز ' + @TemplateUserName;

/* =====================================================================
   پاک‌سازی — برای اجرا کامنت را بردارید (@Prefix را مثل بالا بگذارید)
   =====================================================================
DECLARE @Prefix NVARCHAR(10) = N'test.';
BEGIN TRAN;
DECLARE @ids TABLE (Id INT, PersonId INT);
INSERT @ids SELECT Id, PersonId FROM dbo.PanelUser
WHERE UserName IN (SELECT @Prefix + v FROM (VALUES (N'branch3'), (N'branch.bazar2'), (N'manager.delta'), (N'hr.delta'), (N'manager.zeta'), (N'hr.zeta'),
                                                  (N'secretary.alfa'), (N'hr.gamma'), (N'digital2'), (N'auditor'), (N'branch.old')) x(v));
DELETE FROM dbo.PanelUserRole WHERE PanelUserId IN (SELECT Id FROM @ids)
   OR RoleId IN (SELECT Id FROM dbo.Role WHERE Title IN ('company_secretary', 'auditor', 'credit_team', 'hq_reports'));
DELETE FROM dbo.PanelUser WHERE Id IN (SELECT Id FROM @ids);           -- PanelUserMenu با cascade
DELETE FROM dbo.Person WHERE Id IN (SELECT PersonId FROM @ids) AND MobileNumber LIKE '09990000___';
DELETE rm FROM dbo.RolePanelMenu rm JOIN dbo.Role r ON r.Id = rm.RoleId WHERE r.Title IN ('company_secretary', 'auditor', 'credit_team', 'hq_reports');
DELETE FROM dbo.Role WHERE Title IN ('company_secretary', 'auditor', 'credit_team', 'hq_reports');
COMMIT;
*/
