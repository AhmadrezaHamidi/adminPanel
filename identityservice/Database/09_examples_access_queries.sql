/* =====================================================================
   09 — نمونه Queryهای دسترسی (روی دیتابیس پر، بدون حذف داده)
   ---------------------------------------------------------------------
   هر بخش مستقل است: مقادیر DECLARE بالای همان بخش را عوض کنید و فقط همان بخش را اجرا کنید.
   بخش‌های ۱ تا ۴ فقط می‌خوانند. بخش‌های ۵ به بعد می‌نویسند و هرکدام در یک تراکنش‌اند.

   یادآوری مدل:
     مجوز          = ردیف PanelMenu با PermissionKey (تب = دیدن؛ IsInternalMenu = 1 = دکمه/سرویس)
     مجوز نقش      = RolePanelMenu
     دسترسی جدا    = PanelUserMenu (Effect: 1 اعطا، 2 سلب؛ سلب مقدم است)
     دامنه         = Role.AllowedScopeType (0 سراسری، 1 شعبه، 2 شرکت) با PanelUser.BranchCode یا PanelUser.CompanyId

   ⚠ تغییر مستقیم با SQL در «لاگ امنیتی» پنل ثبت نمی‌شود و حداکثر بعد از ۳۰ ثانیه (کش مجوز) اثر می‌کند.
     برای خروج فوری کاربر از دکمهٔ «خروج اجباری» پنل استفاده کنید (نشست در Redis است، نه دیتابیس).
     در عملیات روزمره همین کارها را از پنل انجام دهید؛ این فایل برای راه‌اندازی، بررسی و رفع اشکال است.
   ===================================================================== */

SET NOCOUNT ON;
GO

/* ─────────────────────────────────────────────────────────────────────
   ۱) کاتالوگ مجوز: تب‌ها و سرویس‌های هر تب
   ───────────────────────────────────────────────────────────────────── */
SELECT ISNULL(tab.Title, m.Title)               AS [تب],
       CASE WHEN m.IsInternalMenu = 1 THEN N'  └ ' + m.Title ELSE N'(دیدن تب)' END AS [مجوز],
       m.PermissionKey                          AS [کلید],
       m.Id                                     AS [PanelMenuId],
       m.IsActive                               AS [فعال]
FROM dbo.PanelMenu m
LEFT JOIN dbo.PanelMenu tab ON tab.Id = m.ParentId AND m.IsInternalMenu = 1
WHERE m.PermissionKey IS NOT NULL
ORDER BY ISNULL(tab.Id, m.Id), m.IsInternalMenu, m.Id;
GO

/* ─────────────────────────────────────────────────────────────────────
   ۲) مجوزهای هر نقش (ماتریس)
   ───────────────────────────────────────────────────────────────────── */
DECLARE @RoleTitle VARCHAR(100) = NULL;   -- مثلاً 'company_hr'؛ NULL = همهٔ نقش‌ها

SELECT r.PersianTitle AS [نقش], r.Title,
       CASE r.AllowedScopeType WHEN 0 THEN N'سراسری' WHEN 1 THEN N'شعبهٔ کاربر' ELSE N'شرکت کاربر' END AS [دامنه],
       m.PermissionKey AS [کلید], m.Title AS [عنوان]
FROM dbo.Role r
JOIN dbo.RolePanelMenu rm ON rm.RoleId = r.Id
JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId AND m.PermissionKey IS NOT NULL
WHERE @RoleTitle IS NULL OR r.Title = @RoleTitle
ORDER BY r.PersianTitle, m.Id;
GO

/* ─────────────────────────────────────────────────────────────────────
   ۳) دسترسی مؤثر یک کاربر = نقش‌ها ∪ اعطا − سلب، با دامنه
   ───────────────────────────────────────────────────────────────────── */
DECLARE @UserName NVARCHAR(50) = N'manager';   -- ⚠

