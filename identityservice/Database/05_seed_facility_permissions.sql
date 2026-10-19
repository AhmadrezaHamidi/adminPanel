/* =====================================================================
   05 — سرویس‌های Facility (طرح نگین میثاق) و ماتریس پیش‌فرض پنج نقش
   ---------------------------------------------------------------------
   هر ردیف ماتریس سند یک کلید است (FacilityPermissionKeys در کد):
     کلید «دیدن» هر تب روی خود تب است (04)؛ بقیه ردیف فرزند همان تب با IsInternalMenu = 1.
   ماتریس پیش‌فرض در RolePanelMenu ثبت می‌شود؛ ادمین بعداً از پنل عوضش می‌کند.
   دامنه از نقش و کاربر می‌آید: کاربر شعبه ← شعبهٔ خودش، مدیر/منابع انسانی ← شرکت خودش.
   idempotent: چیزی تکراری نمی‌شود و مجوزی که ادمین از نقش برداشته دوباره اضافه نمی‌شود،
   مگر اینکه اسکریپت را دوباره اجرا کنی (فقط اضافه می‌کند).
   ⚠ ردیف‌هایی که سند در آن‌ها تناقض دارد با «⚠ Qn» علامت خورده‌اند (Docs/AdminPanel-Matrix-Mapping.md بخش ۵).
   پیش‌نیاز: 04
   ===================================================================== */

SET XACT_ABORT ON;
SET NOCOUNT ON;

IF NOT EXISTS (SELECT 1 FROM dbo.PanelMenu WHERE PermissionKey = 'facility.companies.view')
   OR NOT EXISTS (SELECT 1 FROM dbo.Role WHERE Title = 'branch_user' AND IsSystem = 1)
    THROW 50501, N'اول 04_seed_permissions.sql را اجرا کن.', 1;

BEGIN TRAN;

DECLARE @now DATETIME = GETDATE();

/* ---------------------------------------------------------------
   A) سرویس‌های هر تب
   --------------------------------------------------------------- */
DECLARE @svc TABLE (Ord INT, [Key] VARCHAR(150), TabKey VARCHAR(150), Title NVARCHAR(100));
INSERT @svc VALUES
 (1,  'facility.basic-info.edit',               'facility.basic-info.view',       N'ویرایش پارامترها، نرخ‌ها و دلایل لغو/رد'),
 (2,  'facility.companies.create',              'facility.companies.view',        N'ثبت شرکت جدید'),
 (3,  'facility.companies.balance.edit',        'facility.companies.view',        N'ثبت دستی میانگین موجودی حساب جاری'),
 (4,  'facility.companies.documents.view',      'facility.companies.view',        N'مشاهده/دانلود مستندات میانگین'),
 (5,  'facility.companies.documents.upload',    'facility.companies.view',        N'الصاق مستند میانگین'),
 (6,  'facility.companies.documents.delete',    'facility.companies.view',        N'حذف مستند میانگین'),
 (7,  'facility.companies.contract.cancel',     'facility.companies.view',        N'لغو قرارداد (مدال تصمیم)'),
 (8,  'facility.companies.edit',                'facility.companies.view',        N'ویرایش شرکت'),
 (9,  'facility.companies.delete',              'facility.companies.view',        N'حذف شرکت'),
 (10, 'facility.personnel.create',              'facility.personnel.view',        N'افزودن (معرفی) پرسنل'),
 (11, 'facility.personnel.approve',             'facility.personnel.view',        N'تأیید/رد افراد معرفی‌شده'),
 (12, 'facility.personnel.edit',                'facility.personnel.view',        N'ویرایش پرسنل و ارسال دوباره'),
 (13, 'facility.personnel.delete',              'facility.personnel.view',        N'حذف پرسنل (با دلیل و فایل)'),
 (14, 'facility.personnel.upload',              'facility.personnel.view',        N'بارگذاری گروهی پرسنل (اکسل)'),
 (15, 'facility.loans.credit.view',             'facility.loans.view',            N'مشاهدهٔ اعتبار طرح‌ها و بنر وضعیت'),
 (16, 'facility.loans.create',                  'facility.loans.view',            N'ثبت درخواست وام'),
 (17, 'facility.loans.members.edit',            'facility.loans.view',            N'افزودن/حذف فرد در درخواست وام'),
 (18, 'facility.loans.cancel',                  'facility.loans.view',            N'لغو درخواست قبل از تأیید اعتبارات'),
 (19, 'facility.manager-approval.approve',      'facility.manager-approval.view', N'تأیید درخواست وام (مدیر شرکت)'),
 (20, 'facility.manager-approval.reject',       'facility.manager-approval.view', N'رد درخواست وام (مدیر شرکت)'),
 (21, 'facility.credit-approval.approve',       'facility.credit-approval.view',  N'تأیید اعتبارات (انفرادی و گروهی)'),
 (22, 'facility.credit-approval.reject',        'facility.credit-approval.view',  N'رد اعتبارات (انفرادی و گروهی)'),
 (23, 'facility.digital-approval.decide',       'facility.credit-approval.view',  N'تأیید/رد مرحلهٔ شعبهٔ دیجیتال'),
 (24, 'facility.credit-approval.stage',         'facility.credit-approval.view',  N'تغییر مرحلهٔ پس از تأیید'),
 (25, 'facility.dashboard.export',              'facility.dashboard.view',        N'خروجی اکسل/CSV'),
 (26, 'facility.audit.export',                  'facility.audit.view',            N'خروجی اکسل گزارش تغییرات'),
 (27, 'facility.audit.restore',                 'facility.audit.view',            N'بازگردانی عملیات');

