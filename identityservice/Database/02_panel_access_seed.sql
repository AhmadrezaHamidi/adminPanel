/* ============================================================================
   02_panel_access_seed.sql — کاتالوگ مجوز، ۵ نقش سند، ماتریس پیش‌فرض و کاربران تست
   ----------------------------------------------------------------------------
   بعد از 01 اجرا شود. چند بار اجرا شود همان نتیجه را می‌دهد.
   ⚠ کاربران تست (*.test) فقط برای دیتابیس توسعه است؛ روی عملیاتی بخش ۵ را اجرا نکنید.

   تب‌ها همان ردیف‌های موجود PanelMenu هستند (با Url)؛ کلید «مشاهده» در ActionName ردیف تب و
   سرویس‌های هر تب ردیف فرزند (ParentId = تب، IsInternalMenu = 1) با کلید خودشان.
   ============================================================================ */
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET NOCOUNT ON;
GO

/* ---------- ۱. تب‌ها: کلید مشاهده روی ردیف موجود (اگر نبود ساخته می‌شود) ---------- */
DECLARE @Tabs TABLE (Url VARCHAR(200), Title NVARCHAR(200), [Key] VARCHAR(50), Ord INT);
INSERT @Tabs VALUES
 ('/basic-info',       N'اطلاعات پایه طرح',  'facility.basic-info.view',       1),
 ('/companies',        N'مدیریت شرکت‌ها',    'facility.companies.view',        2),
 ('/personnel',        N'پرسنل شرکت',        'facility.personnel.view',        3),
 ('/loan-allocation',  N'تخصیص وام',         'facility.loans.view',            4),
 ('/manager-approval', N'تأیید مدیر شرکت',   'facility.manager-approval.view', 5),
 ('/credit-approval',  N'تأیید اعتبارات',    'facility.credit-approval.view',  6),
 ('/dashboard',        N'داشبورد مدیریتی',   'facility.dashboard.view',        7),
 ('/user-management',  N'مدیریت کاربران',    'admin.users.read',               8),
 ('/change-log',       N'گزارش تغییرات',     'facility.audit.view',            9);

INSERT dbo.PanelMenu (ParentId, Title, Url, ActionName, IsRootMenu, IsInternalMenu, CreationTime, IsActive)
SELECT NULL, t.Title, t.Url, t.[Key], 1, 0, GETDATE(), 1
FROM @Tabs t WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelMenu m WHERE m.Url = t.Url AND m.ParentId IS NULL);

UPDATE m SET m.ActionName = t.[Key]
FROM dbo.PanelMenu m JOIN @Tabs t ON t.Url = m.Url AND m.ParentId IS NULL
WHERE ISNULL(m.ActionName, '') <> t.[Key];

