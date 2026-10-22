/* ============================================================================
   06_assign_panel_users.sql — نقش و دامنهٔ کاربران واقعی پنل (Stage / عملیاتی)
   ----------------------------------------------------------------------------
   بعد از deploy_panel_access.sql (یا 01 + 02). فقط کاربرانی را که در @Assign هستند تغییر می‌دهد؛ کاربر جدید نمی‌سازد
   (کاربر باید از قبل در PanelUser باشد، مثلاً از فرم «تعریف کاربر» پنل).

   برای هر ردیف @Assign:
     - BranchCode / BranchName / CompanyId / UserCode کاربر به‌روز می‌شود (NULL = بدون تغییر)
     - نقش‌های کاربر از این ۵ نقش (admin، digital_branch، branch_user، company_manager، company_hr) با همین یکی جایگزین می‌شود؛
       نقش‌های دیگر کاربر (قدیمی یا شخصی) دست نمی‌خورند، مگر @RemoveOtherRoles = 1
   قاعده‌ها (همان PanelAccessProvider؛ اگر برقرار نباشند کاربر 401 می‌گیرد، پس اسکریپت قبل از تغییر خطا می‌دهد):
     branch_user                       → BranchCode لازم است
     company_manager / company_hr      → CompanyId لازم است (شناسهٔ شرکت در دیتابیس Facility: SELECT Id, Name FROM panel.Companies)

   اجرا: اول با @Apply = 0 (پیش‌نمایش، بدون تغییر)، خروجی را ببینید، بعد @Apply = 1.
     sqlcmd -S <server> -d <IdentityDb> -E -b -I -f 65001 -i 06_assign_panel_users.sql
   ============================================================================ */
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

DECLARE @Apply            BIT = 0;   -- ⚠ 0 = فقط پیش‌نمایش؛ 1 = اعمال
DECLARE @RemoveOtherRoles BIT = 0;   -- 1 = نقش‌های دیگر کاربر (غیر از ۵ نقش سند) هم برداشته شوند

DECLARE @Assign TABLE (
    UserName   NVARCHAR(100) NOT NULL PRIMARY KEY,
    RoleTitle  VARCHAR(100)  NOT NULL,
    BranchCode NVARCHAR(50)  NULL,
    BranchName NVARCHAR(100) NULL,
    CompanyId  VARCHAR(50)   NULL,
    UserCode   VARCHAR(20)   NULL);

/* ⚠ کاربران Stage را این‌جا بگذارید ------------------------------------------------------------ */
INSERT @Assign (UserName, RoleTitle, BranchCode, BranchName, CompanyId, UserCode) VALUES
 (N'admin', 'admin', N'150000', N'ستاد مرکزی', NULL, NULL);
-- (N'user.branch',  'branch_user',     N'150002', N'شعبه بازار تهران', NULL, NULL),
-- (N'user.manager', 'company_manager', N'150002', N'شعبه بازار تهران', '1',  NULL),
-- (N'user.hr',      'company_hr',      N'150002', N'شعبه بازار تهران', '1',  NULL),
-- (N'user.digital', 'digital_branch',  N'150001', N'شعبهٔ دیجیتال',    NULL, NULL);
/* ---------------------------------------------------------------------------------------------- */

DECLARE @DocRoles TABLE (Title VARCHAR(100) PRIMARY KEY);
INSERT @DocRoles VALUES ('admin'), ('digital_branch'), ('branch_user'), ('company_manager'), ('company_hr');

/* ---------- ۱. بررسی (بدون تغییر) ---------- */
DECLARE @Problems TABLE (UserName NVARCHAR(100), Problem NVARCHAR(300));

INSERT @Problems SELECT a.UserName, N'کاربر در PanelUser نیست'
FROM @Assign a WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUser u WHERE u.UserName = a.UserName);

INSERT @Problems SELECT a.UserName, CONCAT(N'نقش «', a.RoleTitle, N'» نیست یا جزو ۵ نقش سند نیست (اول deploy_panel_access.sql)')
FROM @Assign a WHERE a.RoleTitle NOT IN (SELECT Title FROM @DocRoles)
                  OR NOT EXISTS (SELECT 1 FROM dbo.Role r WHERE r.Title = a.RoleTitle AND r.IsActive = 1);

