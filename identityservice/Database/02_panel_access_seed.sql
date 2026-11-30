/* ============================================================================
   02_panel_access_seed.sql — کاتالوگ مجوز، ۵ نقش سند و ماتریس پیش‌فرض (قابل اجرا روی دیتابیس بانک)
   ----------------------------------------------------------------------------
   بعد از 01 اجرا شود. چند بار اجرا شود همان نتیجه را می‌دهد.
   کاربران تست (*.test) در 02b_panel_access_test_users.sql هستند (فقط توسعه/تست).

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
FROM @Tabs t WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelMenu m WHERE m.Url = t.Url AND m.ParentId IS NULL)
  AND NOT EXISTS (SELECT 1 FROM dbo.PanelMenu m WHERE m.ActionName = t.[Key]);

UPDATE m SET m.ActionName = t.[Key]
FROM dbo.PanelMenu m JOIN @Tabs t ON t.Url = m.Url AND m.ParentId IS NULL
WHERE ISNULL(m.ActionName, '') <> t.[Key];

/* ---------- ۱-ب. منوهای فعلی فرانت (عملیات اعتباری) ----------
   فرانت پنل منوهای خودش را دارد (/base-info، /facility/... با گروه‌های تنظیمات، مدیریت، عملیات اعتباری،
   گزارش و کنترل). اگر آن ردیف هست، ردیف کلید «مشاهده» زیرمنوی داخلی همان ردیف می‌شود (Url خالی،
   IsInternalMenu = 1) تا منوی فرانت دست نخورد و تب تکراری با Url ناشناخته نشان داده نشود. */
DECLARE @Legacy TABLE ([Key] VARCHAR(50), Url VARCHAR(200), Id INT NULL);
INSERT @Legacy ([Key], Url) VALUES
 ('facility.basic-info.view',       '/base-info'),
 ('facility.companies.view',        '/facility/management-companies'),
 ('facility.personnel.view',        '/facility/personnel'),
 ('facility.loans.view',            '/facility/loan-allocation'),
 ('facility.manager-approval.view', '/manager-approve'),
 ('facility.credit-approval.view',  '/facility/credit-approval'),
 ('facility.dashboard.view',        '/facility/management-dashboard'),
 ('admin.users.read',               '/facility/management-users'),
 ('facility.audit.view',            '/facility/audit-log');

-- اگر دو ردیف با یک Url هست (گزارش تغییرات و گروه گزارش و کنترل) زیرمنو (ParentId دار) انتخاب می‌شود
UPDATE l SET l.Id = (SELECT TOP 1 m.Id FROM dbo.PanelMenu m
                     WHERE m.Url = l.Url AND m.IsActive = 1
                       AND (m.ActionName IS NULL OR (m.ActionName NOT LIKE 'facility.%' AND m.ActionName NOT LIKE 'admin.%'))
                     ORDER BY CASE WHEN m.ParentId IS NULL THEN 1 ELSE 0 END, m.Id)
FROM @Legacy l;

UPDATE k SET k.ParentId = l.Id, k.Url = NULL, k.IsRootMenu = 0, k.IsInternalMenu = 1
FROM dbo.PanelMenu k JOIN @Legacy l ON l.[Key] = k.ActionName
WHERE l.Id IS NOT NULL AND ISNULL(k.ParentId, 0) <> l.Id;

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
 ('/loan-allocation',  'facility.loans.credit.view',          N'مشاهدهٔ اعتبار طرح‌ها'),
 ('/loan-allocation',  'facility.loans.create',               N'ثبت درخواست وام'),
 ('/loan-allocation',  'facility.loans.members.edit',         N'افزودن/حذف فرد'),
 ('/loan-allocation',  'facility.loans.cancel',               N'لغو درخواست'),
 ('/manager-approval', 'facility.manager-approval.approve',   N'تأیید مدیر شرکت'),
 ('/manager-approval', 'facility.manager-approval.reject',    N'رد مدیر شرکت'),
 ('/credit-approval',  'facility.credit-approval.approve',    N'تأیید اعتبارات'),
 ('/credit-approval',  'facility.credit-approval.reject',     N'رد اعتبارات'),
 ('/credit-approval',  'facility.credit-approval.stage',      N'مرحلهٔ پس از تأیید'),
 ('/dashboard',        'facility.dashboard.export',           N'خروجی داشبورد'),
 ('/user-management',  'admin.users.write',                   N'تعریف/ویرایش کاربر'),
 ('/user-management',  'admin.roles.read',                    N'مشاهدهٔ نقش‌ها و ماتریس'),
 ('/user-management',  'admin.roles.write',                   N'تعریف نقش و اعطا/سلب دسترسی'),
 ('/change-log',       'facility.audit.export',               N'خروجی گزارش تغییرات'),
 ('/change-log',       'facility.audit.restore',              N'بازگردانی');