;WITH u AS (
    SELECT pu.Id, pu.IsActive, pu.BranchCode, pu.CompanyId,
           (SELECT MIN(r.AllowedScopeType) FROM dbo.PanelUserRole ur JOIN dbo.Role r ON r.Id = ur.RoleId
            WHERE ur.PanelUserId = pu.Id AND r.IsActive = 1) AS ScopeType
    FROM dbo.PanelUser pu WHERE pu.UserName = @UserName
),
fromRoles AS (
    SELECT DISTINCT m.Id, m.PermissionKey, N'نقش: ' + r.PersianTitle AS Source
    FROM u JOIN dbo.PanelUserRole ur ON ur.PanelUserId = u.Id
    JOIN dbo.Role r ON r.Id = ur.RoleId AND r.IsActive = 1
    JOIN dbo.RolePanelMenu rm ON rm.RoleId = r.Id
    JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId AND m.PermissionKey IS NOT NULL AND m.IsActive = 1
),
allows AS (
    SELECT m.Id, m.PermissionKey, N'اعطای جدا' AS Source
    FROM u JOIN dbo.PanelUserMenu o ON o.PanelUserId = u.Id AND o.Effect = 1
    JOIN dbo.PanelMenu m ON m.Id = o.PanelMenuId AND m.IsActive = 1
),
denies AS (
    SELECT o.PanelMenuId FROM u JOIN dbo.PanelUserMenu o ON o.PanelUserId = u.Id AND o.Effect = 2
)
SELECT g.PermissionKey AS [کلید], g.Source AS [منبع],
       CASE u.ScopeType WHEN 0 THEN N'سراسری' WHEN 1 THEN N'شعبه ' + u.BranchCode WHEN 2 THEN N'شرکت ' + u.CompanyId END AS [دامنه]
FROM (SELECT * FROM fromRoles UNION SELECT * FROM allows) g
CROSS JOIN u
WHERE u.IsActive = 1 AND u.ScopeType IS NOT NULL
  AND g.Id NOT IN (SELECT PanelMenuId FROM denies)
ORDER BY g.PermissionKey;

SELECT m.PermissionKey AS [سلب‌شده برای این کاربر]
FROM dbo.PanelUser pu JOIN dbo.PanelUserMenu o ON o.PanelUserId = pu.Id AND o.Effect = 2
JOIN dbo.PanelMenu m ON m.Id = o.PanelMenuId
WHERE pu.UserName = @UserName;
GO

/* ─────────────────────────────────────────────────────────────────────
   ۴) چه کسانی یک مجوز را دارند (از نقش یا اعطای جدا، منهای سلب)
   ───────────────────────────────────────────────────────────────────── */
DECLARE @Key VARCHAR(150) = 'facility.credit-approval.approve';   -- ⚠

SELECT DISTINCT pu.UserName AS [نام کاربری], pu.FullName AS [نام],
       CASE r.AllowedScopeType WHEN 0 THEN N'سراسری' WHEN 1 THEN N'شعبه ' + pu.BranchCode ELSE N'شرکت ' + pu.CompanyId END AS [دامنه]
FROM dbo.PanelUser pu
JOIN dbo.PanelUserRole ur ON ur.PanelUserId = pu.Id
JOIN dbo.Role r ON r.Id = ur.RoleId AND r.IsActive = 1
JOIN dbo.PanelMenu m ON m.PermissionKey = @Key AND m.IsActive = 1
WHERE pu.IsActive = 1
  AND (EXISTS (SELECT 1 FROM dbo.RolePanelMenu rm WHERE rm.RoleId = r.Id AND rm.PanelMenuId = m.Id)
       OR EXISTS (SELECT 1 FROM dbo.PanelUserMenu o WHERE o.PanelUserId = pu.Id AND o.PanelMenuId = m.Id AND o.Effect = 1))
  AND NOT EXISTS (SELECT 1 FROM dbo.PanelUserMenu o WHERE o.PanelUserId = pu.Id AND o.PanelMenuId = m.Id AND o.Effect = 2)
ORDER BY 1;
GO

