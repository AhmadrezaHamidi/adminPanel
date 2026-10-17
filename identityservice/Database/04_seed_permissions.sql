/* =====================================================================
   04 — Seed مجوزها، نقش‌های سیستمی و انتقال داده از RolePanelMenu
   ---------------------------------------------------------------------
   پیش‌نیاز: 02 و 03
   idempotent: اجرای دوباره چیزی را تکراری نمی‌کند و تغییرات ادمین را بازنویسی نمی‌کند.

   سه کار:
     A) کلیدهای ثابت مجوز ماژول مدیریت کاربران (AdminPermissionKeys در کد)
     B) هر منوی موجود ← یک مجوز «menu.{Id}» و انتقال RolePanelMenu ← RolePermission
        (دسترسی‌های فعلی دقیقاً حفظ می‌شود؛ هیچ کاربری دسترسی بیشتر یا کمتر نمی‌گیرد)
     C) پنج نقش سیستمی سند + اعطای مجوزهای Admin به نقش‌های فعلی «SuperAdmin» و «Admin»
        (همان رفتار فعلی [RequirePanelRole("SuperAdmin","Admin")])

   ⚠ نام نقش‌های ادمین فعلی را در بخش C چک کن.
   ===================================================================== */

SET XACT_ABORT ON;

IF OBJECT_ID('dbo.Permission') IS NULL OR OBJECT_ID('dbo.RolePermission') IS NULL
    THROW 50003, N'اول 03_new_tables.sql را اجرا کن.', 1;

BEGIN TRAN;

DECLARE @now DATETIME2(3) = SYSUTCDATETIME();

/* ---------------------------------------------------------------
   A) کلیدهای ثابت Admin
   --------------------------------------------------------------- */
DECLARE @perm TABLE ([Key] VARCHAR(150), ParentKey VARCHAR(150), Kind TINYINT, Title NVARCHAR(150), SortOrder INT);
INSERT @perm VALUES
 ('admin',                        NULL,           0, N'پنل مدیریت',                        0),
 ('admin.usermanagement',         'admin',        0, N'مدیریت کاربران',                    10),
 ('admin.permissions.read',       'admin.usermanagement', 1, N'مشاهدهٔ دسترسی‌ها',          11),
 ('admin.permissions.write',      'admin.usermanagement', 2, N'ویرایش دسترسی‌ها',           12),
 ('admin.roles.read',             'admin.usermanagement', 1, N'مشاهدهٔ نقش‌ها',             13),
 ('admin.roles.write',            'admin.usermanagement', 2, N'ایجاد و ویرایش نقش',         14),
 ('admin.groups.read',            'admin.usermanagement', 1, N'مشاهدهٔ گروه‌ها',            15),
 ('admin.groups.write',           'admin.usermanagement', 2, N'ایجاد و ویرایش گروه',        16),
 ('admin.users.read',             'admin.usermanagement', 1, N'مشاهدهٔ کاربران پنل',       17),
 ('admin.users.write',            'admin.usermanagement', 2, N'ایجاد، ویرایش و فعال‌سازی کاربر', 18),
 ('admin.users.assign',           'admin.usermanagement', 2, N'انتساب نقش و دسترسی به کاربر', 19),
 ('admin.users.reset-password',   'admin.usermanagement', 2, N'بازنشانی رمز کاربر',         20),
 ('admin.users.revoke-sessions',  'admin.usermanagement', 2, N'خروج اجباری کاربر',          21),
 ('admin.audit.read',             'admin.usermanagement', 1, N'مشاهدهٔ لاگ امنیتی',         22),
 ('admin.menus',                  'admin',        0, N'منوهای پنل (منتقل‌شده)',            90);