INSERT dbo.PanelMenu (ParentId, Title, Url, ActionName, IsRootMenu, IsInternalMenu, CreationTime, IsActive)
SELECT tab.Id, s.Title, NULL, s.[Key], 0, 1, GETDATE(), 1
FROM @Services s
JOIN @Tabs t ON t.Url = s.TabUrl
JOIN dbo.PanelMenu tab ON tab.ActionName = t.[Key]
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelMenu m WHERE m.ActionName = s.[Key]);

/* ---------- ۲-الف. هم‌سان‌سازی با کنترلرهای Facility و Identity ----------
   فرانت پنل هر ردیف را با ControllerName و نام اکشن می‌شناسد. ControllerName = کنترلر واقعی API،
   EnTitle = اکشن اصلی، Description = مسیرهای API همان کلید. ActionName همان کلید مجوز می‌ماند
   (Identity و [RequirePermission] ِ Facility کلید را از این ستون می‌خوانند). */
DECLARE @Api TABLE ([Key] VARCHAR(50) PRIMARY KEY, Controller VARCHAR(50), Action VARCHAR(100), Icon VARCHAR(50), Endpoints NVARCHAR(400));
INSERT @Api VALUES
 ('facility.basic-info.view',            'BasicInfo',      'Get',              'mdi-clipboard-list', N'GET BasicInfo/{schemeId}، BasicInfo/{schemeId}/Plans، BasicInfo/Schemes، BasicInfo/Reasons'),
 ('facility.basic-info.edit',            'BasicInfo',      'Update',           'mdi-circle-small',   N'PUT BasicInfo/{schemeId}، POST/PUT/DELETE BasicInfo/Schemes و Reasons'),
 ('facility.companies.view',             'Companies',      'Search',           'mdi-domain',         N'GET Companies، Companies/{id}، Companies/{id}/Balances، Companies/{id}/AgreementFile'),
 ('facility.companies.create',           'Companies',      'Create',           'mdi-circle-small',   N'POST Companies'),
 ('facility.companies.edit',             'Companies',      'Update',           'mdi-circle-small',   N'PUT Companies/{id}'),
 ('facility.companies.delete',           'Companies',      'Delete',           'mdi-circle-small',   N'DELETE Companies/{id}'),
 ('facility.companies.balance.edit',     'Companies',      'SaveBalances',     'mdi-circle-small',   N'PUT Companies/{id}/Balances'),
 ('facility.companies.documents.view',   'Companies',      'Documents',        'mdi-circle-small',   N'GET Companies/{id}/Balances/Documents، Documents/{documentId}'),
 ('facility.companies.documents.upload', 'Companies',      'UploadDocuments',  'mdi-circle-small',   N'POST Companies/{id}/Balances/Documents'),
 ('facility.companies.documents.delete', 'Companies',      'DeleteDocument',   'mdi-circle-small',   N'DELETE Companies/{id}/Balances/Documents/{documentId}'),
 ('facility.companies.contract.cancel',  'Companies',      'Cancel',           'mdi-circle-small',   N'POST Companies/{id}/Cancel'),
 ('facility.personnel.view',             'Personnel',      'Search',           'mdi-account-group',  N'GET Companies/{companyId}/Personnel، Personnel/{id}'),
 ('facility.personnel.create',           'Personnel',      'Create',           'mdi-circle-small',   N'POST Companies/{companyId}/Personnel'),
 ('facility.personnel.edit',             'Personnel',      'Update',           'mdi-circle-small',   N'PUT Personnel/{id}'),
 ('facility.personnel.delete',           'Personnel',      'Delete',           'mdi-circle-small',   N'POST Personnel/{id}/Delete'),
 ('facility.personnel.upload',           'Personnel',      'Import',           'mdi-circle-small',   N'GET Personnel/Import/Template، POST Companies/{companyId}/Personnel/Import، GET Personnel/Import/{batchId}'),
 ('facility.loans.view',                 'Loans',          'Search',           'mdi-cash-multiple',  N'GET LoanRequests، LoanRequests/{id}، LoanRequests/{id}/Documents/{fileId}'),
 ('facility.loans.credit.view',          'Loans',          'Credit',           'mdi-circle-small',   N'GET Companies/{companyId}/Credit'),
 ('facility.loans.create',               'Loans',          'Create',           'mdi-circle-small',   N'POST Companies/{companyId}/LoanRequests، LoanRequests/Preview'),
 ('facility.loans.members.edit',         'Loans',          'AddMember',        'mdi-circle-small',   N'POST/DELETE LoanBatches/{batchId}/Members'),
 ('facility.loans.cancel',               'Loans',          'Cancel',           'mdi-circle-small',   N'POST LoanRequests/{id}/Cancel'),
 ('facility.manager-approval.view',      'Approvals',      'ManagerQueue',     'mdi-account-check',  N'GET ManagerApprovals'),
 ('facility.manager-approval.approve',   'Approvals',      'ManagerDecide',    'mdi-circle-small',   N'POST ManagerApprovals/Decisions (تأیید)'),
 ('facility.manager-approval.reject',    'Approvals',      'ManagerDecide',    'mdi-circle-small',   N'POST ManagerApprovals/Decisions (رد)'),
 ('facility.credit-approval.view',       'Approvals',      'CreditQueue',      'mdi-check-decagram', N'GET CreditApprovals'),
 ('facility.credit-approval.approve',    'Approvals',      'CreditDecide',     'mdi-circle-small',   N'POST CreditApprovals/Decisions (تأیید)'),
 ('facility.credit-approval.reject',     'Approvals',      'CreditDecide',     'mdi-circle-small',   N'POST CreditApprovals/Decisions (رد)'),
 ('facility.credit-approval.stage',      'Approvals',      'PostStage',        'mdi-circle-small',   N'PUT CreditApprovals/{requestId}/PostApprovalStage'),
 ('facility.dashboard.view',             'Dashboard',      'Get',              'mdi-chart-box',      N'GET Dashboard، Dashboard/CompanyRanking، Dashboard/Months'),
 ('facility.dashboard.export',           'Dashboard',      'Export',           'mdi-circle-small',   N'GET Dashboard/Exports/{report}'),
 ('facility.audit.view',                 'ChangeLogs',     'Search',           'mdi-history',        N'GET ChangeLogs، ChangeLogs/Users'),
 ('facility.audit.export',               'ChangeLogs',     'Export',           'mdi-circle-small',   N'GET ChangeLogs/Export'),
 ('facility.audit.restore',              'ChangeLogs',     'Restore',          'mdi-circle-small',   N'POST ChangeLogs/{id}/Restore'),
 ('admin.users.read',                    'UserManagement', 'SearchPanelUsers', 'mdi-account-cog',    N'GET UserManagement/PanelUsers، PanelUsers/{id}'),
 ('admin.users.write',                   'UserManagement', 'UpdatePanelUser',  'mdi-circle-small',   N'POST/PUT UserManagement/PanelUsers، Active، Roles، ResetPassword، RevokeSessions'),
 ('admin.roles.read',                    'UserManagement', 'SearchRoles',      'mdi-circle-small',   N'GET UserManagement/Roles، Accesses، Groups، AccessMatrix'),
 ('admin.roles.write',                   'UserManagement', 'UpdateRole',       'mdi-circle-small',   N'POST/PUT UserManagement/Roles، Accesses، Groups');

