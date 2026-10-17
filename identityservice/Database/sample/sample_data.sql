/* =====================================================================
   داده‌ی نمونه‌ی چند ردیفی برای هر جدول دیتابیس Identity (فقط توسعه/تست)

   - برای هر ۱۲ جدول چند ردیف می‌گذارد؛ همه با نشانه‌ی sample ساخته می‌شوند.
   - Idempotent: اجرای دوباره چیزی تکراری نمی‌سازد.
   - رمز کاربران نمونه از رمز کاربر admin همین دیتابیس کپی می‌شود (در اسکریپت رمزی نیست)؛
     پس کاربر نمونه با همان رمز admin وارد می‌شود. اگر کاربر admin نیست اسکریپت متوقف می‌شود.
   - پاک‌کردن: @Cleanup = 1

   اجرا:
     sqlcmd -S .\SQLEXPRESS -E -C -I -d IdentityDev -i identityservice\Database\sample\sample_data.sql
   ===================================================================== */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;

DECLARE @Cleanup bit = 0;
DECLARE @Now datetime2 = SYSUTCDATETIME();

/* ---------------- پاک‌سازی ---------------- */
IF @Cleanup = 1
BEGIN
    BEGIN TRAN;
    DECLARE @uids TABLE (Id int);  INSERT @uids SELECT Id FROM dbo.PanelUser WHERE UserName LIKE N'sample.%';
    DECLARE @rids TABLE (Id int);  INSERT @rids SELECT Id FROM dbo.[Role] WHERE Title LIKE N'sample_%';
    DECLARE @pids TABLE (Id int);  INSERT @pids SELECT Id FROM dbo.Permission WHERE [Key] LIKE 'sample.%';
    DECLARE @mids TABLE (Id int);  INSERT @mids SELECT Id FROM dbo.PanelMenu WHERE EnTitle LIKE N'sample_%';

    DELETE FROM dbo.ActiveToken WHERE PanelUserId IN (SELECT Id FROM @uids);
    DELETE FROM dbo.PanelSecurityAuditLog WHERE TargetType = 'Sample' OR ActorPanelUserId IN (SELECT Id FROM @uids);
    DELETE FROM dbo.OutboxMessage WHERE Type LIKE 'Sample.%';
    DELETE FROM dbo.RolePanelMenu WHERE RoleId IN (SELECT Id FROM @rids) OR PanelMenuId IN (SELECT Id FROM @mids);
    DELETE FROM dbo.PanelMenu WHERE Id IN (SELECT Id FROM @mids);
    DELETE FROM dbo.PanelUserPermission WHERE PanelUserId IN (SELECT Id FROM @uids) OR PermissionId IN (SELECT Id FROM @pids);
    DELETE FROM dbo.PanelUserRole WHERE PanelUserId IN (SELECT Id FROM @uids) OR RoleId IN (SELECT Id FROM @rids);
    DELETE FROM dbo.RolePermission WHERE RoleId IN (SELECT Id FROM @rids) OR PermissionId IN (SELECT Id FROM @pids);
    DELETE FROM dbo.Permission WHERE Id IN (SELECT Id FROM @pids) AND Kind <> 0;
    DELETE FROM dbo.Permission WHERE Id IN (SELECT Id FROM @pids);
    DELETE FROM dbo.[Role] WHERE Id IN (SELECT Id FROM @rids);
    DELETE FROM dbo.PanelUser WHERE Id IN (SELECT Id FROM @uids);
    DELETE FROM dbo.Person WHERE LastName = N'نمونه';
    COMMIT;
    PRINT N'داده‌ی نمونه‌ی Identity پاک شد.';
    RETURN;
END;

IF NOT EXISTS (SELECT 1 FROM dbo.PanelUser WHERE UserName = N'admin')
    THROW 50001, N'کاربر admin در PanelUser نیست؛ اول Seed توسعه را اجرا کن.', 1;

DECLARE @Hash nvarchar(max) = (SELECT TOP (1) PasswordHash FROM dbo.PanelUser WHERE UserName = N'admin');

BEGIN TRAN;

/* ---------------- Person (۵) ---------------- */
INSERT INTO dbo.Person (FirstName, LastName, MobileNumber, CreationTime)
SELECT v.f, N'نمونه', v.m, @Now
FROM (VALUES (N'سارا','09900000001'),(N'رضا','09900000002'),(N'مینا','09900000003'),(N'کیان','09900000004'),(N'نیلوفر','09900000005')) v(f, m)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Person p WHERE p.MobileNumber = v.m);

/* ---------------- PanelUser (۵) ---------------- */
INSERT INTO dbo.PanelUser (PersonId, UserName, PasswordHash, Email, IsActive, CreationTime, FullName, UserCode,
                           BranchCode, BranchName, PermissionVersion, LastPermissionChangeAt)
