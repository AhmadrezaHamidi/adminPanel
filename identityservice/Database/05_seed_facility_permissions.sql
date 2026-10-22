/* =====================================================================
   05 — کاتالوگ مجوزهای Facility (طرح نگین میثاق) + ماتریس پیش‌فرض نقش‌ها + اتصال منوها
   ---------------------------------------------------------------------
   پیش‌نیاز: 02، 03، 04
   idempotent: اجرای دوباره چیزی را تکراری نمی‌کند؛ مجوزی را که ادمین از نقش برداشته
   دوباره اضافه نمی‌کند، مگر اینکه بخش B را دوباره اجرا کنی (B فقط اضافه می‌کند).

   سه کار:
     A) کلیدهای مجوز Facility، یکی به‌ازای هر ردیف ماتریس سند (FacilityPermissionKeys در کد)
     B) دسترسی پیش‌فرض ۵ نقش سیستمی طبق ماتریس سند
        (دامنه از انتساب می‌آید: کاربر شعبه با دامنهٔ شعبه، مدیر/منابع انسانی با دامنهٔ شرکت)
     C) اتصال تب‌های منو به مجوز «دیدن» هر تب  ← ⚠ آدرس منوها را در @menuMap پر کن

   ⚠ ردیف‌هایی که سند در آن‌ها تناقض دارد با «⚠ Qn» علامت خورده‌اند؛
     جزئیات در Docs/AdminPanel-Matrix-Mapping.md بخش ۵.
   ===================================================================== */

SET XACT_ABORT ON;

IF OBJECT_ID('dbo.Permission') IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Role WHERE Title = N'branch_user' AND IsSystem = 1)
    THROW 50005, N'اول 03 و 04 را اجرا کن.', 1;

BEGIN TRAN;

DECLARE @now DATETIME2(3) = SYSUTCDATETIME();

/* ---------------------------------------------------------------
   A) کاتالوگ — Kind: 0 = گروه (تب/بخش)، 1 = مشاهده، 2 = عملیات
   --------------------------------------------------------------- */
