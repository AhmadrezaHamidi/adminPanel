/* =====================================================================
   07 (اختیاری) — هفت نقش نمونهٔ HTML پنل (سانا) با دسترسی پیش‌فرض همان نمونه
   ---------------------------------------------------------------------
   فقط وقتی اجرا کن که تصمیم گرفته شود نقش‌های نمونهٔ پنل هم لازم‌اند (Q18).
   پیش‌نیاز: 05
   idempotent. نقش‌ها سیستمی نیستند؛ ادمین از پنل ویرایش یا غیرفعالشان می‌کند.

   دسترسی پیش‌فرض نمونه در سطح «تب» است (ROLE_DEFAULT_PERMS)؛ اینجا یعنی همهٔ کلیدهای آن تب
   (ردیف‌های PanelMenu با همان پیشوند کلید) در RolePanelMenu.
   دامنهٔ نقش (AllowedScopeType):
     - نقش‌های شعبه (کارشناس، رئیس، معاون اعتباری شعبه) ← دامنهٔ شعبه
     - مدیر شرکت ← دامنهٔ شرکت
     - معاون اعتباری منطقه، مدیر ارشد، مدیر سامانه ← سراسری
       ⚠ Q13: «منطقه» دامنهٔ جدا ندارد؛ تا اضافه شدن ScopeType=Region سراسری است.
   ===================================================================== */

SET XACT_ABORT ON;
IF NOT EXISTS (SELECT 1 FROM dbo.PanelMenu WHERE PermissionKey = 'facility.manager-approval.approve')
    THROW 50007, N'اول 05 را اجرا کن.', 1;

BEGIN TRAN;
DECLARE @now DATETIME2(3) = SYSUTCDATETIME();

DECLARE @roles TABLE (Title NVARCHAR(100), PersianTitle NVARCHAR(100), Scope TINYINT);
INSERT @roles VALUES
 (N'proto_branch_expert',    N'کارشناس شعبه',        1),
 (N'proto_branch_head',      N'رئیس شعبه',           1),
 (N'proto_company_manager',  N'مدیر شرکت (نمونه)',   2),
 (N'proto_branch_credit',    N'معاون اعتباری شعبه',  1),
 (N'proto_region_credit',    N'معاون اعتباری منطقه', 0),
 (N'proto_senior_manager',   N'مدیر ارشد',           0),
 (N'proto_system_admin',     N'مدیر سامانه (نمونه)', 0);

INSERT dbo.Role (Title, PersianTitle, IsActive, Description, CreatedAt, Kind, AllowedScopeType, IsSystem)
SELECT r.Title, r.PersianTitle, 1, N'نقش نمونهٔ پنل سانا', @now, 0, r.Scope, 0
FROM @roles r
WHERE NOT EXISTS (SELECT 1 FROM dbo.Role x WHERE x.Title = r.Title);   -- Title در Base یکتاست

-- تب‌های هر نقش (همان ROLE_DEFAULT_PERMS نمونه). پیشوند کلید هر تب:
DECLARE @tabs TABLE (Tab VARCHAR(30), Prefix VARCHAR(100));
INSERT @tabs VALUES
 ('base',       'facility.basic-info.'),
 ('companies',  'facility.companies.'),
 ('staff',      'facility.personnel.'),
 ('credit',     'facility.loans.'),
 ('mgrApprove', 'facility.manager-approval.'),
 ('approve',    'facility.credit-approval.'),
 ('dash',       'facility.dashboard.'),
 ('log',        'facility.audit.'),
 ('users',      'admin.');

DECLARE @roleTabs TABLE (Title NVARCHAR(100), Tab VARCHAR(30));
INSERT @roleTabs VALUES
 (N'proto_branch_expert', 'companies'), (N'proto_branch_expert', 'staff'), (N'proto_branch_expert', 'credit'),
 (N'proto_branch_head', 'companies'), (N'proto_branch_head', 'staff'), (N'proto_branch_head', 'credit'), (N'proto_branch_head', 'dash'),
 (N'proto_company_manager', 'mgrApprove'),
 (N'proto_branch_credit', 'credit'), (N'proto_branch_credit', 'approve'), (N'proto_branch_credit', 'dash'),
 (N'proto_region_credit', 'base'), (N'proto_region_credit', 'companies'), (N'proto_region_credit', 'staff'),
 (N'proto_region_credit', 'credit'), (N'proto_region_credit', 'approve'), (N'proto_region_credit', 'dash'), (N'proto_region_credit', 'log'),
 (N'proto_senior_manager', 'approve'), (N'proto_senior_manager', 'dash'), (N'proto_senior_manager', 'log'),
 (N'proto_system_admin', 'base'), (N'proto_system_admin', 'companies'), (N'proto_system_admin', 'staff'),
 (N'proto_system_admin', 'credit'), (N'proto_system_admin', 'mgrApprove'), (N'proto_system_admin', 'approve'),
 (N'proto_system_admin', 'dash'), (N'proto_system_admin', 'users'), (N'proto_system_admin', 'log');

INSERT dbo.RolePanelMenu (RoleId, PanelMenuId)
SELECT DISTINCT r.Id, p.Id
FROM @roleTabs rt
JOIN @tabs t ON t.Tab = rt.Tab
JOIN dbo.Role r ON r.Kind = 0 AND r.Title = rt.Title
JOIN dbo.PanelMenu p ON p.PermissionKey LIKE t.Prefix + '%' AND p.IsActive = 1
WHERE NOT EXISTS (SELECT 1 FROM dbo.RolePanelMenu x WHERE x.RoleId = r.Id AND x.PanelMenuId = p.Id);

SELECT r.PersianTitle AS [نقش], COUNT(rm.Id) AS [تعداد مجوز]
FROM dbo.Role r LEFT JOIN dbo.RolePanelMenu rm ON rm.RoleId = r.Id
WHERE r.Title LIKE N'proto[_]%'
GROUP BY r.PersianTitle;

COMMIT;
PRINT N'07 انجام شد.';