/* ---------- ۲. سرویس‌های هر تب (دکمه‌ها) ---------- */
DECLARE @Services TABLE (TabUrl VARCHAR(200), [Key] VARCHAR(50), Title NVARCHAR(200));
INSERT @Services VALUES
 ('/basic-info',       'facility.basic-info.edit',            N'ویرایش اطلاعات پایه'),
 ('/companies',        'facility.companies.create',           N'ثبت شرکت جدید'),
 ('/companies',        'facility.companies.edit',             N'ویرایش شرکت'),
 ('/companies',        'facility.companies.delete',           N'حذف شرکت'),
 ('/companies',        'facility.companies.balance.edit',     N'ثبت میانگین موجودی'),
 ('/companies',        'facility.companies.documents.view',   N'مشاهده/دانلود مستندات'),
 ('/companies',        'facility.companies.documents.upload', N'الصاق مستند'),
 ('/companies',        'facility.companies.documents.delete', N'حذف مستند'),
 ('/companies',        'facility.companies.contract.cancel',  N'لغو قرارداد'),
 ('/personnel',        'facility.personnel.create',           N'معرفی پرسنل'),
 ('/personnel',        'facility.personnel.edit',             N'ویرایش پرسنل'),
 ('/personnel',        'facility.personnel.delete',           N'حذف پرسنل'),
 ('/personnel',        'facility.personnel.upload',           N'آپلود اکسل پرسنل'),
 ('/personnel',        'facility.personnel.approve',          N'تأیید/رد افراد معرفی‌شده'),
 ('/loan-allocation',  'facility.loans.credit.view',          N'مشاهدهٔ اعتبار طرح‌ها'),
 ('/loan-allocation',  'facility.loans.create',               N'ثبت درخواست وام'),
 ('/loan-allocation',  'facility.loans.members.edit',         N'افزودن/حذف فرد'),
 ('/loan-allocation',  'facility.loans.cancel',               N'لغو درخواست'),
 ('/manager-approval', 'facility.manager-approval.approve',   N'تأیید مدیر شرکت'),
 ('/manager-approval', 'facility.manager-approval.reject',    N'رد مدیر شرکت'),
 ('/credit-approval',  'facility.credit-approval.approve',    N'تأیید اعتبارات'),
 ('/credit-approval',  'facility.credit-approval.reject',     N'رد اعتبارات'),
 ('/credit-approval',  'facility.credit-approval.stage',      N'مرحلهٔ پس از تأیید'),
 ('/credit-approval',  'facility.digital-approval.decide',    N'تأیید شعبهٔ دیجیتال'),
 ('/dashboard',        'facility.dashboard.export',           N'خروجی داشبورد'),
 ('/user-management',  'admin.users.write',                   N'تعریف/ویرایش کاربر'),
 ('/user-management',  'admin.roles.read',                    N'مشاهدهٔ نقش‌ها و ماتریس'),
 ('/user-management',  'admin.roles.write',                   N'تعریف نقش و اعطا/سلب دسترسی'),
 ('/change-log',       'facility.audit.export',               N'خروجی گزارش تغییرات'),
 ('/change-log',       'facility.audit.restore',              N'بازگردانی');

INSERT dbo.PanelMenu (ParentId, Title, Url, ActionName, IsRootMenu, IsInternalMenu, CreationTime, IsActive)
SELECT tab.Id, s.Title, NULL, s.[Key], 0, 1, GETDATE(), 1
FROM @Services s
JOIN dbo.PanelMenu tab ON tab.Url = s.TabUrl AND tab.ParentId IS NULL
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelMenu m WHERE m.ActionName = s.[Key]);

/* ---------- ۳. نقش‌های سند ---------- */
DECLARE @Roles TABLE (Title VARCHAR(100), PersianTitle NVARCHAR(200), Scope TINYINT);
INSERT @Roles VALUES
 ('admin',           N'ادمین (مدیر سامانه)', 0),
 ('digital_branch',  N'شعبهٔ دیجیتال',       0),
 ('branch_user',     N'کاربر شعبه',          1),
 ('company_manager', N'مدیر شرکت',           2),
 ('company_hr',      N'منابع انسانی شرکت',   2);

INSERT dbo.Role (Title, PersianTitle, IsActive, Description, CreatedAt, Kind, AllowedScopeType)
SELECT r.Title, r.PersianTitle, 1, N'نقش سند ماتریس دسترسی', SYSDATETIME(), 0, r.Scope
FROM @Roles r WHERE NOT EXISTS (SELECT 1 FROM dbo.Role x WHERE x.Title = r.Title);

UPDATE x SET x.AllowedScopeType = r.Scope, x.IsActive = 1
FROM dbo.Role x JOIN @Roles r ON r.Title = x.Title;

/* ---------- ۴. ماتریس پیش‌فرض سند (✓ و R = دارد، — = ندارد) ---------- */
DECLARE @Matrix TABLE (RoleTitle VARCHAR(100), [Key] VARCHAR(50));

-- ادمین: همه
INSERT @Matrix SELECT 'admin', m.ActionName FROM dbo.PanelMenu m
WHERE m.IsActive = 1 AND (m.ActionName LIKE 'facility.%' OR m.ActionName LIKE 'admin.%');