SELECT p.Id, v.u, @Hash, NULL, v.active, @Now, p.FirstName + N' نمونه', v.code, v.b, v.bn, 1, @Now
FROM (VALUES (N'sample.admin',  '09900000001', 1, 'S0001', N'150000', N'شعبه مرکزی'),
             (N'sample.branch', '09900000002', 1, 'S0002', N'150001', N'شعبه یک'),
             (N'sample.digital','09900000003', 1, 'S0003', N'150000', N'شعبه مرکزی'),
             (N'sample.manager','09900000004', 1, 'S0004', NULL,      NULL),
             (N'sample.off',    '09900000005', 0, 'S0005', N'150002', N'شعبه دو')) v(u, mobile, active, code, b, bn)
JOIN dbo.Person p ON p.MobileNumber = v.mobile
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUser x WHERE x.UserName = v.u);

/* ---------------- Role (۳) — Kind 0 = نقش؛ AllowedScopeType 0 Global، 1 Branch، 2 Company ---------------- */
INSERT INTO dbo.[Role] (Title, PersianTitle, IsActive, Description, CreatedAt, Kind, AllowedScopeType, IsSystem)
SELECT v.t, v.pt, 1, N'نقش نمونه برای تست', @Now, 0, v.scope, 0
FROM (VALUES (N'sample_global', N'نمونه سراسری', 0), (N'sample_branch', N'نمونه شعبه', 1), (N'sample_company', N'نمونه شرکت', 2)) v(t, pt, scope)
WHERE NOT EXISTS (SELECT 1 FROM dbo.[Role] r WHERE r.Title = v.t AND r.Kind = 0);

/* ---------------- Permission (۴): یک گروه، یک View، دو Action — Kind 0 Group، 1 View، 2 Action ---------------- */
INSERT INTO dbo.Permission ([Key], ServiceName, ParentId, Kind, Title, Description, SortOrder, IsActive, CreatedAt)
SELECT 'sample.reports', 'Sample', NULL, 0, N'گزارش‌های نمونه', N'گروه نمونه', 900, 1, @Now
WHERE NOT EXISTS (SELECT 1 FROM dbo.Permission WHERE [Key] = 'sample.reports');

INSERT INTO dbo.Permission ([Key], ServiceName, ParentId, Kind, Title, Description, SortOrder, IsActive, CreatedAt)
SELECT v.k, 'Sample', g.Id, v.kind, v.t, N'مجوز نمونه', v.s, 1, @Now
FROM (VALUES ('sample.reports.view', 1, N'مشاهده گزارش نمونه', 901),
             ('sample.reports.export', 2, N'خروجی گزارش نمونه', 902),
             ('sample.reports.delete', 2, N'حذف گزارش نمونه', 903)) v(k, kind, t, s)
CROSS JOIN (SELECT Id FROM dbo.Permission WHERE [Key] = 'sample.reports') g
WHERE NOT EXISTS (SELECT 1 FROM dbo.Permission p WHERE p.[Key] = v.k);

/* ---------------- RolePermission: مجوزهای نمونه به نقش‌های نمونه + یک مجوز واقعی ---------------- */
INSERT INTO dbo.RolePermission (RoleId, PermissionId, CreatedAt)
SELECT r.Id, p.Id, @Now
FROM dbo.[Role] r JOIN dbo.Permission p ON p.[Key] IN ('sample.reports.view', 'sample.reports.export')
WHERE r.Title LIKE N'sample[_]%' AND r.Kind = 0
  AND NOT EXISTS (SELECT 1 FROM dbo.RolePermission x WHERE x.RoleId = r.Id AND x.PermissionId = p.Id);

INSERT INTO dbo.RolePermission (RoleId, PermissionId, CreatedAt)
SELECT r.Id, (SELECT TOP (1) Id FROM dbo.Permission WHERE [Key] NOT LIKE 'sample.%' AND Kind = 1 AND IsActive = 1 ORDER BY Id), @Now
FROM dbo.[Role] r
WHERE r.Title = N'sample_global' AND r.Kind = 0
  AND NOT EXISTS (SELECT 1 FROM dbo.RolePermission x JOIN dbo.Permission p ON p.Id = x.PermissionId
                  WHERE x.RoleId = r.Id AND p.[Key] NOT LIKE 'sample.%');

/* ---------------- PanelUserRole: انتساب نقش با دامنه ---------------- */
INSERT INTO dbo.PanelUserRole (PanelUserId, RoleId, ScopeType, ScopeId, CreatedAt)
SELECT u.Id, r.Id, v.scope, v.sid, @Now
FROM (VALUES (N'sample.admin',   N'sample_global',  0, CAST(NULL AS varchar(50))),
             (N'sample.branch',  N'sample_branch',  1, '150001'),
             (N'sample.digital', N'sample_branch',  1, '150000'),
             (N'sample.manager', N'sample_company', 2, '1'),
             (N'sample.off',     N'sample_company', 2, '2')) v(u, role, scope, sid)
