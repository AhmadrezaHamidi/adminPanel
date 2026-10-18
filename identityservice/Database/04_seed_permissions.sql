/* =====================================================================
   04 — تب‌های پنل، کاتالوگ مجوز «مدیریت کاربران» و نقش‌ها
   ---------------------------------------------------------------------
   مجوز = ردیف PanelMenu با PermissionKey (جدول مجوز جدایی ساخته نمی‌شود):
     تب      ← ردیف نمایشی (IsInternalMenu = 0)، کلیدش مجوز «دیدن» همان تب است
     سرویس   ← ردیف فرزند همان تب با IsInternalMenu = 1 (دکمه/عملیات)
   ماتریس نقش × مجوز همان RolePanelMenu است.

   سه کار:
     A) نُه تب سند: اگر ردیفی با همان Url هست کلید می‌گیرد، وگرنه ساخته می‌شود  ← ⚠ @tabs را با Url منوهای خودت تطبیق بده
     B) سرویس‌های تب «مدیریت کاربران» (AdminPermissionKeys در کد)
     C) پنج نقش سیستمی سند + دسترسی مدیریت کاربران برای ادمین، شعبهٔ دیجیتال و نقش‌های ادمین فعلی
   منوها و نقش‌های فعلی پروژه دست نمی‌خورند؛ فقط ردیف اضافه می‌شود. idempotent.
   پیش‌نیاز: 02 و 03
   ===================================================================== */

SET XACT_ABORT ON;
SET NOCOUNT ON;

IF COL_LENGTH('dbo.PanelMenu', 'PermissionKey') IS NULL OR OBJECT_ID('dbo.PanelUserMenu') IS NULL
    THROW 50401, N'اول 02 و 03 را اجرا کن.', 1;

BEGIN TRAN;

DECLARE @now DATETIME = GETDATE();

/* ---------------------------------------------------------------
   A) تب‌ها — به ترتیب سند (ترتیب منو = ترتیب Id)
   --------------------------------------------------------------- */
DECLARE @tabs TABLE (Ord INT, Url VARCHAR(200), [Key] VARCHAR(150), Title NVARCHAR(100), EnTitle VARCHAR(100), IconName VARCHAR(50));
INSERT @tabs VALUES
 (1, '/basic-info',       'facility.basic-info.view',       N'اطلاعات پایه طرح', 'BasicInfo',       'settings'),
 (2, '/companies',        'facility.companies.view',        N'مدیریت شرکت‌ها',   'Companies',       'building'),
 (3, '/personnel',        'facility.personnel.view',        N'پرسنل شرکت',       'Personnel',       'users'),
 (4, '/loan-allocation',  'facility.loans.view',            N'تخصیص وام',        'LoanAllocation',  'wallet'),
 (5, '/manager-approval', 'facility.manager-approval.view', N'تأیید مدیر شرکت',  'ManagerApproval', 'check'),
 (6, '/credit-approval',  'facility.credit-approval.view',  N'تأیید اعتبارات',   'CreditApproval',  'check-double'),
 (7, '/dashboard',        'facility.dashboard.view',        N'داشبورد مدیریتی',  'Dashboard',       'chart'),
 (8, '/user-management',  'admin.users.read',               N'مدیریت کاربران',   'UserManagement',  'user-shield'),
 (9, '/change-log',       'facility.audit.view',            N'گزارش تغییرات',    'ChangeLog',       'history');

-- ردیف فعلی با همان Url (اولین ردیف بدون کلید) فقط کلید می‌گیرد؛ عنوان و آیکونش دست نمی‌خورد
UPDATE m SET m.PermissionKey = t.[Key]
FROM dbo.PanelMenu m
JOIN @tabs t ON t.Url = m.Url
WHERE m.PermissionKey IS NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.PanelMenu x WHERE x.PermissionKey = t.[Key])
  AND m.Id = (SELECT MIN(y.Id) FROM dbo.PanelMenu y WHERE y.Url = t.Url AND y.PermissionKey IS NULL);

INSERT dbo.PanelMenu (ParentId, Title, EnTitle, Url, IconName, IsRootMenu, IsInternalMenu, CreationTime, IsActive, PermissionKey)
SELECT NULL, t.Title, t.EnTitle, t.Url, t.IconName, 1, 0, @now, 1, t.[Key]
FROM @tabs t
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelMenu x WHERE x.PermissionKey = t.[Key])
ORDER BY t.Ord;

/* ---------------------------------------------------------------
   B) سرویس‌های تب «مدیریت کاربران»
   --------------------------------------------------------------- */
DECLARE @svc TABLE (Ord INT, [Key] VARCHAR(150), Title NVARCHAR(100));
INSERT @svc VALUES
 (1,  'admin.permissions.read',      N'مشاهدهٔ دسترسی‌ها'),
 (2,  'admin.permissions.write',     N'ویرایش دسترسی‌ها'),
 (3,  'admin.roles.read',            N'مشاهدهٔ نقش‌ها'),
 (4,  'admin.roles.write',           N'ایجاد و ویرایش نقش'),
 (5,  'admin.groups.read',           N'مشاهدهٔ گروه‌ها'),
 (6,  'admin.groups.write',          N'ایجاد و ویرایش گروه'),
 (7,  'admin.users.write',           N'ایجاد، ویرایش و فعال‌سازی کاربر'),
 (8,  'admin.users.assign',          N'انتساب نقش و دسترسی به کاربر'),
 (9,  'admin.users.reset-password',  N'بازنشانی رمز کاربر'),
 (10, 'admin.users.revoke-sessions', N'خروج اجباری کاربر'),
 (11, 'admin.audit.read',            N'مشاهدهٔ لاگ امنیتی');