INSERT @Problems SELECT a.UserName, N'نقش شعبه بدون BranchCode'
FROM @Assign a LEFT JOIN dbo.PanelUser u ON u.UserName = a.UserName
JOIN dbo.Role r ON r.Title = a.RoleTitle AND r.AllowedScopeType = 1
WHERE NULLIF(LTRIM(COALESCE(a.BranchCode, u.BranchCode)), N'') IS NULL;

INSERT @Problems SELECT a.UserName, N'نقش شرکت بدون CompanyId'
FROM @Assign a LEFT JOIN dbo.PanelUser u ON u.UserName = a.UserName
JOIN dbo.Role r ON r.Title = a.RoleTitle AND r.AllowedScopeType = 2
WHERE NULLIF(LTRIM(COALESCE(a.CompanyId, u.CompanyId)), '') IS NULL;

INSERT @Problems SELECT a.UserName, CONCAT(N'UserCode «', a.UserCode, N'» مال کاربر دیگری است')
FROM @Assign a JOIN dbo.PanelUser o ON o.UserCode = a.UserCode AND o.UserName <> a.UserName
WHERE a.UserCode IS NOT NULL;

/* پیش‌نمایش */
SELECT a.UserName, u.Id AS PanelUserId, a.RoleTitle,
       COALESCE(a.BranchCode, u.BranchCode) AS BranchCode, COALESCE(a.CompanyId, u.CompanyId) AS CompanyId,
       (SELECT STRING_AGG(r.Title, N', ') FROM dbo.PanelUserRole ur JOIN dbo.Role r ON r.Id = ur.RoleId WHERE ur.PanelUserId = u.Id) AS CurrentRoles,
       ISNULL((SELECT STRING_AGG(p.Problem, N' | ') FROM @Problems p WHERE p.UserName = a.UserName), N'✅') AS [Check]
FROM @Assign a LEFT JOIN dbo.PanelUser u ON u.UserName = a.UserName
ORDER BY a.UserName;

IF EXISTS (SELECT 1 FROM @Problems)
BEGIN
    RAISERROR(N'06_assign_panel_users: مشکل در ستون Check بالا؛ چیزی تغییر نکرد.', 16, 1);
    RETURN;
END;

IF @Apply = 0
BEGIN
    PRINT N'06_assign_panel_users: پیش‌نمایش بدون مشکل. برای اعمال @Apply = 1 بگذارید.';
    RETURN;
END;

/* ---------- ۲. اعمال (یک تراکنش) ---------- */
BEGIN TRANSACTION;

UPDATE u SET
    u.BranchCode = COALESCE(a.BranchCode, u.BranchCode),
    u.BranchName = COALESCE(a.BranchName, u.BranchName),
    u.CompanyId  = COALESCE(a.CompanyId,  u.CompanyId),
    u.UserCode   = COALESCE(a.UserCode,   u.UserCode)
FROM dbo.PanelUser u JOIN @Assign a ON a.UserName = u.UserName;

DELETE ur
FROM dbo.PanelUserRole ur
JOIN dbo.PanelUser u ON u.Id = ur.PanelUserId
JOIN @Assign a ON a.UserName = u.UserName
JOIN dbo.Role r ON r.Id = ur.RoleId
WHERE r.Title <> a.RoleTitle
  AND (r.Title IN (SELECT Title FROM @DocRoles) OR @RemoveOtherRoles = 1);

INSERT dbo.PanelUserRole (PanelUserId, RoleId)
SELECT u.Id, r.Id
FROM @Assign a
JOIN dbo.PanelUser u ON u.UserName = a.UserName
JOIN dbo.Role r ON r.Title = a.RoleTitle
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUserRole x WHERE x.PanelUserId = u.Id AND x.RoleId = r.Id);

COMMIT TRANSACTION;

/* ---------- ۳. نتیجه (همان قاعدهٔ پنل؛ ویو 05) ---------- */
IF OBJECT_ID(N'dbo.vw_PanelUserAccess', N'V') IS NOT NULL
BEGIN
    SELECT UserName INTO #assigned FROM @Assign;
    EXEC(N'SELECT v.UserName, v.Roles, v.EffectiveScope, v.KeyCount, v.AccessStatus
           FROM dbo.vw_PanelUserAccess v WHERE v.UserName IN (SELECT UserName FROM #assigned) ORDER BY v.UserName;');
    DROP TABLE #assigned;
END;
PRINT N'06_assign_panel_users: اعمال شد. کاربران باید یک بار خارج و دوباره وارد شوند (کش دسترسی در Facility حداکثر ۵ ثانیه).';
GO
