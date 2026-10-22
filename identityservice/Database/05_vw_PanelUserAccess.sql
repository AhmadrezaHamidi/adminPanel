/* ============================================================================
   05_vw_PanelUserAccess.sql — ویو بررسی دسترسی کاربران پنل (پشتیبانی/DBA؛ برنامه از آن استفاده نمی‌کند)
   ----------------------------------------------------------------------------
   هر کاربر پنل با نقش‌ها، دامنهٔ مؤثر و کلیدهای مجوزش، با همان قاعدهٔ Admin.Api/Authorization/PanelAccessProvider:
     - فقط نقش‌های فعال؛ کلیدها = ActionName ِ ردیف‌های فعال PanelMenu با پیشوند facility. یا admin.
     - دامنه فقط از نقش‌هایی که کلید پنل می‌دهند (نقش بی‌کلید با «[بدون کلید]» در Roles نشان داده می‌شود)
     - دامنه: اگر یکی از نقش‌ها سراسری است سراسری؛ وگرنه همهٔ نقش‌ها باید یک نوع باشند (شعبه یا شرکت)
       و کاربر BranchCode یا CompanyId داشته باشد، وگرنه دسترسی بسته است (401).
   AccessStatus همان نتیجه‌ای است که کاربر در پنل می‌گیرد.
   PasswordHash عمداً در ویو نیست.
   بعد از 01 و 02 (یا deploy_panel_access.sql). SQL Server 2017+ (STRING_AGG). چند بار اجرا شود همان نتیجه را می‌دهد.

   مثال:
     SELECT UserName, Roles, EffectiveScope, KeyCount, AccessStatus FROM dbo.vw_PanelUserAccess ORDER BY PanelUserId;
     SELECT * FROM dbo.vw_PanelUserAccess WHERE UserActive = 0 OR ScopeClosed = 1 OR KeyCount = 0;   -- کسانی که مشکل دارند
   ============================================================================ */
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

CREATE OR ALTER VIEW dbo.vw_PanelUserAccess
AS
WITH RoleKeys AS
(
    /* کلیدهای پنل هر نقش (همان GetActiveRoleKeysAsync) */
    SELECT DISTINCT rm.RoleId, m.ActionName
    FROM dbo.RolePanelMenu rm
    JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId AND m.IsActive = 1
    WHERE m.ActionName LIKE 'facility.%' OR m.ActionName LIKE 'admin.%'
),
UserRoles AS
(
    SELECT ur.PanelUserId, r.Id AS RoleId, r.Title, r.PersianTitle, r.AllowedScopeType, r.IsActive,
           CASE WHEN EXISTS (SELECT 1 FROM RoleKeys k WHERE k.RoleId = r.Id) THEN 1 ELSE 0 END AS HasKeys
    FROM dbo.PanelUserRole ur
    JOIN dbo.Role r ON r.Id = ur.RoleId
),
UserKeys AS
(
    SELECT DISTINCT ur.PanelUserId, k.ActionName
    FROM UserRoles ur
    JOIN RoleKeys k ON k.RoleId = ur.RoleId
    WHERE ur.IsActive = 1
)
SELECT
    pu.Id AS PanelUserId, pu.UserName, pu.Email, pu.IsActive AS UserActive, pu.CreationTime,
    pu.UserCode, pu.BranchCode, pu.BranchName, pu.CompanyId,
    p.Id AS PersonId, LTRIM(CONCAT(p.FirstName, N' ', p.LastName)) AS FullName, p.NationalCode, p.MobileNumber,
    r.Roles,
    r.ActiveRoleCount,
    s.EffectiveScope,
    s.ScopeClosed,
    k.KeyCount,
    k.PermissionKeys,
    CASE
        WHEN pu.IsActive = 0                   THEN N'⛔ کاربر غیرفعال'
        WHEN s.ScopeClosed = 1                 THEN N'⛔ دسترسی بسته: ' + s.EffectiveScope
        WHEN ISNULL(k.KeyCount, 0) = 0         THEN N'⚠ وارد می‌شود ولی هیچ تبی نمی‌بیند'
        ELSE N'✅ OK'
    END AS AccessStatus