DECLARE @perm TABLE ([Key] VARCHAR(150), ParentKey VARCHAR(150), Kind TINYINT, Title NVARCHAR(150), SortOrder INT);
INSERT @perm VALUES
 ('facility',                              NULL,                     0, N'تسهیلات سازمانی',                         0),

 ('facility.basic-info',                   'facility',               0, N'اطلاعات پایه طرح',                        10),
 ('facility.basic-info.view',              'facility.basic-info',    1, N'مشاهدهٔ اطلاعات پایه',                    11),
 ('facility.basic-info.edit',              'facility.basic-info',    2, N'ویرایش پارامترها، نرخ‌ها و دلایل لغو/رد',  12),

 ('facility.companies',                    'facility',               0, N'مدیریت شرکت‌ها',                          20),
 ('facility.companies.view',               'facility.companies',     1, N'جستجو و مشاهدهٔ شرکت‌ها',                 21),
 ('facility.companies.create',             'facility.companies',     2, N'ثبت شرکت جدید',                           22),
 ('facility.companies.edit',               'facility.companies',     2, N'ویرایش شرکت',                             28),
 ('facility.companies.delete',             'facility.companies',     2, N'حذف شرکت',                                29),
 ('facility.companies.balance.edit',       'facility.companies',     2, N'ثبت دستی میانگین موجودی حساب جاری',       23),
 ('facility.companies.documents.view',     'facility.companies',     1, N'مشاهده/دانلود مستندات میانگین',           24),
 ('facility.companies.documents.upload',   'facility.companies',     2, N'الصاق مستند میانگین',                     25),
 ('facility.companies.documents.delete',   'facility.companies',     2, N'حذف مستند میانگین',                       26),
 ('facility.companies.contract.cancel',    'facility.companies',     2, N'لغو قرارداد (مدال تصمیم)',                27),

 ('facility.personnel',                    'facility',               0, N'پرسنل شرکت',                              30),
 ('facility.personnel.view',               'facility.personnel',     1, N'مشاهدهٔ لیست پرسنل و وضعیت تأیید',         31),
 ('facility.personnel.create',             'facility.personnel',     2, N'افزودن (معرفی) پرسنل',                     32),
 ('facility.personnel.edit',               'facility.personnel',     2, N'ویرایش پرسنل و ارسال دوباره',              34),
 ('facility.personnel.delete',             'facility.personnel',     2, N'حذف پرسنل (با دلیل و فایل)',               35),
 ('facility.personnel.upload',             'facility.personnel',     2, N'بارگذاری گروهی پرسنل (اکسل)',             36),
 ('facility.personnel.approve',            'facility.personnel',     2, N'تأیید/رد افراد معرفی‌شده',                33),

 ('facility.loans',                        'facility',               0, N'تخصیص وام',                               40),
 ('facility.loans.view',                   'facility.loans',         1, N'مشاهدهٔ لیست درخواست‌های وام',             41),
 ('facility.loans.credit.view',            'facility.loans',         1, N'مشاهدهٔ اعتبار طرح‌ها و بنر وضعیت',         42),
 ('facility.loans.create',                 'facility.loans',         2, N'ثبت درخواست وام',                         43),
 ('facility.loans.members.edit',           'facility.loans',         2, N'افزودن/حذف فرد در درخواست وام',           44),
 ('facility.loans.cancel',                 'facility.loans',         2, N'لغو درخواست قبل از تأیید اعتبارات',       45),

 ('facility.manager-approval',             'facility',               0, N'تأیید مدیر شرکت',                         47),
 ('facility.manager-approval.view',        'facility.manager-approval', 1, N'مشاهدهٔ صف تأیید مدیر شرکت',          48),
 ('facility.manager-approval.approve',     'facility.manager-approval', 2, N'تأیید درخواست وام (مدیر شرکت)',       49),
 ('facility.manager-approval.reject',      'facility.manager-approval', 2, N'رد درخواست وام (مدیر شرکت)',          49),

 ('facility.credit-approval',              'facility',               0, N'تأیید اعتبارات',                          50),
 ('facility.credit-approval.view',         'facility.credit-approval', 1, N'مشاهدهٔ صف تأیید اعتبارات',             51),
 ('facility.credit-approval.approve',      'facility.credit-approval', 2, N'تأیید اعتبارات (انفرادی و گروهی)',      52),
 ('facility.credit-approval.reject',       'facility.credit-approval', 2, N'رد اعتبارات (انفرادی و گروهی)',         52),
 ('facility.credit-approval.stage',        'facility.credit-approval', 2, N'تغییر مرحلهٔ پس از تأیید',              54),
 ('facility.digital-approval.decide',      'facility.credit-approval', 2, N'تأیید/رد مرحلهٔ شعبهٔ دیجیتال',         53),

 ('facility.dashboard',                    'facility',               0, N'داشبورد مدیریتی',                         60),
 ('facility.dashboard.view',               'facility.dashboard',     1, N'مشاهدهٔ KPIها و نمودارها',                 61),
 ('facility.dashboard.export',             'facility.dashboard',     2, N'خروجی اکسل/CSV',                          62),

 ('facility.audit',                        'facility',               0, N'گزارش تغییرات',                           70),
 ('facility.audit.view',                   'facility.audit',         1, N'مشاهدهٔ لاگ عملیات',                      71),
 ('facility.audit.export',                 'facility.audit',         2, N'خروجی اکسل گزارش تغییرات',                72),
 ('facility.audit.restore',                'facility.audit',         2, N'بازگردانی عملیات',                        73);

DECLARE @pass INT = 0;
WHILE @pass < 3
BEGIN
    INSERT dbo.Permission ([Key], ServiceName, ParentId, Kind, Title, SortOrder, IsActive, CreatedAt)
    SELECT p.[Key], 'Facility', parent.Id, p.Kind, p.Title, p.SortOrder, 1, @now
    FROM @perm p
    LEFT JOIN dbo.Permission parent ON parent.[Key] = p.ParentKey
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Permission x WHERE x.[Key] = p.[Key])
      AND (p.ParentKey IS NULL OR parent.Id IS NOT NULL);
    SET @pass += 1;
END;

/* ---------------------------------------------------------------
   B) ماتریس پیش‌فرض — A=ادمین  D=شعبهٔ دیجیتال  B=کاربر شعبه  M=مدیر شرکت  H=منابع انسانی
   1 = دارد. «R» سند یعنی فقط کلیدهای view (کلید عملیات داده نمی‌شود).
   --------------------------------------------------------------- */
