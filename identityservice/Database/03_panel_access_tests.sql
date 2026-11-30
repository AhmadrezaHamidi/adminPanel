/* ============================================================================
   03_panel_access_tests.sql — تست‌های SQL ماتریس دسترسی و داستان‌های کاربر
   ----------------------------------------------------------------------------
   بعد از 01، 02 و 02b (کاربران تست؛ بدون 02b تست‌های کاربر FAIL می‌شوند). هیچ چیزی نمی‌نویسد (فقط جدول موقت). خروجی: هر تست یک ردیف PASS/FAIL.
   منطق «دسترسی مؤثر» همان Admin.Api/Authorization/PanelAccessProvider.cs است:
     کلیدها = ActionName ردیف‌های فعال PanelMenu از نقش‌های فعال کاربر فعال
     دامنه  = سراسری اگر یکی از نقش‌ها سراسری است؛ وگرنه شعبه/شرکت خود کاربر؛ بدون شناسه ← هیچ
   ============================================================================ */
SET NOCOUNT ON;

IF OBJECT_ID('tempdb..#Access') IS NOT NULL DROP TABLE #Access;
IF OBJECT_ID('tempdb..#Scope')  IS NOT NULL DROP TABLE #Scope;
IF OBJECT_ID('tempdb..#R')      IS NOT NULL DROP TABLE #R;

-- دامنهٔ هر کاربر
SELECT u.UserName,
       CASE WHEN MIN(r.AllowedScopeType) = 0 THEN 0
            WHEN MIN(r.AllowedScopeType) = MAX(r.AllowedScopeType) THEN MIN(r.AllowedScopeType) END AS ScopeType,
       CASE WHEN MIN(r.AllowedScopeType) = 0 THEN NULL
            WHEN MIN(r.AllowedScopeType) = 1 THEN MAX(u.BranchCode)
            ELSE MAX(u.CompanyId) END AS ScopeId
INTO #Scope
FROM dbo.PanelUser u
JOIN dbo.PanelUserRole ur ON ur.PanelUserId = u.Id
JOIN dbo.Role r ON r.Id = ur.RoleId AND r.IsActive = 1
WHERE u.IsActive = 1
GROUP BY u.UserName;
DELETE FROM #Scope WHERE ScopeType IS NULL OR (ScopeType <> 0 AND ISNULL(ScopeId, '') = '');

-- کلیدهای هر کاربر (فقط کاربرانی که دامنهٔ معتبر دارند)
SELECT DISTINCT u.UserName, m.ActionName AS [Key]
INTO #Access
FROM dbo.PanelUser u
JOIN #Scope s ON s.UserName = u.UserName
JOIN dbo.PanelUserRole ur ON ur.PanelUserId = u.Id
JOIN dbo.Role r ON r.Id = ur.RoleId AND r.IsActive = 1
JOIN dbo.RolePanelMenu rm ON rm.RoleId = r.Id
JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId AND m.IsActive = 1
WHERE m.ActionName LIKE 'facility.%' OR m.ActionName LIKE 'admin.%';

CREATE TABLE #R (No INT IDENTITY, Test NVARCHAR(200), Story NVARCHAR(60), Result VARCHAR(4), Detail NVARCHAR(400));

DECLARE @n INT, @d NVARCHAR(400), @dm NVARCHAR(MAX);
DECLARE @all INT = (SELECT COUNT(*) FROM dbo.PanelMenu WHERE IsActive = 1 AND (ActionName LIKE 'facility.%' OR ActionName LIKE 'admin.%'));

/* --- ساختار --- */
SELECT @n = COUNT(*) FROM (SELECT ActionName FROM dbo.PanelMenu WHERE ActionName LIKE 'facility.%' OR ActionName LIKE 'admin.%' GROUP BY ActionName HAVING COUNT(*) > 1) x;
INSERT #R VALUES (N'هر کلید مجوز فقط یک ردیف PanelMenu دارد', N'ساختار', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'تکراری: ', @n));