UPDATE m SET
  m.ControllerName = a.Controller,
  m.EnTitle        = a.Action,
  m.IconName       = ISNULL(NULLIF(m.IconName, 'mdi-circle-small'), a.Icon),
  m.Description    = LEFT(a.Endpoints, CASE WHEN COL_LENGTH('dbo.PanelMenu', 'Description') = -1 THEN 4000
                                            ELSE COL_LENGTH('dbo.PanelMenu', 'Description') / 2 END)
FROM dbo.PanelMenu m JOIN @Api a ON a.[Key] = m.ActionName;

/* ---------- ۲-ب. کلیدهای حذف‌شده (۲۰۲۶-۱۰-۲۱) ----------
   پرسنل چرخهٔ تأیید ندارد (facility.personnel.approve) و مرحلهٔ «تأیید شعبهٔ دیجیتال» حذف شد
   (facility.digital-approval.decide). ارتباط همهٔ نقش‌ها با این دو ردیف و خود ردیف‌های سرویس پاک می‌شوند. */
DECLARE @Removed TABLE ([Key] VARCHAR(50));
INSERT @Removed VALUES ('facility.personnel.approve'), ('facility.digital-approval.decide');

DELETE rm FROM dbo.RolePanelMenu rm
JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId
WHERE m.ActionName IN (SELECT [Key] FROM @Removed);