-- اول والدها، بعد فرزندها (دو دور کافی است چون عمق ۳ است)
DECLARE @pass INT = 0;
WHILE @pass < 3
BEGIN
    INSERT dbo.Permission ([Key], ServiceName, ParentId, Kind, Title, SortOrder, IsActive, CreatedAt)
    SELECT p.[Key], 'Admin', parent.Id, p.Kind, p.Title, p.SortOrder, 1, @now
    FROM @perm p
    LEFT JOIN dbo.Permission parent ON parent.[Key] = p.ParentKey
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Permission x WHERE x.[Key] = p.[Key])
      AND (p.ParentKey IS NULL OR parent.Id IS NOT NULL);
    SET @pass += 1;
END;

/* ---------------------------------------------------------------
   B) منوهای موجود ← مجوز «menu.{Id}» و انتقال RolePanelMenu
   --------------------------------------------------------------- */
DECLARE @menusRoot INT = (SELECT Id FROM dbo.Permission WHERE [Key] = 'admin.menus');

INSERT dbo.Permission ([Key], ServiceName, ParentId, Kind, Title, Description, SortOrder, IsActive, CreatedAt)
SELECT CONCAT('menu.', m.Id), 'Admin', @menusRoot, 1, LEFT(m.Title, 150), m.Description, m.Id, m.IsActive, @now
FROM dbo.PanelMenu m
WHERE NOT EXISTS (SELECT 1 FROM dbo.Permission p WHERE p.[Key] = CONCAT('menu.', m.Id));

-- هر منو به مجوز خودش اشاره کند (فقط اگر هنوز چیزی تنظیم نشده)
UPDATE m SET m.RequiredPermissionId = p.Id
FROM dbo.PanelMenu m
JOIN dbo.Permission p ON p.[Key] = CONCAT('menu.', m.Id)
WHERE m.RequiredPermissionId IS NULL;

-- RolePanelMenu ← RolePermission
INSERT dbo.RolePermission (RoleId, PermissionId, CreatedAt)
SELECT DISTINCT rpm.RoleId, p.Id, @now
FROM dbo.RolePanelMenu rpm
JOIN dbo.Permission p ON p.[Key] = CONCAT('menu.', rpm.PanelMenuId)
WHERE NOT EXISTS (SELECT 1 FROM dbo.RolePermission x WHERE x.RoleId = rpm.RoleId AND x.PermissionId = p.Id);

/* ---------------------------------------------------------------
   C) نقش‌ها
   AllowedScopeType: 0 = Global  1 = Branch  2 = Company
   --------------------------------------------------------------- */

-- C.1 نقش‌های ادمین فعلی: همهٔ مجوزهای Admin (رفتار فعلی RequirePanelRole("SuperAdmin","Admin"))
-- ⚠ اگر نام نقش‌های ادمین شما فرق دارد، این لیست را عوض کن.
DECLARE @legacyAdmins TABLE (Title NVARCHAR(100));
INSERT @legacyAdmins VALUES (N'SuperAdmin'), (N'Admin');

INSERT dbo.RolePermission (RoleId, PermissionId, CreatedAt)
SELECT r.Id, p.Id, @now
FROM dbo.Role r
JOIN @legacyAdmins a ON a.Title = r.Title
CROSS JOIN dbo.Permission p
WHERE p.ServiceName = 'Admin' AND p.Kind <> 0 AND p.[Key] LIKE 'admin.%'
  AND NOT EXISTS (SELECT 1 FROM dbo.RolePermission x WHERE x.RoleId = r.Id AND x.PermissionId = p.Id);

UPDATE r SET r.IsSystem = 1, r.AllowedScopeType = 0
FROM dbo.Role r JOIN @legacyAdmins a ON a.Title = r.Title;