-- شعبهٔ دیجیتال: همه‌چیز فقط مشاهده، بجز «اطلاعات پایه»؛ تأیید شعبهٔ دیجیتال ✓؛ مدیریت کاربران فقط مشاهده (US-C4)
INSERT @Matrix VALUES
 ('digital_branch','facility.companies.view'), ('digital_branch','facility.companies.documents.view'),
 ('digital_branch','facility.personnel.view'),
 ('digital_branch','facility.loans.view'), ('digital_branch','facility.loans.credit.view'),
 ('digital_branch','facility.manager-approval.view'),
 ('digital_branch','facility.credit-approval.view'), ('digital_branch','facility.digital-approval.decide'),
 ('digital_branch','facility.dashboard.view'), ('digital_branch','facility.dashboard.export'),
 ('digital_branch','admin.users.read'), ('digital_branch','admin.roles.read'),
 ('digital_branch','admin.users.write'), ('digital_branch','admin.roles.write'),   -- ماتریس سند: «ویرایش/ افزودن/ غیرفعالسازی»
 ('digital_branch','facility.audit.view'), ('digital_branch','facility.audit.export');

-- کاربر شعبه: مدیریت شرکت‌ها، مشاهدهٔ اعتبار و درخواست‌ها، تأیید اعتبارات، داشبورد و گزارش (همه فقط شعبهٔ خودش)
INSERT @Matrix VALUES
 ('branch_user','facility.companies.view'), ('branch_user','facility.companies.create'), ('branch_user','facility.companies.edit'),
 ('branch_user','facility.companies.balance.edit'), ('branch_user','facility.companies.documents.view'),
 ('branch_user','facility.companies.documents.upload'), ('branch_user','facility.companies.contract.cancel'),
 ('branch_user','facility.loans.view'), ('branch_user','facility.loans.credit.view'),
 ('branch_user','facility.credit-approval.view'), ('branch_user','facility.credit-approval.approve'),
 ('branch_user','facility.credit-approval.reject'), ('branch_user','facility.credit-approval.stage'),
 ('branch_user','facility.dashboard.view'), ('branch_user','facility.dashboard.export'),
 ('branch_user','facility.audit.view'), ('branch_user','facility.audit.export');

-- مدیر شرکت: پرسنل (با تأیید)، تخصیص وام (با لغو)، تأیید مدیر، داشبورد و گزارش (فقط شرکت خودش)
INSERT @Matrix VALUES
 ('company_manager','facility.personnel.view'), ('company_manager','facility.personnel.create'),
 ('company_manager','facility.personnel.edit'), ('company_manager','facility.personnel.delete'),
 ('company_manager','facility.personnel.upload'), ('company_manager','facility.personnel.approve'),
 ('company_manager','facility.loans.view'), ('company_manager','facility.loans.credit.view'),
 ('company_manager','facility.loans.create'), ('company_manager','facility.loans.members.edit'),
 ('company_manager','facility.loans.cancel'),
 ('company_manager','facility.manager-approval.view'), ('company_manager','facility.manager-approval.approve'),
 ('company_manager','facility.manager-approval.reject'),
 ('company_manager','facility.dashboard.view'), ('company_manager','facility.dashboard.export'),
 ('company_manager','facility.audit.view');

-- منابع انسانی شرکت: معرفی پرسنل و ثبت اولیهٔ وام؛ بدون تأیید افراد، لغو، داشبورد و گزارش (معیار پرسنل ۵)
INSERT @Matrix VALUES
 ('company_hr','facility.personnel.view'), ('company_hr','facility.personnel.create'),
 ('company_hr','facility.personnel.edit'), ('company_hr','facility.personnel.delete'),
 ('company_hr','facility.personnel.upload'),
 ('company_hr','facility.loans.view'), ('company_hr','facility.loans.credit.view'),
 ('company_hr','facility.loans.create'), ('company_hr','facility.loans.members.edit');

