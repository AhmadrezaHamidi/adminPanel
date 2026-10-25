/* ---------- post-check (inside the transaction): any FAIL rolls everything back ----------
   Expected counts follow 02_panel_access_seed.sql; update them when the document matrix in 02 changes. */
SET NOCOUNT ON;
DECLARE @Post TABLE (Result VARCHAR(4), Item NVARCHAR(400), Actual NVARCHAR(100));
DECLARE @keys INT = (SELECT COUNT(*) FROM dbo.PanelMenu WHERE IsActive = 1 AND (ActionName LIKE 'facility.%' OR ActionName LIKE 'admin.%'));

INSERT @Post SELECT IIF(COUNT(*) = 5, 'OK', 'FAIL'), N'5 new columns exist', COUNT(*)
FROM (VALUES ('dbo.PanelUser','UserCode'), ('dbo.PanelUser','BranchCode'), ('dbo.PanelUser','BranchName'),
             ('dbo.PanelUser','CompanyId'), ('dbo.Role','AllowedScopeType')) c(t, n)
WHERE COL_LENGTH(c.t, c.n) IS NOT NULL;

INSERT @Post SELECT IIF(COUNT(*) = 3, 'OK', 'FAIL'), N'DF/CK on Role.AllowedScopeType + UX_PanelUser_UserCode', COUNT(*)
FROM (SELECT name FROM sys.objects WHERE name IN ('DF_Role_AllowedScopeType', 'CK_Role_AllowedScopeType') AND parent_object_id = OBJECT_ID('dbo.Role')
      UNION ALL SELECT name FROM sys.indexes WHERE name = 'UX_PanelUser_UserCode' AND object_id = OBJECT_ID('dbo.PanelUser')) x;

INSERT @Post SELECT IIF(COUNT(*) = 3, 'OK', 'FAIL'), N'3 indexes of 04 (IX_RolePanelMenu_RoleId/_PanelMenuId, IX_PanelUserRole_RoleId)', COUNT(*)
FROM sys.indexes
WHERE (name IN ('IX_RolePanelMenu_RoleId', 'IX_RolePanelMenu_PanelMenuId') AND object_id = OBJECT_ID('dbo.RolePanelMenu'))
   OR (name = 'IX_PanelUserRole_RoleId' AND object_id = OBJECT_ID('dbo.PanelUserRole'));

INSERT @Post SELECT IIF(COUNT(*) = 9, 'OK', 'FAIL'), N'9 tabs with a view key', COUNT(*)
FROM dbo.PanelMenu m LEFT JOIN dbo.PanelMenu p ON p.Id = m.ParentId
WHERE m.IsActive = 1 AND (m.ActionName LIKE 'facility.%' OR m.ActionName LIKE 'admin.%')
  AND (p.Id IS NULL OR NOT (p.ActionName LIKE 'facility.%' OR p.ActionName LIKE 'admin.%'));  -- تب: ریشه یا زیرمنوی داخلی منوی فرانت

INSERT @Post SELECT IIF(COUNT(*) = 28, 'OK', 'FAIL'), N'28 service rows under the tabs', COUNT(*)
FROM dbo.PanelMenu m JOIN dbo.PanelMenu p ON p.Id = m.ParentId
WHERE m.IsActive = 1 AND (m.ActionName LIKE 'facility.%' OR m.ActionName LIKE 'admin.%')
  AND (p.ActionName LIKE 'facility.%' OR p.ActionName LIKE 'admin.%');

INSERT @Post SELECT IIF(COUNT(*) = 0, 'OK', 'FAIL'), N'no duplicated permission key', COUNT(*)
FROM (SELECT ActionName FROM dbo.PanelMenu WHERE ActionName LIKE 'facility.%' OR ActionName LIKE 'admin.%'
      GROUP BY ActionName HAVING COUNT(*) > 1) d;

DECLARE @Expect TABLE (Title VARCHAR(100), Scope TINYINT, Keys INT);
INSERT @Expect VALUES ('admin', 0, @keys), ('digital_branch', 0, 15), ('branch_user', 1, 17), ('company_manager', 2, 16), ('company_hr', 2, 9);
INSERT @Post
SELECT IIF(r.Id IS NOT NULL AND r.IsActive = 1 AND r.AllowedScopeType = e.Scope AND ISNULL(k.Keys, 0) = e.Keys, 'OK', 'FAIL'),
       CONCAT(N'role ', e.Title, N': active, scope ', e.Scope, N', ', e.Keys, N' keys'),
       CONCAT(N'active=', r.IsActive, N' scope=', r.AllowedScopeType, N' keys=', ISNULL(k.Keys, 0))
FROM @Expect e
LEFT JOIN dbo.Role r ON r.Title = e.Title
OUTER APPLY (SELECT COUNT(*) AS Keys FROM dbo.RolePanelMenu rm JOIN dbo.PanelMenu m ON m.Id = rm.PanelMenuId
             WHERE rm.RoleId = r.Id AND m.IsActive = 1 AND (m.ActionName LIKE 'facility.%' OR m.ActionName LIKE 'admin.%')) k;

SELECT Result, Item, Actual FROM @Post ORDER BY CASE Result WHEN 'FAIL' THEN 0 ELSE 1 END;
IF EXISTS (SELECT 1 FROM @Post WHERE Result = 'FAIL')
BEGIN
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    RAISERROR(N'deploy_panel_access: post-check FAILED (see rows above). Everything was rolled back.', 16, 1);
    SET NOEXEC ON;
END
ELSE PRINT N'deploy_panel_access: post-check OK.';