DECLARE @matrix TABLE ([Key] VARCHAR(150), A BIT, D BIT, B BIT, M BIT, H BIT);
INSERT @matrix VALUES
 --                                         A  D  B  M  H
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

 ('facility.personnel.view',                1, 1, 0, 1, 1),   -- ⚠ Q4: «تأییدشده‌ها برای همهٔ نقش‌ها» ولی ماتریس برای کاربر شعبه «—»
 ('facility.personnel.create',              1, 0, 0, 1, 1),   -- ⚠ Q3: مدیر شرکت در ماتریس هم ✓ ویرایش و هم R مشاهده
 ('facility.personnel.edit',                1, 0, 0, 1, 1),
 ('facility.personnel.delete',              1, 0, 0, 1, 1),
 ('facility.personnel.upload',              1, 0, 0, 1, 1),
 ('facility.personnel.approve',             1, 0, 0, 1, 0),

 ('facility.loans.view',                    1, 1, 1, 1, 1),
 ('facility.loans.credit.view',             1, 1, 1, 1, 1),   -- ⚠ Q5: ماتریس برای منابع انسانی «—» ولی US-E4/E5 لازمش دارد
 ('facility.loans.create',                  1, 0, 0, 1, 1),
 ('facility.loans.members.edit',            1, 0, 0, 1, 1),
 ('facility.loans.cancel',                  1, 0, 0, 1, 0),   -- ⚠ Q6: تعریف نقش منابع انسانی «لغو تا قبل از تأیید مدیر» دارد
 ('facility.manager-approval.view',         1, 1, 0, 1, 0),   -- ⚠ Q7: ماتریس ردیف ندارد؛ از تعریف نقش + تب نمونهٔ پنل
 ('facility.manager-approval.approve',      1, 0, 0, 1, 0),
 ('facility.manager-approval.reject',       1, 0, 0, 1, 0),

 ('facility.credit-approval.view',          1, 1, 1, 0, 0),
 ('facility.credit-approval.approve',       1, 0, 1, 0, 0),   -- ⚠ Q8: قاعدهٔ فرایندی ۳ تصمیم را برای شعبهٔ دیجیتال هم مجاز می‌داند
 ('facility.credit-approval.reject',        1, 0, 1, 0, 0),
 ('facility.credit-approval.stage',         1, 0, 1, 0, 0),   -- ⚠ Q17: «مرحلهٔ پس از تأیید» فقط در نمونهٔ پنل است، نه در سند
 ('facility.digital-approval.decide',       1, 1, 0, 0, 0),   -- Q9 (تصمیم 2026-10-16): کاربر شعبه مرحلهٔ کنترلی دیجیتال را خودش تصمیم نمی‌گیرد

 ('facility.dashboard.view',                1, 1, 1, 1, 0),
 ('facility.dashboard.export',              1, 1, 1, 1, 0),   -- شعبهٔ دیجیتال: US-C3 خروجی می‌خواهد

 ('facility.audit.view',                    1, 1, 1, 1, 0),   -- ⚠ Q10: تعریف نقش منابع انسانی گزارش تغییرات دارد، ماتریس «—»
 ('facility.audit.export',                  1, 1, 1, 1, 0),
 ('facility.audit.restore',                 1, 0, 0, 0, 0);

;WITH grants AS (
    SELECT m.[Key], v.RoleTitle
    FROM @matrix m
    CROSS APPLY (VALUES (N'admin', m.A), (N'digital_branch', m.D), (N'branch_user', m.B),
                        (N'company_manager', m.M), (N'company_hr', m.H)) v(RoleTitle, Has)
    WHERE v.Has = 1
)
INSERT dbo.RolePermission (RoleId, PermissionId, CreatedAt)
SELECT r.Id, p.Id, @now
FROM grants g
JOIN dbo.Role r ON r.Kind = 0 AND r.Title = g.RoleTitle AND r.IsSystem = 1
JOIN dbo.Permission p ON p.[Key] = g.[Key]
WHERE NOT EXISTS (SELECT 1 FROM dbo.RolePermission x WHERE x.RoleId = r.Id AND x.PermissionId = p.Id);

-- Q9: دیتابیس‌هایی که قبلاً با ماتریس قدیم پر شده‌اند
DELETE rp FROM dbo.RolePermission rp
JOIN dbo.Role r ON r.Id = rp.RoleId AND r.Kind = 0 AND r.Title = N'branch_user' AND r.IsSystem = 1
JOIN dbo.Permission p ON p.Id = rp.PermissionId AND p.[Key] = 'facility.digital-approval.decide';