/* ─────────────────────────────────────────────────────────────────────
   ۵) نقش «منشی» با دسترسی‌های منابع انسانی شرکت
      مجوزها از نقش company_hr کپی می‌شوند، بعد @Remove برداشته و @Add اضافه می‌شود.
      دامنه: شرکت (هر منشی فقط شرکت خودش).
   ───────────────────────────────────────────────────────────────────── */
SET XACT_ABORT ON;
DECLARE @NewTitle        VARCHAR(100)  = 'company_secretary';   -- ⚠ یکتا (Role.Title)
DECLARE @NewPersianTitle NVARCHAR(100) = N'منشی شرکت';          -- ⚠ یکتا (Role.PersianTitle)
DECLARE @CopyFrom        VARCHAR(100)  = 'company_hr';
DECLARE @Remove TABLE ([Key] VARCHAR(150));
INSERT @Remove VALUES ('facility.personnel.delete'), ('facility.loans.create');   -- ⚠ منشی حذف پرسنل و ثبت وام ندارد
DECLARE @Add TABLE ([Key] VARCHAR(150));
INSERT @Add VALUES ('facility.dashboard.view');                                     -- ⚠ ولی داشبورد را می‌بیند

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE Title = @NewTitle)
    INSERT dbo.Role (Title, PersianTitle, IsActive, Description, CreatedAt, Kind, AllowedScopeType, IsSystem)
    SELECT @NewTitle, @NewPersianTitle, 1, N'کپی از ' + PersianTitle, SYSUTCDATETIME(), 0, AllowedScopeType, 0
    FROM dbo.Role WHERE Title = @CopyFrom;

DECLARE @roleId INT = (SELECT Id FROM dbo.Role WHERE Title = @NewTitle);

INSERT dbo.RolePanelMenu (RoleId, PanelMenuId)
SELECT @roleId, rm.PanelMenuId
FROM dbo.Role src
JOIN dbo.RolePanelMenu rm ON rm.RoleId = src.Id
JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId AND m.PermissionKey IS NOT NULL
WHERE src.Title = @CopyFrom
  AND m.PermissionKey NOT IN (SELECT [Key] FROM @Remove)
  AND NOT EXISTS (SELECT 1 FROM dbo.RolePanelMenu x WHERE x.RoleId = @roleId AND x.PanelMenuId = rm.PanelMenuId)
UNION
SELECT @roleId, m.Id
FROM dbo.PanelMenu m JOIN @Add a ON a.[Key] = m.PermissionKey
WHERE NOT EXISTS (SELECT 1 FROM dbo.RolePanelMenu x WHERE x.RoleId = @roleId AND x.PanelMenuId = m.Id);

DELETE rm FROM dbo.RolePanelMenu rm
JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId
WHERE rm.RoleId = @roleId AND m.PermissionKey IN (SELECT [Key] FROM @Remove);

COMMIT;

SELECT r.PersianTitle AS [نقش], m.PermissionKey AS [کلید]
FROM dbo.Role r JOIN dbo.RolePanelMenu rm ON rm.RoleId = r.Id JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId
WHERE r.Id = @roleId ORDER BY m.Id;
GO

/* ─────────────────────────────────────────────────────────────────────
   ۶) کاربر تازه با یک نقش (مثلاً منشی شرکت آلفا)
      رمز: هش رمز @TemplateUserName کپی می‌شود (الگوریتم هش در OmidBank.Common است)؛
      بعد از ساخت، از پنل «بازنشانی رمز» بزنید. ساختن از خود پنل (افزودن کاربر) راه اصلی است.
   ───────────────────────────────────────────────────────────────────── */
SET XACT_ABORT ON;
DECLARE @UserName2  NVARCHAR(50)  = N'secretary.alfa';     -- ⚠
DECLARE @FullName   NVARCHAR(60)  = N'منشی شرکت آلفا';     -- ⚠
DECLARE @UserCode   VARCHAR(20)   = 'SEC001';               -- ⚠ یکتا
DECLARE @BranchCode NVARCHAR(50)  = N'150002';              -- ⚠
DECLARE @BranchName NVARCHAR(100) = N'شعبه بازار تهران';    -- ⚠
DECLARE @CompanyId  VARCHAR(50)   = '1';                    -- ⚠ فقط برای نقش شرکت؛ برای نقش سراسری/شعبه NULL
DECLARE @RoleTitle2 VARCHAR(100)  = 'company_secretary';    -- ⚠
DECLARE @TemplateUserName NVARCHAR(50) = N'admin';          -- ⚠