DECLARE @userTab INT = (SELECT Id FROM dbo.PanelMenu WHERE PermissionKey = 'admin.users.read');

INSERT dbo.PanelMenu (ParentId, Title, IsRootMenu, IsInternalMenu, CreationTime, IsActive, PermissionKey)
SELECT @userTab, s.Title, 0, 1, @now, 1, s.[Key]
FROM @svc s
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelMenu x WHERE x.PermissionKey = s.[Key])
ORDER BY s.Ord;

/* ---------------------------------------------------------------
   C) نقش‌ها — AllowedScopeType: 0 سراسری، 1 شعبهٔ کاربر، 2 شرکت کاربر
   ⚠ PersianTitle در Base یکتاست؛ اگر نقشی با همین عنوان فارسی دارید، عنوان را اینجا عوض کنید.
   --------------------------------------------------------------- */
DECLARE @roles TABLE (Title VARCHAR(100), PersianTitle NVARCHAR(100), Scope TINYINT, Description NVARCHAR(500));
INSERT @roles VALUES
 ('admin',           N'ادمین (مدیر سامانه)',  0, N'دسترسی کامل به همهٔ بخش‌ها و داده‌ها'),
 ('digital_branch',  N'شعبهٔ دیجیتال',        0, N'مشاهدهٔ همهٔ بخش‌ها و داده‌ها؛ پیش‌فرض فقط مشاهده'),
 ('branch_user',     N'کاربر شعبه',           1, N'مدیریت شرکت‌ها و تأیید اعتبارات شعبهٔ خود'),
 ('company_manager', N'مدیر شرکت',            2, N'تأیید پرسنل و درخواست‌های وام شرکت خود'),
 ('company_hr',      N'منابع انسانی شرکت',    2, N'معرفی پرسنل و ثبت اولیهٔ درخواست وام شرکت خود');

INSERT dbo.Role (Title, PersianTitle, IsActive, Description, CreatedAt, Kind, AllowedScopeType, IsSystem)
SELECT r.Title, r.PersianTitle, 1, r.Description, SYSUTCDATETIME(), 0, r.Scope, 1
FROM @roles r
WHERE NOT EXISTS (SELECT 1 FROM dbo.Role x WHERE x.Title = r.Title);

UPDATE x SET x.IsSystem = 1, x.AllowedScopeType = r.Scope
FROM dbo.Role x JOIN @roles r ON r.Title = x.Title
WHERE x.IsSystem = 0;

-- نقش‌های ادمین فعلی پروژه (همان [RequirePanelRole("SuperAdmin","Admin")]): سراسری و محافظت‌شده
-- ⚠ نام نقش‌های ادمین فعلی را چک کن.
DECLARE @legacyAdmins TABLE (Title VARCHAR(100));
INSERT @legacyAdmins VALUES ('SuperAdmin'), ('Admin');

UPDATE r SET r.IsSystem = 1, r.AllowedScopeType = 0
FROM dbo.Role r JOIN @legacyAdmins a ON a.Title = r.Title;

-- ادمین سند و نقش‌های ادمین فعلی: همهٔ مجوزهای مدیریت کاربران
-- شعبهٔ دیجیتال: فقط مشاهده
;WITH grants AS (
    SELECT r.Id AS RoleId, m.Id AS PanelMenuId
    FROM dbo.Role r
    JOIN dbo.PanelMenu m ON m.PermissionKey LIKE 'admin.%'
    WHERE r.Title = 'admin' OR r.Title IN (SELECT Title FROM @legacyAdmins)
    UNION
    SELECT r.Id, m.Id
    FROM dbo.Role r
    JOIN dbo.PanelMenu m ON m.PermissionKey IN ('admin.users.read', 'admin.permissions.read', 'admin.roles.read',
                                                'admin.groups.read', 'admin.audit.read')
    WHERE r.Title = 'digital_branch'
)
INSERT dbo.RolePanelMenu (RoleId, PanelMenuId)
SELECT g.RoleId, g.PanelMenuId
FROM grants g
WHERE NOT EXISTS (SELECT 1 FROM dbo.RolePanelMenu x WHERE x.RoleId = g.RoleId AND x.PanelMenuId = g.PanelMenuId);

/* ---------------------------------------------------------------
   گزارش
   --------------------------------------------------------------- */
SELECT N'تب‌های کلیددار' AS [مورد], COUNT(*) AS [تعداد] FROM dbo.PanelMenu WHERE PermissionKey IS NOT NULL AND IsInternalMenu = 0
UNION ALL SELECT N'سرویس‌های مدیریت کاربران', COUNT(*) FROM dbo.PanelMenu WHERE PermissionKey LIKE 'admin.%' AND IsInternalMenu = 1
UNION ALL SELECT N'منوهای فعلی بدون کلید (دست‌نخورده)', COUNT(*) FROM dbo.PanelMenu WHERE PermissionKey IS NULL
UNION ALL SELECT N'نقش‌های سیستمی', COUNT(*) FROM dbo.Role WHERE IsSystem = 1;

COMMIT;
PRINT N'04 انجام شد.';