SELECT @n = COUNT(*) FROM dbo.PanelMenu WHERE ActionName LIKE 'facility.%' OR ActionName LIKE 'admin.%';
INSERT #R VALUES (N'کاتالوگ: ۹ تب + ۲۸ سرویس = ۳۷ کلید', N'ماتریس', IIF(@n = 37, 'PASS', 'FAIL'), CONCAT(N'کلید: ', @n));

SELECT @n = COUNT(*) FROM dbo.PanelMenu WHERE ActionName IN ('facility.personnel.approve', 'facility.digital-approval.decide');
INSERT #R VALUES (N'کلیدهای حذف‌شده (تأیید پرسنل، تأیید شعبهٔ دیجیتال) در کاتالوگ نیستند', N'تصمیم ۲۰۲۶-۱۰-۲۱', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'ردیف: ', @n));

SELECT @n = COUNT(*) FROM dbo.Role WHERE Title IN ('admin','digital_branch','branch_user','company_manager','company_hr') AND IsActive = 1;
INSERT #R VALUES (N'۵ نقش سند فعال‌اند', N'بخش ۲', IIF(@n = 5, 'PASS', 'FAIL'), CONCAT(N'نقش: ', @n));

SELECT @n = COUNT(*) FROM dbo.Role WHERE (Title = 'branch_user' AND AllowedScopeType <> 1)
   OR (Title IN ('company_manager','company_hr') AND AllowedScopeType <> 2) OR (Title IN ('admin','digital_branch') AND AllowedScopeType <> 0);
INSERT #R VALUES (N'دامنهٔ نقش‌ها: ادمین/دیجیتال سراسری، شعبه، شرکت', N'منطق شخصی‌سازی', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'نادرست: ', @n));