DECLARE @scope TINYINT = (SELECT AllowedScopeType FROM dbo.Role WHERE Title = @RoleTitle2);
IF @scope IS NULL THROW 50901, N'نقش پیدا نشد.', 1;
IF @scope = 2 AND @CompanyId IS NULL THROW 50902, N'برای نقش شرکت، @CompanyId لازم است.', 1;
IF @scope = 1 AND @BranchCode IS NULL THROW 50903, N'برای نقش شعبه، @BranchCode لازم است.', 1;

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM dbo.PanelUser WHERE UserName = @UserName2)
BEGIN
    -- Person.MobileNumber یکتاست؛ مثل پنل یک شناسهٔ غیرموبایل «P...» گذاشته می‌شود
    INSERT dbo.Person (FirstName, LastName, NationalCode, MobileNumber, BirthDate, NationalCardSeries, CreationTime, IsVerified)
    VALUES (LEFT(@FullName, CHARINDEX(N' ', @FullName + N' ') - 1), NULLIF(LTRIM(SUBSTRING(@FullName, CHARINDEX(N' ', @FullName + N' '), 60)), N''),
            NULL, 'P' + RIGHT('0000000000' + CAST(ABS(CHECKSUM(NEWID())) AS VARCHAR(10)), 10), NULL, N'', GETDATE(), NULL);

    INSERT dbo.PanelUser (PersonId, UserName, PasswordHash, Email, IsActive, CreationTime, FullName, UserCode, BranchCode, BranchName, CompanyId)
    SELECT SCOPE_IDENTITY(), LOWER(@UserName2), t.PasswordHash, NULL, 1, GETDATE(), @FullName, @UserCode, @BranchCode, @BranchName,
           CASE WHEN @scope = 2 THEN @CompanyId END
    FROM dbo.PanelUser t WHERE t.UserName = @TemplateUserName;
END;

INSERT dbo.PanelUserRole (PanelUserId, RoleId)
SELECT pu.Id, r.Id FROM dbo.PanelUser pu CROSS JOIN dbo.Role r
WHERE pu.UserName = @UserName2 AND r.Title = @RoleTitle2
  AND NOT EXISTS (SELECT 1 FROM dbo.PanelUserRole x WHERE x.PanelUserId = pu.Id AND x.RoleId = r.Id);

COMMIT;
GO

/* ─────────────────────────────────────────────────────────────────────
   ۷) دسترسی جدا برای یک کاربر: اعطا (1) یا سلب (2)
      مثال: منابع انسانی آلفا داشبورد را هم ببیند ولی پرسنل را حذف نکند.
   ───────────────────────────────────────────────────────────────────── */
SET XACT_ABORT ON;
DECLARE @UserName3 NVARCHAR(50) = N'hr.alfa';   -- ⚠
DECLARE @Changes TABLE ([Key] VARCHAR(150), Effect TINYINT);
INSERT @Changes VALUES ('facility.dashboard.view', 1), ('facility.personnel.delete', 2);   -- ⚠

BEGIN TRAN;
MERGE dbo.PanelUserMenu AS t
USING (SELECT pu.Id AS PanelUserId, m.Id AS PanelMenuId, c.Effect
       FROM @Changes c JOIN dbo.PanelMenu m ON m.PermissionKey = c.[Key]
       CROSS JOIN dbo.PanelUser pu WHERE pu.UserName = @UserName3) AS s
ON t.PanelUserId = s.PanelUserId AND t.PanelMenuId = s.PanelMenuId
WHEN MATCHED AND t.Effect <> s.Effect THEN UPDATE SET Effect = s.Effect
WHEN NOT MATCHED THEN INSERT (PanelUserId, PanelMenuId, Effect) VALUES (s.PanelUserId, s.PanelMenuId, s.Effect);
COMMIT;