-- نقش‌های ادمین قدیمی (SuperAdmin/Admin از 04) هم همهٔ Facility را بگیرند
INSERT dbo.RolePermission (RoleId, PermissionId, CreatedAt)
SELECT r.Id, p.Id, @now
FROM dbo.Role r CROSS JOIN dbo.Permission p
WHERE r.Kind = 0 AND r.Title IN (N'SuperAdmin', N'Admin') AND r.IsSystem = 1
  AND p.ServiceName = 'Facility' AND p.Kind <> 0
  AND NOT EXISTS (SELECT 1 FROM dbo.RolePermission x WHERE x.RoleId = r.Id AND x.PermissionId = p.Id);

/* ---------------------------------------------------------------
   C) تب‌های منو ← مجوز دیدن تب
   ⚠ ستون MenuUrl را با مقدار ستون Url جدول PanelMenu خودت پر کن (اول کوئری زیر را بزن):
       SELECT Id, ParentId, Title, Url, IsActive FROM dbo.PanelMenu ORDER BY ParentId, Id;
   منویی که اینجا نیست همان مجوز «menu.{Id}» از 04 را نگه می‌دارد.
   --------------------------------------------------------------- */
DECLARE @menuMap TABLE (MenuUrl NVARCHAR(300), [Key] VARCHAR(150), SortOrder INT);
INSERT @menuMap VALUES
 (N'/basic-info',        'facility.basic-info.view',      1),   -- ⚠ اطلاعات پایه طرح
 (N'/companies',         'facility.companies.view',       2),   -- ⚠ مدیریت شرکت‌ها
 (N'/personnel',         'facility.personnel.view',       3),   -- ⚠ پرسنل شرکت
 (N'/loan-allocation',   'facility.loans.view',           4),   -- ⚠ تخصیص وام
 (N'/manager-approval',  'facility.manager-approval.view', 5),  -- ⚠ تأیید مدیر شرکت
 (N'/credit-approval',   'facility.credit-approval.view', 6),   -- ⚠ تأیید اعتبارات
 (N'/digital-approval',  'facility.digital-approval.decide', 7), -- ⚠ تأیید شعبهٔ دیجیتال (Q9، Q14)
 (N'/dashboard',         'facility.dashboard.view',       8),   -- ⚠ داشبورد مدیریتی
 (N'/user-management',   'admin.users.read',              9),   -- ⚠ مدیریت کاربران
 (N'/change-log',        'facility.audit.view',           10);  -- ⚠ گزارش تغییرات

UPDATE m SET m.RequiredPermissionId = p.Id, m.SortOrder = mm.SortOrder
FROM dbo.PanelMenu m
JOIN @menuMap mm ON mm.MenuUrl = m.Url
JOIN dbo.Permission p ON p.[Key] = mm.[Key];

-- مجوزهای نقش عوض شد ← کش مجوز (کلید نسخه‌دار) باید باطل شود؛ کاربران این نقش‌ها یک بار دوباره وارد می‌شوند.
UPDATE u SET u.PermissionVersion = u.PermissionVersion + 1, u.LastPermissionChangeAt = @now
FROM dbo.PanelUser u
WHERE EXISTS (SELECT 1 FROM dbo.PanelUserRole ur JOIN dbo.Role r ON r.Id = ur.RoleId
              WHERE ur.PanelUserId = u.Id AND r.IsSystem = 1);

/* ---------------------------------------------------------------
   گزارش
   --------------------------------------------------------------- */
SELECT N'مجوزهای Facility' AS [مورد], COUNT(*) AS [تعداد] FROM dbo.Permission WHERE ServiceName = 'Facility'
UNION ALL
SELECT N'منوهای وصل‌شده به تب‌های سند', COUNT(*) FROM dbo.PanelMenu m
    JOIN @menuMap mm ON mm.MenuUrl = m.Url
UNION ALL
SELECT N'⚠ آدرس‌های @menuMap که در PanelMenu پیدا نشد', COUNT(*) FROM @menuMap mm
    WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelMenu m WHERE m.Url = mm.MenuUrl);

SELECT r.PersianTitle AS [نقش], COUNT(rp.Id) AS [تعداد مجوز Facility]
FROM dbo.Role r
LEFT JOIN dbo.RolePermission rp ON rp.RoleId = r.Id
LEFT JOIN dbo.Permission p ON p.Id = rp.PermissionId AND p.ServiceName = 'Facility'
WHERE r.IsSystem = 1 AND p.Id IS NOT NULL
GROUP BY r.PersianTitle;

COMMIT;
PRINT N'05 انجام شد.';