JOIN dbo.PanelUser u ON u.UserName = v.u
JOIN dbo.[Role] r ON r.Title = v.role AND r.Kind = 0
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUserRole x
                  WHERE x.PanelUserId = u.Id AND x.RoleId = r.Id AND x.ScopeType = v.scope AND ISNULL(x.ScopeId, '') = ISNULL(v.sid, ''));

/* ---------------- PanelUserPermission: Allow(1) و Deny(2) مستقیم ---------------- */
INSERT INTO dbo.PanelUserPermission (PanelUserId, PermissionId, Effect, ScopeType, ScopeId, CreatedAt)
SELECT u.Id, p.Id, v.effect, v.scope, v.sid, @Now
FROM (VALUES (N'sample.branch',  'sample.reports.delete', 1, 1, CAST('150001' AS varchar(50))),
             (N'sample.admin',   'sample.reports.delete', 2, 0, CAST(NULL AS varchar(50))),
             (N'sample.manager', 'sample.reports.export', 2, 2, '1')) v(u, k, effect, scope, sid)
JOIN dbo.PanelUser u ON u.UserName = v.u
JOIN dbo.Permission p ON p.[Key] = v.k
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelUserPermission x
                  WHERE x.PanelUserId = u.Id AND x.PermissionId = p.Id AND x.ScopeType = v.scope AND ISNULL(x.ScopeId, '') = ISNULL(v.sid, ''));

/* ---------------- PanelMenu (۳) + RolePanelMenu ---------------- */
INSERT INTO dbo.PanelMenu (ParentId, Title, EnTitle, Url, IconName, ActionName, ControllerName, IsRootMenu, IsInternalMenu,
                           CreationTime, IsActive, Description, RequiredPermissionId, SortOrder)
SELECT NULL, N'گزارش‌های نمونه', N'sample_reports', '/sample', 'bar-chart', NULL, NULL, 1, 0, @Now, 1, N'منوی ریشه‌ی نمونه',
       (SELECT Id FROM dbo.Permission WHERE [Key] = 'sample.reports'), 900
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelMenu WHERE EnTitle = N'sample_reports');

INSERT INTO dbo.PanelMenu (ParentId, Title, EnTitle, Url, IconName, ActionName, ControllerName, IsRootMenu, IsInternalMenu,
                           CreationTime, IsActive, Description, RequiredPermissionId, SortOrder)
SELECT root.Id, v.t, v.e, v.url, 'file-text', NULL, NULL, 0, 0, @Now, 1, N'زیرمنوی نمونه',
       (SELECT Id FROM dbo.Permission WHERE [Key] = v.k), v.s
FROM (VALUES (N'نمای کلی', N'sample_overview', '/sample/overview', 'sample.reports.view', 901),
             (N'خروجی', N'sample_export', '/sample/export', 'sample.reports.export', 902)) v(t, e, url, k, s)
CROSS JOIN (SELECT Id FROM dbo.PanelMenu WHERE EnTitle = N'sample_reports') root
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelMenu m WHERE m.EnTitle = v.e);

INSERT INTO dbo.RolePanelMenu (RoleId, PanelMenuId)
SELECT r.Id, m.Id FROM dbo.[Role] r JOIN dbo.PanelMenu m ON m.EnTitle LIKE N'sample[_]%'
WHERE r.Title LIKE N'sample[_]%' AND r.Kind = 0
  AND NOT EXISTS (SELECT 1 FROM dbo.RolePanelMenu x WHERE x.RoleId = r.Id AND x.PanelMenuId = m.Id);

/* ---------------- ActiveToken (۳): توکن ساختگی، نه توکن واقعی ---------------- */
INSERT INTO dbo.ActiveToken (Token, MobileNumber, DeviceInfo, Version, Ip, TimeStamp, PanelUserId, SessionId, PermissionVersion, RevokedAt, RevokeReason)
SELECT v.tok, p.MobileNumber, N'Chrome / Windows', '1.0.0', v.ip, DATEDIFF_BIG(second, '1970-01-01', @Now), u.Id, NEWID(), 1, v.revoked, v.reason
FROM (VALUES ('sample-token-1', N'sample.admin',  '127.0.0.1', CAST(NULL AS datetime2), CAST(NULL AS varchar(50))),
             ('sample-token-2', N'sample.branch', '10.0.0.5',  CAST(NULL AS datetime2), CAST(NULL AS varchar(50))),
             ('sample-token-3', N'sample.off',    '10.0.0.6',  SYSUTCDATETIME(), 'Logout')) v(tok, u, ip, revoked, reason)