-- هم‌سان‌سازی: فقط ردیف‌های کلیددار این ۵ نقش؛ منوهای قدیمی نقش‌ها دست نمی‌خورند
DELETE rm FROM dbo.RolePanelMenu rm
JOIN dbo.Role r ON r.Id = rm.RoleId
JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId
WHERE r.Title IN (SELECT Title FROM @Roles)
  AND (m.ActionName LIKE 'facility.%' OR m.ActionName LIKE 'admin.%')
  AND NOT EXISTS (SELECT 1 FROM @Matrix x WHERE x.RoleTitle = r.Title AND x.[Key] = m.ActionName);

INSERT dbo.RolePanelMenu (RoleId, PanelMenuId)
SELECT r.Id, m.Id
FROM @Matrix x
JOIN dbo.Role r ON r.Title = x.RoleTitle
JOIN dbo.PanelMenu m ON m.ActionName = x.[Key]
WHERE NOT EXISTS (SELECT 1 FROM dbo.RolePanelMenu e WHERE e.RoleId = r.Id AND e.PanelMenuId = m.Id);
GO

/* ---------- ۵. کاربران تست (فقط توسعه) ---------- */
-- رمز همهٔ کاربران تست = رمز این کاربر الگو (هش کپی می‌شود). اگر الگو نبود، ورود با این کاربران ممکن نیست
-- ولی تست‌های SQL (03) کار می‌کنند.
DECLARE @TemplateUserName NVARCHAR(100) = N'admin';   -- ⚠ یک کاربر پنل موجود
DECLARE @Hash VARCHAR(100) = ISNULL((SELECT TOP 1 PasswordHash FROM dbo.PanelUser WHERE UserName = @TemplateUserName), 'SET-PASSWORD-IN-PANEL');

DECLARE @Users TABLE (UserName NVARCHAR(100), FullName NVARCHAR(100), UserCode VARCHAR(20), RoleTitle VARCHAR(100),
                      BranchCode NVARCHAR(50), BranchName NVARCHAR(100), CompanyId VARCHAR(50), IsActive BIT, Mobile VARCHAR(11));
INSERT @Users VALUES
 (N'admin.test',    N'ادمین تست',            'T001', 'admin',           N'150000', N'ستاد مرکزی',       NULL, 1, '09120009001'),
 (N'digital.test',  N'شعبهٔ دیجیتال تست',    'T002', 'digital_branch',  N'150001', N'شعبهٔ دیجیتال',     NULL, 1, '09120009002'),
 (N'branch.test',   N'کاربر شعبه بازار',     'T003', 'branch_user',     N'150002', N'شعبه بازار تهران', NULL, 1, '09120009003'),
 (N'branch2.test',  N'کاربر شعبه ونک',       'T004', 'branch_user',     N'150003', N'شعبه ونک',         NULL, 1, '09120009004'),
 (N'manager.test',  N'مدیر شرکت آلفا',       'T005', 'company_manager', N'150002', N'شعبه بازار تهران', '1',  1, '09120009005'),
 (N'hr.test',       N'منابع انسانی آلفا',    'T006', 'company_hr',      N'150002', N'شعبه بازار تهران', '1',  1, '09120009006'),
 (N'manager3.test', N'مدیر شرکت گاما',       'T007', 'company_manager', N'150003', N'شعبه ونک',         '3',  1, '09120009007'),
 (N'inactive.test', N'کاربر غیرفعال',        'T008', 'branch_user',     N'150002', N'شعبه بازار تهران', NULL, 0, '09120009008'),
 (N'noscope.test',  N'کاربر شعبه بدون شعبه', 'T009', 'branch_user',     NULL,      NULL,               NULL, 1, '09120009009'),
 (N'hr2.test',      N'منابع انسانی محدود',   'T010', 'hr2.test:personal', N'150002', N'شعبه بازار تهران', '1', 1, '09120009010');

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

PRINT N'02_panel_access_seed: کاتالوگ، نقش‌ها، ماتریس و کاربران تست آماده است.';