IF EXISTS (SELECT 1 FROM @svc s WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelMenu t WHERE t.PermissionKey = s.TabKey))
    THROW 50502, N'تب بعضی از سرویس‌ها پیدا نشد؛ 04 را اجرا کن.', 1;

INSERT dbo.PanelMenu (ParentId, Title, IsRootMenu, IsInternalMenu, CreationTime, IsActive, PermissionKey)
SELECT tab.Id, s.Title, 0, 1, @now, 1, s.[Key]
FROM @svc s
JOIN dbo.PanelMenu tab ON tab.PermissionKey = s.TabKey
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelMenu x WHERE x.PermissionKey = s.[Key])
ORDER BY s.Ord;

/* ---------------------------------------------------------------
   B) ماتریس پیش‌فرض — A=ادمین  D=شعبهٔ دیجیتال  B=کاربر شعبه  M=مدیر شرکت  H=منابع انسانی
   1 = دارد. «R» سند یعنی فقط کلید دیدن (کلید عملیات داده نمی‌شود).
   --------------------------------------------------------------- */
DECLARE @matrix TABLE ([Key] VARCHAR(150), A BIT, D BIT, B BIT, M BIT, H BIT);
INSERT @matrix VALUES
 ('facility.basic-info.view',               1, 0, 0, 0, 0),
 ('facility.basic-info.edit',               1, 0, 0, 0, 0),
 ('facility.companies.view',                1, 1, 1, 0, 0),
 ('facility.companies.create',              1, 0, 1, 0, 0),
 ('facility.companies.edit',                1, 0, 1, 0, 0),   -- نمونهٔ پنل؛ سند نگفته
 ('facility.companies.delete',              1, 0, 0, 0, 0),   -- نمونهٔ پنل؛ فقط ادمین (پیشنهاد)
 ('facility.companies.balance.edit',        1, 0, 1, 0, 0),
 ('facility.companies.documents.view',      1, 1, 1, 0, 0),
 ('facility.companies.documents.upload',    1, 0, 1, 0, 0),
 ('facility.companies.documents.delete',    1, 0, 0, 0, 0),   -- معیار پذیرش ۳: حذف مستند فقط ادمین
 ('facility.companies.contract.cancel',     1, 0, 1, 0, 0),
 ('facility.personnel.view',                1, 1, 0, 1, 1),   -- ⚠ Q4
 ('facility.personnel.create',              1, 0, 0, 1, 1),   -- ⚠ Q3
 ('facility.personnel.edit',                1, 0, 0, 1, 1),
 ('facility.personnel.delete',              1, 0, 0, 1, 1),
 ('facility.personnel.upload',              1, 0, 0, 1, 1),
 ('facility.personnel.approve',             1, 0, 0, 1, 0),
 ('facility.loans.view',                    1, 1, 1, 1, 1),
 ('facility.loans.credit.view',             1, 1, 1, 1, 1),   -- ⚠ Q5
 ('facility.loans.create',                  1, 0, 0, 1, 1),
 ('facility.loans.members.edit',            1, 0, 0, 1, 1),
 ('facility.loans.cancel',                  1, 0, 0, 1, 0),   -- ⚠ Q6
 ('facility.manager-approval.view',         1, 1, 0, 1, 0),   -- ⚠ Q7
 ('facility.manager-approval.approve',      1, 0, 0, 1, 0),
 ('facility.manager-approval.reject',       1, 0, 0, 1, 0),
 ('facility.credit-approval.view',          1, 1, 1, 0, 0),
 ('facility.credit-approval.approve',       1, 0, 1, 0, 0),   -- ⚠ Q8
 ('facility.credit-approval.reject',        1, 0, 1, 0, 0),
 ('facility.credit-approval.stage',         1, 0, 1, 0, 0),   -- ⚠ Q17
 ('facility.digital-approval.decide',       1, 1, 0, 0, 0),   -- Q9: کاربر شعبه مرحلهٔ دیجیتال را تصمیم نمی‌گیرد
 ('facility.dashboard.view',                1, 1, 1, 1, 0),
 ('facility.dashboard.export',              1, 1, 1, 1, 0),
 ('facility.audit.view',                    1, 1, 1, 1, 0),   -- ⚠ Q10
 ('facility.audit.export',                  1, 1, 1, 1, 0),
 ('facility.audit.restore',                 1, 0, 0, 0, 0);

