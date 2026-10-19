/* =====================================================================
   03 — دو جدول جدید
   ---------------------------------------------------------------------
   PanelUserMenu           دسترسی جدا برای یک کاربر: اعطا (1) یا سلب (2) یک ردیف PanelMenu
                           علاوه بر نقش (US-A3). دامنه ندارد؛ در دامنهٔ خود کاربر اعمال می‌شود.
   PanelSecurityAuditLog   لاگ امنیتی پنل (ورود، کاربر، نقش، مجوز). فقط درج.
   پیش‌نیاز: 02   idempotent.
   ===================================================================== */

SET XACT_ABORT ON;
GO

IF OBJECT_ID('dbo.PanelUserMenu') IS NULL
BEGIN
    CREATE TABLE dbo.PanelUserMenu
    (
        Id                   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PanelUserMenu PRIMARY KEY,
        PanelUserId          INT          NOT NULL,
        PanelMenuId          INT          NOT NULL,
        Effect               TINYINT      NOT NULL CONSTRAINT CK_PanelUserMenu_Effect CHECK (Effect IN (1, 2)),
        CreatedAt            DATETIME2(3) NOT NULL CONSTRAINT DF_PanelUserMenu_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedByPanelUserId INT          NULL,

        CONSTRAINT FK_PanelUserMenu_PanelUser FOREIGN KEY (PanelUserId) REFERENCES dbo.PanelUser (Id) ON DELETE CASCADE,
        CONSTRAINT FK_PanelUserMenu_PanelMenu FOREIGN KEY (PanelMenuId) REFERENCES dbo.PanelMenu (Id)
    );
    CREATE UNIQUE INDEX UX_PanelUserMenu_User_Menu ON dbo.PanelUserMenu (PanelUserId, PanelMenuId);
    CREATE INDEX IX_PanelUserMenu_PanelMenuId ON dbo.PanelUserMenu (PanelMenuId) INCLUDE (PanelUserId);
END;
GO

IF OBJECT_ID('dbo.PanelSecurityAuditLog') IS NULL
BEGIN
    CREATE TABLE dbo.PanelSecurityAuditLog
    (
        Id               BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PanelSecurityAuditLog PRIMARY KEY,
        Action           VARCHAR(60)    NOT NULL,
        ActorPanelUserId INT            NULL,
        TargetType       VARCHAR(60)    NOT NULL,
        TargetId         VARCHAR(50)    NULL,
        BeforeJson       NVARCHAR(MAX)  NULL,
        AfterJson        NVARCHAR(MAX)  NULL,
        Ip               VARCHAR(45)    NULL,
        UserAgent        NVARCHAR(300)  NULL,
        CreatedAt        DATETIME2(3)   NOT NULL CONSTRAINT DF_PanelSecurityAuditLog_CreatedAt DEFAULT (SYSUTCDATETIME())
    );
    CREATE INDEX IX_PanelSecurityAuditLog_CreatedAt ON dbo.PanelSecurityAuditLog (CreatedAt DESC);
    CREATE INDEX IX_PanelSecurityAuditLog_Target ON dbo.PanelSecurityAuditLog (TargetType, TargetId);
    -- آخرین ورود هر کاربر (Login.Succeeded) از همین ایندکس خوانده می‌شود
    CREATE INDEX IX_PanelSecurityAuditLog_Actor_Action ON dbo.PanelSecurityAuditLog (ActorPanelUserId, Action) INCLUDE (CreatedAt);
END;
GO

PRINT N'03 انجام شد.';
