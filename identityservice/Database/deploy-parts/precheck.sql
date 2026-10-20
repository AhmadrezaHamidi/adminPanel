/* ---------- pre-check: nothing is changed; any FAIL stops the deploy before the transaction ---------- */
SET NOCOUNT ON;
DECLARE @Check TABLE (Result VARCHAR(4), Item NVARCHAR(400));

-- SQL Server 2016+ (filtered index, sp_set_session_context); 03 (tests) needs 2017+ (STRING_AGG)
DECLARE @ver INT = CAST(SERVERPROPERTY('ProductMajorVersion') AS INT);
INSERT @Check VALUES (IIF(@ver >= 13, 'OK', 'FAIL'), CONCAT(N'SQL Server major version ', @ver, N' (need 13+, 14+ for 03 tests)'));

-- Base tables and the columns 01/02 use
DECLARE @Need TABLE (Tbl SYSNAME, Col SYSNAME);
INSERT @Need VALUES
 ('PanelUser','Id'), ('PanelUser','IsActive'),
 ('Role','Id'), ('Role','Title'), ('Role','PersianTitle'), ('Role','IsActive'), ('Role','Description'), ('Role','CreatedAt'), ('Role','Kind'),
 ('PanelMenu','Id'), ('PanelMenu','ParentId'), ('PanelMenu','Title'), ('PanelMenu','Url'), ('PanelMenu','ActionName'),
 ('PanelMenu','IsRootMenu'), ('PanelMenu','IsInternalMenu'), ('PanelMenu','CreationTime'), ('PanelMenu','IsActive'),
 ('PanelUserRole','PanelUserId'), ('PanelUserRole','RoleId'),
 ('RolePanelMenu','RoleId'), ('RolePanelMenu','PanelMenuId');
INSERT @Check
SELECT 'FAIL', CONCAT(N'missing Base column dbo.', n.Tbl, N'.', n.Col)
FROM @Need n WHERE COL_LENGTH(CONCAT('dbo.', n.Tbl), n.Col) IS NULL;

IF COL_LENGTH('dbo.PanelMenu', 'ActionName') < 40
    INSERT @Check VALUES ('FAIL', CONCAT(N'PanelMenu.ActionName is ', COL_LENGTH('dbo.PanelMenu', 'ActionName'), N' bytes; keys need 40'));

-- new columns: if they already exist they must have the type 01 creates (re-run is fine)
DECLARE @Cols TABLE (Tbl SYSNAME, Col SYSNAME, TypeName SYSNAME, Len SMALLINT);
INSERT @Cols VALUES ('PanelUser','UserCode','varchar',20), ('PanelUser','BranchCode','nvarchar',100),
 ('PanelUser','BranchName','nvarchar',200), ('PanelUser','CompanyId','varchar',50), ('Role','AllowedScopeType','tinyint',1);
INSERT @Check
SELECT 'FAIL', CONCAT(N'dbo.', c.Tbl, N'.', c.Col, N' exists as ', t.name, N'(', sc.max_length, N'), expected ', c.TypeName, N'(', c.Len, N')')
FROM @Cols c
JOIN sys.columns sc ON sc.object_id = OBJECT_ID(CONCAT('dbo.', c.Tbl)) AND sc.name = c.Col
JOIN sys.types t ON t.user_type_id = sc.user_type_id
WHERE t.name <> c.TypeName OR sc.max_length <> c.Len;

-- object names 01 creates must not belong to another table
INSERT @Check
SELECT 'FAIL', CONCAT(N'object ', o.name, N' already exists on ', OBJECT_NAME(o.parent_object_id))
FROM sys.objects o
WHERE o.name IN ('DF_Role_AllowedScopeType', 'CK_Role_AllowedScopeType') AND o.parent_object_id <> OBJECT_ID('dbo.Role');
INSERT @Check
SELECT 'FAIL', CONCAT(N'index UX_PanelUser_UserCode already exists on ', OBJECT_NAME(i.object_id))
FROM sys.indexes i WHERE i.name = 'UX_PanelUser_UserCode' AND i.object_id <> OBJECT_ID('dbo.PanelUser');

-- data that would make 01 fail (re-run): duplicate user codes, scope values outside 0..2
IF COL_LENGTH('dbo.PanelUser', 'UserCode') IS NOT NULL
    INSERT @Check EXEC (N'IF EXISTS (SELECT 1 FROM dbo.PanelUser WHERE UserCode IS NOT NULL GROUP BY UserCode HAVING COUNT(*) > 1)
                          SELECT ''FAIL'', N''duplicate PanelUser.UserCode values (UX_PanelUser_UserCode cannot be created)''');
IF COL_LENGTH('dbo.Role', 'AllowedScopeType') IS NOT NULL
    INSERT @Check EXEC (N'SELECT ''FAIL'', CONCAT(N''Role.AllowedScopeType outside 0..2: '', COUNT(*)) FROM dbo.Role
                          WHERE AllowedScopeType NOT IN (0, 1, 2) HAVING COUNT(*) > 0');

-- data that would make 02 ambiguous or fail
DECLARE @TabUrls TABLE (Url VARCHAR(200));
INSERT @TabUrls VALUES ('/basic-info'), ('/companies'), ('/personnel'), ('/loan-allocation'), ('/manager-approval'),
 ('/credit-approval'), ('/dashboard'), ('/user-management'), ('/change-log');
INSERT @Check
SELECT 'FAIL', CONCAT(N'more than one root PanelMenu row for tab ', m.Url)
FROM dbo.PanelMenu m JOIN @TabUrls t ON t.Url = m.Url
WHERE m.ParentId IS NULL GROUP BY m.Url HAVING COUNT(*) > 1;

INSERT @Check
SELECT 'FAIL', CONCAT(N'permission key used by more than one PanelMenu row: ', ActionName)
FROM dbo.PanelMenu WHERE ActionName LIKE 'facility.%' OR ActionName LIKE 'admin.%'
GROUP BY ActionName HAVING COUNT(*) > 1;

DECLARE @Roles TABLE (Title VARCHAR(100), PersianTitle NVARCHAR(200));
INSERT @Roles VALUES ('admin', N'ادمین (مدیر سامانه)'), ('digital_branch', N'شعبهٔ دیجیتال'), ('branch_user', N'کاربر شعبه'),
 ('company_manager', N'مدیر شرکت'), ('company_hr', N'منابع انسانی شرکت');
INSERT @Check
SELECT 'FAIL', CONCAT(N'role "', x.Title, N'" already uses the Persian title of new role "', r.Title, N'" (UX_Role_PersianTitle)')
FROM @Roles r JOIN dbo.Role x ON x.PersianTitle = r.PersianTitle AND x.Title <> r.Title
WHERE NOT EXISTS (SELECT 1 FROM dbo.Role e WHERE e.Title = r.Title);
INSERT @Check
SELECT 'INFO', CONCAT(N'existing role "', x.Title, N'" is reused: set active, scope set, its panel-key links synced to the document matrix')
FROM dbo.Role x JOIN @Roles r ON r.Title = x.Title;

SELECT Result, Item FROM @Check ORDER BY CASE Result WHEN 'FAIL' THEN 0 WHEN 'INFO' THEN 1 ELSE 2 END;
IF EXISTS (SELECT 1 FROM @Check WHERE Result = 'FAIL')
BEGIN
    RAISERROR(N'deploy_panel_access: pre-check FAILED (see rows above). Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
ELSE PRINT N'deploy_panel_access: pre-check OK.';