DELETE m FROM dbo.PanelMenu m
WHERE m.ActionName IN (SELECT [Key] FROM @Removed) AND m.IsInternalMenu = 1
  AND NOT EXISTS (SELECT 1 FROM dbo.PanelMenu c WHERE c.ParentId = m.Id);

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

-- شعبهٔ دیجیتال: ناظر سراسری؛ همه‌چیز فقط مشاهده/خروجی، بجز «اطلاعات پایه». مرحلهٔ تأیید ندارد (حذف شد).
-- مدیریت کاربران ویرایش/افزودن/غیرفعال‌سازی (ماتریس سند، نه US-C4)
INSERT @Matrix VALUES
 ('digital_branch','facility.companies.view'), ('digital_branch','facility.companies.documents.view'),
 ('digital_branch','facility.personnel.view'),
 ('digital_branch','facility.loans.view'), ('digital_branch','facility.loans.credit.view'),
 ('digital_branch','facility.manager-approval.view'),
 ('digital_branch','facility.credit-approval.view'),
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

-- مدیر شرکت: پرسنل، تخصیص وام (با لغو)، تأیید مدیر، داشبورد و گزارش (فقط شرکت خودش)
INSERT @Matrix VALUES
 ('company_manager','facility.personnel.view'), ('company_manager','facility.personnel.create'),
 ('company_manager','facility.personnel.edit'), ('company_manager','facility.personnel.delete'),
 ('company_manager','facility.personnel.upload'),
 ('company_manager','facility.loans.view'), ('company_manager','facility.loans.credit.view'),
 ('company_manager','facility.loans.create'), ('company_manager','facility.loans.members.edit'),
 ('company_manager','facility.loans.cancel'),
 ('company_manager','facility.manager-approval.view'), ('company_manager','facility.manager-approval.approve'),
 ('company_manager','facility.manager-approval.reject'),
 ('company_manager','facility.dashboard.view'), ('company_manager','facility.dashboard.export'),
 ('company_manager','facility.audit.view');

-- منابع انسانی شرکت: معرفی پرسنل و ثبت اولیهٔ وام؛ بدون لغو، داشبورد و گزارش (معیار پرسنل ۵)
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

/* ---------- ۴-ب. منوی فرانت برای هر نقش ----------
   منوی فرانت از ارتباط نقش با ردیف‌های قدیمی ساخته می‌شود: هر نقشی که کلید «مشاهده» یک تب را دارد،
   ردیف منوی فرانت آن تب، گروه بالای آن (تا دو سطح) و صفحهٔ خانه را هم می‌گیرد. حذف نمی‌شود. */
DECLARE @MenuLinks TABLE (RoleId INT, PanelMenuId INT, PRIMARY KEY (RoleId, PanelMenuId));
INSERT @MenuLinks
SELECT DISTINCT rm.RoleId, x.Id
FROM dbo.RolePanelMenu rm
JOIN dbo.PanelMenu k ON k.Id = rm.PanelMenuId
JOIN @Legacy l ON l.[Key] = k.ActionName AND l.Id IS NOT NULL
JOIN dbo.PanelMenu lm ON lm.Id = l.Id
LEFT JOIN dbo.PanelMenu p1 ON p1.Id = lm.ParentId AND p1.Id <> lm.Id
LEFT JOIN dbo.PanelMenu p2 ON p2.Id = p1.ParentId AND p2.Id <> p1.Id
CROSS APPLY (VALUES (lm.Id), (p1.Id), (p2.Id),
             ((SELECT TOP 1 h.Id FROM dbo.PanelMenu h WHERE h.Url = '/home' AND h.IsActive = 1 ORDER BY h.Id))) x(Id)
WHERE x.Id IS NOT NULL;

INSERT dbo.RolePanelMenu (RoleId, PanelMenuId)
SELECT n.RoleId, n.PanelMenuId FROM @MenuLinks n
WHERE NOT EXISTS (SELECT 1 FROM dbo.RolePanelMenu e WHERE e.RoleId = n.RoleId AND e.PanelMenuId = n.PanelMenuId);
GO

PRINT N'02_panel_access_seed: کاتالوگ، نقش‌ها و ماتریس آماده است. کاربران تست: 02b_panel_access_test_users.sql';