-- C.2 پنج نقش سیستمی سند (اگر وجود ندارند)
DECLARE @roles TABLE (Title NVARCHAR(100), PersianTitle NVARCHAR(100), Scope TINYINT, Description NVARCHAR(500));
INSERT @roles VALUES
 (N'admin',           N'ادمین (مدیر سامانه)',  0, N'دسترسی کامل به همهٔ بخش‌ها و داده‌ها'),
 (N'digital_branch',  N'شعبهٔ دیجیتال',        0, N'مشاهدهٔ همهٔ بخش‌ها و داده‌ها؛ پیش‌فرض فقط مشاهده'),
 (N'branch_user',     N'کاربر شعبه',           1, N'مدیریت شرکت‌ها و تأیید اعتبارات شعبهٔ خود'),
 (N'company_manager', N'مدیر شرکت',            2, N'تأیید پرسنل و درخواست‌های وام شرکت خود'),
 (N'company_hr',      N'منابع انسانی شرکت',    2, N'معرفی پرسنل و ثبت اولیهٔ درخواست وام شرکت خود');

INSERT dbo.Role (Title, PersianTitle, IsActive, Description, CreatedAt, Kind, AllowedScopeType, IsSystem)
SELECT r.Title, r.PersianTitle, 1, r.Description, @now, 0, r.Scope, 1
FROM @roles r
WHERE NOT EXISTS (SELECT 1 FROM dbo.Role x WHERE x.Kind = 0 AND x.Title = r.Title);

-- admin: همهٔ مجوزهای Admin
INSERT dbo.RolePermission (RoleId, PermissionId, CreatedAt)
SELECT r.Id, p.Id, @now
FROM dbo.Role r CROSS JOIN dbo.Permission p
WHERE r.Kind = 0 AND r.Title = N'admin'
  AND p.ServiceName = 'Admin' AND p.Kind <> 0 AND p.[Key] LIKE 'admin.%'
  AND NOT EXISTS (SELECT 1 FROM dbo.RolePermission x WHERE x.RoleId = r.Id AND x.PermissionId = p.Id);

-- digital_branch: فقط مشاهدهٔ مدیریت کاربران (طبق US-C4)
INSERT dbo.RolePermission (RoleId, PermissionId, CreatedAt)
SELECT r.Id, p.Id, @now
FROM dbo.Role r CROSS JOIN dbo.Permission p
WHERE r.Kind = 0 AND r.Title = N'digital_branch'
  AND p.[Key] IN ('admin.permissions.read', 'admin.roles.read', 'admin.groups.read', 'admin.users.read', 'admin.audit.read')
  AND NOT EXISTS (SELECT 1 FROM dbo.RolePermission x WHERE x.RoleId = r.Id AND x.PermissionId = p.Id);

-- branch_user / company_manager / company_hr: مجوزهای Facility بعداً (کلیدهای Facility هنوز تعریف نشده‌اند)

/* ---------------------------------------------------------------
   گزارش
   --------------------------------------------------------------- */
SELECT N'مجوزها' AS [مورد], COUNT(*) AS [تعداد] FROM dbo.Permission
UNION ALL SELECT N'RolePanelMenu (قدیمی)', COUNT(*) FROM dbo.RolePanelMenu
UNION ALL SELECT N'RolePermission (جدید)', COUNT(*) FROM dbo.RolePermission
UNION ALL SELECT N'منوهای بدون مجوز', COUNT(*) FROM dbo.PanelMenu WHERE RequiredPermissionId IS NULL
UNION ALL SELECT N'نقش‌های سیستمی', COUNT(*) FROM dbo.Role WHERE IsSystem = 1;

-- کنترل: هر ردیف RolePanelMenu باید معادل در RolePermission داشته باشد (باید صفر باشد)
SELECT COUNT(*) AS [ردیف‌های منتقل‌نشده]
FROM dbo.RolePanelMenu rpm
WHERE NOT EXISTS (
    SELECT 1 FROM dbo.RolePermission rp
    JOIN dbo.Permission p ON p.Id = rp.PermissionId
    WHERE rp.RoleId = rpm.RoleId AND p.[Key] = CONCAT('menu.', rpm.PanelMenuId));

COMMIT;
PRINT N'04 انجام شد.';