FROM dbo.PanelUser pu
LEFT JOIN dbo.Person p ON p.Id = pu.PersonId
OUTER APPLY
(
    /* دامنه فقط از نقش‌های فعالی که کلید پنل می‌دهند (نقش‌های قدیمی بی‌کلید مثل SuperAdmin با AllowedScopeType پیش‌فرض ۰
       دامنه را سراسری نکنند)؛ اگر هیچ نقشی کلید ندارد، همهٔ نقش‌های فعال — همان قاعدهٔ PanelAccessProvider */
    SELECT STRING_AGG(CAST(CONCAT(x.Title, N' (', x.PersianTitle, N')', IIF(x.IsActive = 0, N' [غیرفعال]', N''),
                                  IIF(x.IsActive = 1 AND x.HasKeys = 0, N' [بدون کلید]', N'')) AS NVARCHAR(MAX)),
                      CAST(N' | ' AS NVARCHAR(10))) AS Roles,
           SUM(CASE WHEN x.IsActive = 1 THEN 1 ELSE 0 END) AS ActiveRoleCount,
           MAX(CASE WHEN x.IsActive = 1 AND x.AllowedScopeType = 0 AND (x.HasKeys = 1 OR kr.KeyedRoles = 0) THEN 1 ELSE 0 END) AS HasGlobal,
           COUNT(DISTINCT CASE WHEN x.IsActive = 1 AND (x.HasKeys = 1 OR kr.KeyedRoles = 0) THEN x.AllowedScopeType END) AS ScopeTypeCount,
           MAX(CASE WHEN x.IsActive = 1 AND (x.HasKeys = 1 OR kr.KeyedRoles = 0) THEN x.AllowedScopeType END) AS ScopeType
    FROM UserRoles x
    CROSS APPLY (SELECT COUNT(*) AS KeyedRoles FROM UserRoles y WHERE y.PanelUserId = pu.Id AND y.IsActive = 1 AND y.HasKeys = 1) kr
    WHERE x.PanelUserId = pu.Id
) r
OUTER APPLY
(
    SELECT COUNT(*) AS KeyCount,
           STRING_AGG(CAST(uk.ActionName AS NVARCHAR(MAX)), CAST(N', ' AS NVARCHAR(10))) WITHIN GROUP (ORDER BY uk.ActionName) AS PermissionKeys
    FROM UserKeys uk
    WHERE uk.PanelUserId = pu.Id
) k
CROSS APPLY
(
    /* ScopeClosed جدا حساب می‌شود: مقایسهٔ متن با «⛔» در collationهای قدیمی (مثل SQL_Latin1_General_CP1_CI_AS)
       برای همهٔ ردیف‌ها درست درمی‌آید، چون آن نویسه در مقایسه وزن ندارد. */
    SELECT
        ScopeClosed = CASE
            WHEN ISNULL(r.ActiveRoleCount, 0) = 0 THEN 1
            WHEN r.HasGlobal = 1                  THEN 0
            WHEN r.ScopeTypeCount > 1             THEN 1
            WHEN r.ScopeType = 1 THEN IIF(NULLIF(LTRIM(pu.BranchCode), N'') IS NULL, 1, 0)
            ELSE IIF(NULLIF(LTRIM(pu.CompanyId), '') IS NULL, 1, 0)
        END,
        EffectiveScope = CASE
            WHEN ISNULL(r.ActiveRoleCount, 0) = 0 THEN N'بدون نقش فعال'
            WHEN r.HasGlobal = 1                  THEN N'سراسری'
            WHEN r.ScopeTypeCount > 1             THEN N'نقش‌های شعبه و شرکت با هم'
            WHEN r.ScopeType = 1 THEN IIF(NULLIF(LTRIM(pu.BranchCode), N'') IS NULL, N'نقش شعبه بدون BranchCode',
                                          CONCAT(N'شعبه: ', pu.BranchCode, N' - ', pu.BranchName))
            ELSE IIF(NULLIF(LTRIM(pu.CompanyId), '') IS NULL, N'نقش شرکت بدون CompanyId', CONCAT(N'شرکت: ', pu.CompanyId))
        END
) s;
GO

PRINT N'05_vw_PanelUserAccess: dbo.vw_PanelUserAccess آماده است.';