SELECT pu.UserName, m.PermissionKey, CASE o.Effect WHEN 1 THEN N'اعطا' ELSE N'سلب' END AS [اثر]
FROM dbo.PanelUserMenu o JOIN dbo.PanelUser pu ON pu.Id = o.PanelUserId JOIN dbo.PanelMenu m ON m.Id = o.PanelMenuId
WHERE pu.UserName = @UserName3;
GO

/* ─────────────────────────────────────────────────────────────────────
   ۸) برگرداندن یک دسترسی جدا به «طبق نقش»
   ───────────────────────────────────────────────────────────────────── */
DECLARE @UserName4 NVARCHAR(50) = N'hr.alfa';                    -- ⚠
DECLARE @Key4      VARCHAR(150) = 'facility.personnel.delete';    -- ⚠

DELETE o FROM dbo.PanelUserMenu o
JOIN dbo.PanelUser pu ON pu.Id = o.PanelUserId
JOIN dbo.PanelMenu m ON m.Id = o.PanelMenuId
WHERE pu.UserName = @UserName4 AND m.PermissionKey = @Key4;
GO

/* ─────────────────────────────────────────────────────────────────────
   ۹) دادن یا گرفتن یک مجوز از یک نقش (یک خانهٔ ماتریس)
   ───────────────────────────────────────────────────────────────────── */
DECLARE @RoleTitle5 VARCHAR(100) = 'digital_branch';                  -- ⚠
DECLARE @Key5       VARCHAR(150) = 'facility.credit-approval.approve'; -- ⚠
DECLARE @Grant      BIT = 1;                                           -- ⚠ 1 دادن، 0 گرفتن

IF @Grant = 1
    INSERT dbo.RolePanelMenu (RoleId, PanelMenuId)
    SELECT r.Id, m.Id FROM dbo.Role r CROSS JOIN dbo.PanelMenu m
    WHERE r.Title = @RoleTitle5 AND m.PermissionKey = @Key5
      AND NOT EXISTS (SELECT 1 FROM dbo.RolePanelMenu x WHERE x.RoleId = r.Id AND x.PanelMenuId = m.Id);
ELSE
    DELETE rm FROM dbo.RolePanelMenu rm
    JOIN dbo.Role r ON r.Id = rm.RoleId JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId
    WHERE r.Title = @RoleTitle5 AND m.PermissionKey = @Key5;
GO

/* ─────────────────────────────────────────────────────────────────────
   ۱۰) تغییر شعبه یا شرکت کاربر (یعنی تغییر دامنهٔ داده‌اش)
   ───────────────────────────────────────────────────────────────────── */
DECLARE @UserName6  NVARCHAR(50)  = N'branch2';   -- ⚠
DECLARE @NewBranch  NVARCHAR(50)  = N'150004';    -- ⚠ NULL = بدون تغییر
DECLARE @NewBranchName NVARCHAR(100) = N'شعبه تجریش';
DECLARE @NewCompany VARCHAR(50)   = NULL;         -- ⚠ فقط برای کاربر نقش شرکت؛ NULL = بدون تغییر

UPDATE dbo.PanelUser
SET BranchCode = ISNULL(@NewBranch, BranchCode),
    BranchName = CASE WHEN @NewBranch IS NULL THEN BranchName ELSE @NewBranchName END,
    CompanyId  = ISNULL(@NewCompany, CompanyId)
WHERE UserName = @UserName6;
GO

/* ─────────────────────────────────────────────────────────────────────
   ۱۱) غیرفعال یا فعال کردن کاربر
   ───────────────────────────────────────────────────────────────────── */
DECLARE @UserName7 NVARCHAR(50) = N'secretary.alfa';   -- ⚠
DECLARE @Active    BIT = 0;                             -- ⚠

UPDATE dbo.PanelUser SET IsActive = @Active WHERE UserName = @UserName7;
GO