;WITH grants AS (
    SELECT m.[Key], v.RoleTitle
    FROM @matrix m
    CROSS APPLY (VALUES ('admin', m.A), ('digital_branch', m.D), ('branch_user', m.B),
                        ('company_manager', m.M), ('company_hr', m.H)) v(RoleTitle, Has)
    WHERE v.Has = 1
)
INSERT dbo.RolePanelMenu (RoleId, PanelMenuId)
SELECT r.Id, p.Id
FROM grants g
JOIN dbo.Role r ON r.Title = g.RoleTitle AND r.IsSystem = 1
JOIN dbo.PanelMenu p ON p.PermissionKey = g.[Key]
WHERE NOT EXISTS (SELECT 1 FROM dbo.RolePanelMenu x WHERE x.RoleId = r.Id AND x.PanelMenuId = p.Id);

/* ---------------------------------------------------------------
   گزارش
   --------------------------------------------------------------- */
SELECT N'مجوزهای Facility (تب + سرویس)' AS [مورد], COUNT(*) AS [تعداد] FROM dbo.PanelMenu WHERE PermissionKey LIKE 'facility.%';

SELECT r.PersianTitle AS [نقش], COUNT(*) AS [تعداد مجوز Facility]
FROM dbo.Role r
JOIN dbo.RolePanelMenu rm ON rm.RoleId = r.Id
JOIN dbo.PanelMenu p ON p.Id = rm.PanelMenuId AND p.PermissionKey LIKE 'facility.%'
WHERE r.IsSystem = 1
GROUP BY r.PersianTitle;

COMMIT;
PRINT N'05 انجام شد.';