JOIN dbo.PanelUser u ON u.UserName = v.u
JOIN dbo.Person p ON p.Id = u.PersonId
WHERE NOT EXISTS (SELECT 1 FROM dbo.ActiveToken x WHERE x.Token = v.tok);

/* ---------------- PanelSecurityAuditLog (۵) ---------------- */
INSERT INTO dbo.PanelSecurityAuditLog (EventId, Action, ActorPanelUserId, TargetType, TargetId, BeforeJson, AfterJson, Ip, UserAgent, CreatedAt)
SELECT NEWID(), v.a, u.Id, 'Sample', CAST(u.Id AS varchar(50)), v.bj, v.aj, '127.0.0.1', N'sample-agent', DATEADD(minute, -v.ago, @Now)
FROM (VALUES ('User.Created',        N'sample.admin', NULL,                    N'{"userName":"sample.branch"}', 50),
             ('User.Updated',        N'sample.admin', N'{"isActive":true}',    N'{"isActive":false}',           40),
             ('Role.PermissionsSet', N'sample.admin', N'{"permissions":[1]}',  N'{"permissions":[1,2]}',        30),
             ('User.PasswordReset',  N'sample.admin', NULL,                    NULL,                            20),
             ('Login.Failed',        N'sample.off',   NULL,                    NULL,                            10)) v(a, actor, bj, aj, ago)
JOIN dbo.PanelUser u ON u.UserName = v.actor
WHERE NOT EXISTS (SELECT 1 FROM dbo.PanelSecurityAuditLog x
                  WHERE x.TargetType = 'Sample' AND x.Action = v.a AND x.ActorPanelUserId = u.Id);

/* ---------------- OutboxMessage (۳): جدید، پردازش‌شده، خطادار ---------------- */
INSERT INTO dbo.OutboxMessage (EventId, Type, Payload, OccurredAt, ProcessedAt, Attempts, LastError)
SELECT NEWID(), v.t, v.p, DATEADD(minute, -v.ago, @Now), v.done, v.att, v.err
FROM (VALUES ('Sample.UserCreated',  N'{"userId":1}', 30, CAST(NULL AS datetime2), 0, CAST(NULL AS nvarchar(2000))),
             ('Sample.RoleChanged',  N'{"roleId":1}', 20, SYSUTCDATETIME(),         1, NULL),
             ('Sample.PermissionBump', N'{"userId":2}', 10, NULL,                    3, N'timeout در تست')) v(t, p, ago, done, att, err)
WHERE NOT EXISTS (SELECT 1 FROM dbo.OutboxMessage x WHERE x.Type = v.t);

COMMIT;

SELECT 'Person' AS tbl, COUNT(*) AS sample_rows FROM dbo.Person WHERE LastName = N'نمونه'
UNION ALL SELECT 'PanelUser', COUNT(*) FROM dbo.PanelUser WHERE UserName LIKE N'sample.%'
UNION ALL SELECT 'Role', COUNT(*) FROM dbo.[Role] WHERE Title LIKE N'sample[_]%'
UNION ALL SELECT 'Permission', COUNT(*) FROM dbo.Permission WHERE [Key] LIKE 'sample.%'
UNION ALL SELECT 'RolePermission', COUNT(*) FROM dbo.RolePermission x JOIN dbo.[Role] r ON r.Id = x.RoleId WHERE r.Title LIKE N'sample[_]%'
UNION ALL SELECT 'PanelUserRole', COUNT(*) FROM dbo.PanelUserRole x JOIN dbo.PanelUser u ON u.Id = x.PanelUserId WHERE u.UserName LIKE N'sample.%'
UNION ALL SELECT 'PanelUserPermission', COUNT(*) FROM dbo.PanelUserPermission x JOIN dbo.PanelUser u ON u.Id = x.PanelUserId WHERE u.UserName LIKE N'sample.%'
UNION ALL SELECT 'PanelMenu', COUNT(*) FROM dbo.PanelMenu WHERE EnTitle LIKE N'sample[_]%'
UNION ALL SELECT 'RolePanelMenu', COUNT(*) FROM dbo.RolePanelMenu x JOIN dbo.[Role] r ON r.Id = x.RoleId WHERE r.Title LIKE N'sample[_]%'
UNION ALL SELECT 'ActiveToken', COUNT(*) FROM dbo.ActiveToken WHERE Token LIKE 'sample-token-%'
UNION ALL SELECT 'PanelSecurityAuditLog', COUNT(*) FROM dbo.PanelSecurityAuditLog WHERE TargetType = 'Sample'
UNION ALL SELECT 'OutboxMessage', COUNT(*) FROM dbo.OutboxMessage WHERE Type LIKE 'Sample.%';