/* --- معیار ۱: هر کسی که سرویسی از یک تب را دارد، خود تب را هم می‌بیند (تب بی‌دسترسی مخفی است) --- */
SELECT @n = COUNT(*) FROM #Access a
JOIN dbo.PanelMenu c ON c.ActionName = a.[Key] AND c.ParentId IS NOT NULL
JOIN dbo.PanelMenu t ON t.Id = c.ParentId
WHERE NOT EXISTS (SELECT 1 FROM #Access v WHERE v.UserName = a.UserName AND v.[Key] = t.ActionName);
INSERT #R VALUES (N'سرویس بدون تب مشاهده وجود ندارد', N'معیار دسترسی ۱', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'موارد: ', @n));

/* --- ادمین --- */
SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'admin.test';
INSERT #R VALUES (N'ادمین همهٔ کلیدها را دارد', N'US-A1', IIF(@n = @all, 'PASS', 'FAIL'), CONCAT(@n, N' از ', @all));

-- بر اساس نقش (نه نام کاربر) تا روی Stage با کاربران واقعی و 02c هم درست باشد
SELECT @n = COUNT(DISTINCT a.UserName) FROM #Access a WHERE a.[Key] = 'facility.basic-info.edit' AND NOT EXISTS (SELECT 1 FROM dbo.PanelUser u JOIN dbo.PanelUserRole ur ON ur.PanelUserId = u.Id JOIN dbo.Role r ON r.Id = ur.RoleId AND r.IsActive = 1 WHERE u.UserName = a.UserName AND r.Title IN ('admin'));
INSERT #R VALUES (N'فقط ادمین اطلاعات پایه را ویرایش می‌کند', N'US-A2', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'دیگران: ', @n));

-- بر اساس نقش (نه نام کاربر) تا روی Stage با کاربران واقعی و 02c هم درست باشد
SELECT @n = COUNT(DISTINCT a.UserName) FROM #Access a WHERE a.[Key] IN ('admin.users.write','admin.roles.write') AND NOT EXISTS (SELECT 1 FROM dbo.PanelUser u JOIN dbo.PanelUserRole ur ON ur.PanelUserId = u.Id JOIN dbo.Role r ON r.Id = ur.RoleId AND r.IsActive = 1 WHERE u.UserName = a.UserName AND r.Title IN ('admin','digital_branch'));
INSERT #R VALUES (N'فقط ادمین و دیجیتال نقش و دسترسی را تغییر می‌دهند', N'US-A3، ماتریس سند', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'دیگران: ', @n));

-- بر اساس نقش (نه نام کاربر) تا روی Stage با کاربران واقعی و 02c هم درست باشد
SELECT @n = COUNT(DISTINCT a.UserName) FROM #Access a WHERE a.[Key] = 'facility.audit.restore' AND NOT EXISTS (SELECT 1 FROM dbo.PanelUser u JOIN dbo.PanelUserRole ur ON ur.PanelUserId = u.Id JOIN dbo.Role r ON r.Id = ur.RoleId AND r.IsActive = 1 WHERE u.UserName = a.UserName AND r.Title IN ('admin'));
INSERT #R VALUES (N'فقط ادمین دکمهٔ بازگردانی دارد', N'US-A4، معیار ۲', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'دیگران: ', @n));

/* --- شعبهٔ دیجیتال --- */
SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'digital.test'
  AND [Key] NOT LIKE '%.view' AND [Key] NOT LIKE '%.read' AND [Key] NOT LIKE '%.export' AND [Key] NOT IN ('admin.users.write','admin.roles.write');
INSERT #R VALUES (N'دیجیتال فقط مشاهده/خروجی (به‌جز تأیید شعبهٔ دیجیتال و مدیریت کاربران)', N'US-C1، C2', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'کلید نوشتنی: ', @n));

SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'digital.test' AND [Key] LIKE 'facility.basic-info.%';
INSERT #R VALUES (N'دیجیتال اطلاعات پایه را نمی‌بیند', N'معیار دسترسی ۳', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'کلید: ', @n));

SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'digital.test' AND [Key] IN ('admin.users.read','admin.roles.read','admin.users.write','admin.roles.write');
INSERT #R VALUES (N'دیجیتال کاربران و نقش‌ها را می‌بیند و ویرایش می‌کند', N'ماتریس سند (ویرایش/ افزودن/ غیرفعالسازی)', IIF(@n = 4, 'PASS', 'FAIL'), CONCAT(N'کلید: ', @n));

SELECT @n = COUNT(*) FROM #Scope WHERE UserName = 'digital.test' AND ScopeType = 0;
INSERT #R VALUES (N'دیجیتال دامنهٔ سراسری دارد (همهٔ شرکت‌ها)', N'US-C1', IIF(@n = 1, 'PASS', 'FAIL'), NULL);

/* --- کاربر شعبه --- */
SELECT @d = CONCAT(ScopeType, ':', ScopeId) FROM #Scope WHERE UserName = 'branch.test';
INSERT #R VALUES (N'کاربر شعبه فقط شعبهٔ خودش (150002)', N'US-B1، معیار ۵', IIF(@d = N'1:150002', 'PASS', 'FAIL'), @d);

SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'branch.test' AND [Key] IN
 ('facility.companies.create','facility.companies.view','facility.companies.balance.edit','facility.companies.documents.upload',
  'facility.companies.contract.cancel','facility.credit-approval.approve','facility.credit-approval.reject');
INSERT #R VALUES (N'شعبه: ثبت/جستجو شرکت، میانگین، مستند، لغو، تأیید/رد اعتبارات', N'US-B2..B8', IIF(@n = 7, 'PASS', 'FAIL'), CONCAT(@n, N' از ۷'));

SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'branch.test' AND ([Key] LIKE 'facility.personnel.%' OR [Key] = 'facility.loans.create');
INSERT #R VALUES (N'شعبه پرسنل و ثبت وام ندارد', N'ماتریس', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'کلید: ', @n));

/* --- مدیر شرکت --- */
SELECT @d = CONCAT(ScopeType, ':', ScopeId) FROM #Scope WHERE UserName = 'manager.test';
INSERT #R VALUES (N'مدیر شرکت فقط شرکت خودش (1)', N'معیار دسترسی ۴', IIF(@d = N'2:1', 'PASS', 'FAIL'), @d);

SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'manager.test' AND [Key] IN
 ('facility.loans.credit.view','facility.loans.create','facility.loans.members.edit',
  'facility.loans.cancel','facility.manager-approval.approve','facility.dashboard.view','facility.audit.view');
INSERT #R VALUES (N'مدیر: اعتبار، ثبت، افزودن/حذف، لغو، تأیید وام، داشبورد، گزارش', N'US-D2..D7', IIF(@n = 7, 'PASS', 'FAIL'), CONCAT(@n, N' از ۷'));

SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'manager.test' AND [Key] LIKE 'facility.credit-approval.%';
INSERT #R VALUES (N'مدیر شرکت تأیید اعتبارات ندارد', N'قاعدهٔ فرایندی ۳', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'کلید: ', @n));

/* --- منابع انسانی --- */
SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'hr.test' AND [Key] IN
 ('facility.personnel.create','facility.personnel.edit','facility.personnel.delete','facility.personnel.upload','facility.loans.create');
INSERT #R VALUES (N'HR: معرفی/ویرایش/حذف/اکسل پرسنل و ثبت اولیهٔ وام', N'US-E1..E5', IIF(@n = 5, 'PASS', 'FAIL'), CONCAT(@n, N' از ۵'));

SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'hr.test' AND [Key] IN
 ('facility.dashboard.view','facility.audit.view','facility.loans.cancel');
INSERT #R VALUES (N'HR داشبورد، گزارش و لغو ندارد', N'معیار پرسنل ۵', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'کلید: ', @n));

SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'hr.test' AND [Key] = 'facility.loans.credit.view';
INSERT #R VALUES (N'HR بنر و اعتبار طرح‌ها را می‌بیند', N'US-E4', IIF(@n = 1, 'PASS', 'FAIL'), NULL);

/* --- موارد مرزی --- */
SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'inactive.test';
INSERT #R VALUES (N'کاربر غیرفعال هیچ دسترسی ندارد', N'امنیت', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'کلید: ', @n));

SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'noscope.test';
INSERT #R VALUES (N'نقش شعبه بدون کد شعبه ← هیچ دسترسی (بسته)', N'معیار دسترسی ۵', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'کلید: ', @n));

SELECT @n = COUNT(*) FROM #Access WHERE UserName = 'hr2.test' AND [Key] = 'facility.loans.create';
SELECT @d = CONCAT(N'loans.create: ', @n, N'، personnel.create: ', (SELECT COUNT(*) FROM #Access WHERE UserName = 'hr2.test' AND [Key] = 'facility.personnel.create'));
INSERT #R VALUES (N'نقش شخصی: سلب «ثبت وام» فقط برای یک کاربر', N'US-A3', IIF(@n = 0 AND @d LIKE N'%personnel.create: 1', 'PASS', 'FAIL'), @d);

SET @n = (SELECT COUNT(*) FROM (SELECT Email FROM dbo.PanelUser
          WHERE IsActive = 1 AND Email IS NOT NULL GROUP BY Email HAVING COUNT(*) > 1) d);
INSERT #R VALUES (N'ایمیل کاربران فعال یکتاست (قید Base)', N'ساختار', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'تکراری: ', @n));

/* --- ساختار دادهٔ دامنه و ماتریس (همهٔ نقش‌ها، نه فقط ۵ نقش سند) --- */
-- نقش شعبه‌ای ← کاربرانش کد شعبه دارند؛ نقش شرکتی ← شناسهٔ شرکت. noscope.test عمداً بدون شعبه است (معیار ۵، بالا).
SELECT @n = COUNT(*), @dm = STRING_AGG(CAST(CONCAT(u.UserName, N'/', r.Title) AS NVARCHAR(MAX)), N', ')
FROM dbo.PanelUser u
JOIN dbo.PanelUserRole ur ON ur.PanelUserId = u.Id
JOIN dbo.Role r ON r.Id = ur.RoleId AND r.IsActive = 1
WHERE u.IsActive = 1 AND u.UserName <> 'noscope.test'
  AND ((r.AllowedScopeType = 1 AND ISNULL(u.BranchCode, '') = '') OR (r.AllowedScopeType = 2 AND ISNULL(u.CompanyId, '') = ''));
INSERT #R VALUES (N'هر نقش شعبه‌ای/شرکتی: کاربرانش شناسهٔ همان دامنه را دارند', N'معیار دسترسی ۴، ۵', IIF(@n = 0, 'PASS', 'FAIL'), ISNULL(LEFT(@dm, 400), N'-'));

-- دامنهٔ مخلوط (شعبه + شرکت بدون نقش سراسری) کاربر را بی‌دسترسی می‌کند
SELECT @n = COUNT(*), @dm = STRING_AGG(CAST(x.UserName AS NVARCHAR(MAX)), N', ')
FROM (SELECT u.UserName FROM dbo.PanelUser u
      JOIN dbo.PanelUserRole ur ON ur.PanelUserId = u.Id
      JOIN dbo.Role r ON r.Id = ur.RoleId AND r.IsActive = 1
      WHERE u.IsActive = 1 GROUP BY u.UserName
      HAVING MIN(r.AllowedScopeType) > 0 AND MIN(r.AllowedScopeType) <> MAX(r.AllowedScopeType)) x;
INSERT #R VALUES (N'هیچ کاربر فعالی نقش شعبه‌ای و شرکتی را با هم ندارد', N'منطق شخصی‌سازی', IIF(@n = 0, 'PASS', 'FAIL'), ISNULL(LEFT(@dm, 400), N'-'));

-- هر ردیف سرویس زیر یک تب فعال کلیددار است
SELECT @n = COUNT(*), @dm = STRING_AGG(CAST(c.ActionName AS NVARCHAR(MAX)), N', ')
FROM dbo.PanelMenu c
LEFT JOIN dbo.PanelMenu t ON t.Id = c.ParentId
WHERE c.ParentId IS NOT NULL AND (c.ActionName LIKE 'facility.%' OR c.ActionName LIKE 'admin.%')
  AND c.Url IS NULL AND NOT EXISTS (SELECT 1 FROM dbo.PanelMenu x WHERE x.ParentId = c.Id)  -- سرویس (برگ)
  AND (t.Id IS NULL OR t.IsActive = 0
       OR NOT (t.ActionName LIKE 'facility.%' OR t.ActionName LIKE 'admin.%'));
INSERT #R VALUES (N'هر سرویس زیر یک تب فعال کلیددار است', N'ساختار', IIF(@n = 0, 'PASS', 'FAIL'), ISNULL(LEFT(@dm, 400), N'-'));

-- ماتریس فقط به ردیف‌های فعال اشاره می‌کند (دسترسی بی‌اثر/فراموش‌شده نمی‌ماند)
SELECT @n = COUNT(*), @dm = STRING_AGG(CAST(CONCAT(r.Title, N'/', m.ActionName) AS NVARCHAR(MAX)), N', ')
FROM dbo.RolePanelMenu rm
JOIN dbo.Role r ON r.Id = rm.RoleId
JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId
WHERE (m.ActionName LIKE 'facility.%' OR m.ActionName LIKE 'admin.%') AND (m.IsActive = 0 OR r.IsActive = 0);
INSERT #R VALUES (N'ماتریس فقط نقش و کلید فعال دارد', N'ساختار', IIF(@n = 0, 'PASS', 'FAIL'), ISNULL(LEFT(@dm, 400), N'-'));

/* --- دامنه در برابر کاربران، برای هر نقش سند --- */
-- every document role: has active test users, each with the id its scope needs, and the effective scope is that id
DECLARE @RoleScope TABLE (Title VARCHAR(100), Scope TINYINT);
INSERT @RoleScope VALUES ('admin', 0), ('digital_branch', 0), ('branch_user', 1), ('company_manager', 2), ('company_hr', 2);
INSERT #R
SELECT CONCAT(N'دامنهٔ کاربران نقش ', e.Title, N' (', e.Scope, N')'), N'منطق شخصی‌سازی',
       IIF(ISNULL(x.Users, 0) > 0 AND ISNULL(x.Bad, 0) = 0, 'PASS', 'FAIL'),
       CONCAT(N'کاربر: ', ISNULL(x.Users, 0), N'، دامنهٔ نادرست: ', ISNULL(x.Bad, 0), ISNULL(N' (' + LEFT(x.BadList, 300) + N')', N''))
FROM @RoleScope e
OUTER APPLY (
    SELECT COUNT(*) AS Users, SUM(b.Bad) AS Bad,
           STRING_AGG(IIF(b.Bad = 1, CAST(u.UserName AS NVARCHAR(MAX)), NULL), N', ') AS BadList
    FROM dbo.PanelUser u
    JOIN dbo.PanelUserRole ur ON ur.PanelUserId = u.Id
    JOIN dbo.Role r ON r.Id = ur.RoleId AND r.IsActive = 1 AND r.Title = e.Title
    LEFT JOIN #Scope s ON s.UserName = u.UserName
    CROSS APPLY (SELECT IIF(s.UserName IS NULL OR s.ScopeType <> e.Scope
                     OR ISNULL(s.ScopeId, N'') <> ISNULL(CASE e.Scope WHEN 1 THEN u.BranchCode WHEN 2 THEN u.CompanyId END, N''), 1, 0) AS Bad) b
    WHERE u.IsActive = 1 AND u.UserName <> 'noscope.test') x;

-- two users of the same scoped role in different branches/companies do not share a scope (data isolation)
SELECT @d = CONCAT((SELECT CONCAT(ScopeType, ':', ScopeId) FROM #Scope WHERE UserName = 'branch2.test'), N' / ',
                   (SELECT CONCAT(ScopeType, ':', ScopeId) FROM #Scope WHERE UserName = 'manager3.test'));
INSERT #R VALUES (N'جداسازی: شعبهٔ ونک 150003 و مدیر شرکت 3 دامنهٔ خودشان را دارند', N'معیار دسترسی ۴، ۵',
                  IIF(@d = N'1:150003 / 2:3', 'PASS', 'FAIL'), @d);

/* --- کلید تکراری و ردیف یتیم --- */
-- the same role -> key link twice (Base has no unique index on RolePanelMenu (RoleId, PanelMenuId))
SELECT @n = COUNT(*), @dm = STRING_AGG(CAST(CONCAT(x.RoleId, N'/', x.PanelMenuId) AS NVARCHAR(MAX)), N', ')
FROM (SELECT rm.RoleId, rm.PanelMenuId FROM dbo.RolePanelMenu rm
      JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId
      WHERE m.ActionName LIKE 'facility.%' OR m.ActionName LIKE 'admin.%'
      GROUP BY rm.RoleId, rm.PanelMenuId HAVING COUNT(*) > 1) x;
INSERT #R VALUES (N'هر ارتباط نقش × کلید فقط یک ردیف RolePanelMenu دارد', N'ساختار', IIF(@n = 0, 'PASS', 'FAIL'), ISNULL(LEFT(@dm, 400), N'-'));

SELECT @n = COUNT(*) FROM (SELECT PanelUserId, RoleId FROM dbo.PanelUserRole GROUP BY PanelUserId, RoleId HAVING COUNT(*) > 1) x;
INSERT #R VALUES (N'هر نقش کاربر فقط یک ردیف PanelUserRole دارد', N'ساختار', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'تکراری: ', @n));

SELECT @n = COUNT(*) FROM (SELECT Title FROM dbo.Role GROUP BY Title HAVING COUNT(*) > 1) x;
INSERT #R VALUES (N'عنوان نقش یکتاست', N'ساختار', IIF(@n = 0, 'PASS', 'FAIL'), CONCAT(N'تکراری: ', @n));

SELECT @n = COUNT(*), @dm = STRING_AGG(CAST(CONCAT(rm.Id, N':', rm.RoleId, N'/', rm.PanelMenuId) AS NVARCHAR(MAX)), N', ')
FROM dbo.RolePanelMenu rm
WHERE NOT EXISTS (SELECT 1 FROM dbo.Role r WHERE r.Id = rm.RoleId)
   OR NOT EXISTS (SELECT 1 FROM dbo.PanelMenu m WHERE m.Id = rm.PanelMenuId);
INSERT #R VALUES (N'RolePanelMenu یتیم (نقش یا منوی حذف‌شده) ندارد', N'ساختار', IIF(@n = 0, 'PASS', 'FAIL'), ISNULL(LEFT(@dm, 400), N'-'));

SELECT @n = COUNT(*), @dm = STRING_AGG(CAST(CONCAT(ur.Id, N':', ur.PanelUserId, N'/', ur.RoleId) AS NVARCHAR(MAX)), N', ')
FROM dbo.PanelUserRole ur
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUser u WHERE u.Id = ur.PanelUserId)
   OR NOT EXISTS (SELECT 1 FROM dbo.Role r WHERE r.Id = ur.RoleId);
INSERT #R VALUES (N'PanelUserRole یتیم (کاربر یا نقش حذف‌شده) ندارد', N'ساختار', IIF(@n = 0, 'PASS', 'FAIL'), ISNULL(LEFT(@dm, 400), N'-'));

SELECT @n = COUNT(*), @dm = STRING_AGG(CAST(c.ActionName AS NVARCHAR(MAX)), N', ')
FROM dbo.PanelMenu c
WHERE c.ParentId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.PanelMenu p WHERE p.Id = c.ParentId);
INSERT #R VALUES (N'PanelMenu یتیم (والد حذف‌شده) ندارد', N'ساختار', IIF(@n = 0, 'PASS', 'FAIL'), ISNULL(LEFT(@dm, 400), N'-'));

-- foreign keys that exist on the access tables must be enabled and trusted (otherwise orphans can come back)
SELECT @n = COUNT(*), @dm = STRING_AGG(CAST(fk.name AS NVARCHAR(MAX)), N', ')
FROM sys.foreign_keys fk
WHERE fk.parent_object_id IN (OBJECT_ID('dbo.RolePanelMenu'), OBJECT_ID('dbo.PanelUserRole'), OBJECT_ID('dbo.PanelMenu'))
  AND (fk.is_disabled = 1 OR fk.is_not_trusted = 1);
INSERT #R VALUES (N'کلیدهای خارجی جدول‌های دسترسی فعال و معتبرند', N'ساختار', IIF(@n = 0, 'PASS', 'FAIL'), ISNULL(LEFT(@dm, 400), N'-'));

/* --- تب‌های هر نقش مطابق ماتریس سند --- */
DECLARE @Tabs TABLE (UserName NVARCHAR(100), Expected NVARCHAR(400));
INSERT @Tabs VALUES
 ('admin.test',   N'admin.users.read,facility.audit.view,facility.basic-info.view,facility.companies.view,facility.credit-approval.view,facility.dashboard.view,facility.loans.view,facility.manager-approval.view,facility.personnel.view'),
 ('digital.test', N'admin.users.read,facility.audit.view,facility.companies.view,facility.credit-approval.view,facility.dashboard.view,facility.loans.view,facility.manager-approval.view,facility.personnel.view'),
 ('branch.test',  N'facility.audit.view,facility.companies.view,facility.credit-approval.view,facility.dashboard.view,facility.loans.view'),
 ('manager.test', N'facility.audit.view,facility.dashboard.view,facility.loans.view,facility.manager-approval.view,facility.personnel.view'),
 ('hr.test',      N'facility.loans.view,facility.personnel.view');
INSERT #R
SELECT CONCAT(N'تب‌های ', t.UserName, N' مطابق ماتریس'), N'معیار دسترسی ۱',
       IIF(ISNULL(x.Actual, '') = t.Expected, 'PASS', 'FAIL'), x.Actual
FROM @Tabs t
OUTER APPLY (SELECT STRING_AGG(a.[Key], ',') WITHIN GROUP (ORDER BY a.[Key]) AS Actual
             FROM #Access a JOIN dbo.PanelMenu m ON m.ActionName = a.[Key]
             LEFT JOIN dbo.PanelMenu p ON p.Id = m.ParentId
             WHERE (p.Id IS NULL OR NOT (p.ActionName LIKE 'facility.%' OR p.ActionName LIKE 'admin.%'))
               AND a.UserName = t.UserName) x;

SELECT No, Result, Story, Test, Detail FROM #R ORDER BY No;
SELECT COUNT(*) AS Total, SUM(IIF(Result = 'PASS', 1, 0)) AS Passed, SUM(IIF(Result = 'FAIL', 1, 0)) AS Failed FROM #R;
