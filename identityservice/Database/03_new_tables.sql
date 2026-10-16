/* =====================================================================
   03 — جدول‌های جدید
   ---------------------------------------------------------------------
   پیش‌نیاز: 02_modifications.sql
   اسکریپت idempotent است (اجرای دوباره خطا نمی‌دهد).
   ⚠ نام جدول‌های موجود (PanelUser, Role, PanelMenu) را با دیتابیس تطبیق بده.
   ===================================================================== */

SET XACT_ABORT ON;

IF OBJECT_ID('dbo.PanelUser') IS NULL OR OBJECT_ID('dbo.Role') IS NULL OR OBJECT_ID('dbo.PanelMenu') IS NULL
    THROW 50001, N'جدول PanelUser / Role / PanelMenu با این نام پیدا نشد؛ نام‌ها را در اسکریپت اصلاح کن.', 1;

IF COL_LENGTH('dbo.PanelUser', 'PermissionVersion') IS NULL
    THROW 50002, N'اول 02_modifications.sql را اجرا کن.', 1;

BEGIN TRAN;

/* ---------------------------------------------------------------
   3.1  Permission — کاتالوگ مجوزها (مستقل از منو)
   Kind: 0 = Group   1 = View   2 = Action
   --------------------------------------------------------------- */
IF OBJECT_ID('dbo.Permission') IS NULL
BEGIN
    CREATE TABLE dbo.Permission
    (
        Id          INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Permission PRIMARY KEY,
        [Key]       VARCHAR(150)      NOT NULL,
        ServiceName VARCHAR(30)       NOT NULL,
        ParentId    INT               NULL,
        Kind        TINYINT           NOT NULL CONSTRAINT DF_Permission_Kind DEFAULT (2),
        Title       NVARCHAR(150)     NOT NULL,
        Description NVARCHAR(500)     NULL,
        SortOrder   INT               NOT NULL CONSTRAINT DF_Permission_SortOrder DEFAULT (0),
        IsActive    BIT               NOT NULL CONSTRAINT DF_Permission_IsActive DEFAULT (1),
        CreatedAt   DATETIME2(3)      NOT NULL CONSTRAINT DF_Permission_CreatedAt DEFAULT (SYSUTCDATETIME()),

        CONSTRAINT FK_Permission_Parent FOREIGN KEY (ParentId) REFERENCES dbo.Permission(Id),
        CONSTRAINT CK_Permission_Kind CHECK (Kind IN (0, 1, 2)),
        CONSTRAINT CK_Permission_Key_Lower CHECK ([Key] = LOWER([Key]) COLLATE Latin1_General_CS_AS)
    );
    CREATE UNIQUE INDEX UX_Permission_Key ON dbo.Permission([Key]);
    CREATE INDEX IX_Permission_ParentId ON dbo.Permission(ParentId);
END;

/* ---------------------------------------------------------------
   3.2  RolePermission — نقش/گروه ← مجوز (جایگزین RolePanelMenu)
   --------------------------------------------------------------- */
IF OBJECT_ID('dbo.RolePermission') IS NULL
BEGIN
    CREATE TABLE dbo.RolePermission
    (
        Id                   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_RolePermission PRIMARY KEY,
        RoleId               INT          NOT NULL,
        PermissionId         INT          NOT NULL,
        CreatedAt            DATETIME2(3) NOT NULL CONSTRAINT DF_RolePermission_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedByPanelUserId INT          NULL,

        CONSTRAINT FK_RolePermission_Role       FOREIGN KEY (RoleId)       REFERENCES dbo.Role(Id) ON DELETE CASCADE,
        CONSTRAINT FK_RolePermission_Permission FOREIGN KEY (PermissionId) REFERENCES dbo.Permission(Id)
    );
    CREATE UNIQUE INDEX UX_RolePermission_Role_Permission ON dbo.RolePermission(RoleId, PermissionId);
    CREATE INDEX IX_RolePermission_PermissionId ON dbo.RolePermission(PermissionId) INCLUDE (RoleId);
END;

/* ---------------------------------------------------------------
   3.3  PanelUserPermission — Allow/Deny مستقیم به‌ازای کاربر، دامنه‌دار
   Effect:    1 = Allow   2 = Deny
   ScopeType: 0 = Global  1 = Branch  2 = Company
   --------------------------------------------------------------- */
IF OBJECT_ID('dbo.PanelUserPermission') IS NULL
BEGIN
    CREATE TABLE dbo.PanelUserPermission
    (
        Id                   INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PanelUserPermission PRIMARY KEY,
        PanelUserId          INT          NOT NULL,
        PermissionId         INT          NOT NULL,
        Effect               TINYINT      NOT NULL,
        ScopeType            TINYINT      NOT NULL CONSTRAINT DF_PanelUserPermission_ScopeType DEFAULT (0),
        ScopeId              VARCHAR(50)  NULL,
        CreatedAt            DATETIME2(3) NOT NULL CONSTRAINT DF_PanelUserPermission_CreatedAt DEFAULT (SYSUTCDATETIME()),
        CreatedByPanelUserId INT          NULL,

        CONSTRAINT FK_PanelUserPermission_PanelUser  FOREIGN KEY (PanelUserId)  REFERENCES dbo.PanelUser(Id) ON DELETE CASCADE,
        CONSTRAINT FK_PanelUserPermission_Permission FOREIGN KEY (PermissionId) REFERENCES dbo.Permission(Id),
        CONSTRAINT CK_PanelUserPermission_Effect CHECK (Effect IN (1, 2)),
        CONSTRAINT CK_PanelUserPermission_Scope CHECK (
            (ScopeType = 0 AND ScopeId IS NULL) OR (ScopeType IN (1, 2) AND ScopeId IS NOT NULL))
    );
    CREATE UNIQUE INDEX UX_PanelUserPermission_User_Perm_Scope
        ON dbo.PanelUserPermission(PanelUserId, PermissionId, ScopeType, ScopeId);
    CREATE INDEX IX_PanelUserPermission_PermissionId ON dbo.PanelUserPermission(PermissionId) INCLUDE (PanelUserId);
END;

/* ---------------------------------------------------------------
   3.4  PanelSecurityAuditLog — لاگ امنیتی (فقط INSERT)
   --------------------------------------------------------------- */
IF OBJECT_ID('dbo.PanelSecurityAuditLog') IS NULL
BEGIN
    CREATE TABLE dbo.PanelSecurityAuditLog
    (
        Id               BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PanelSecurityAuditLog PRIMARY KEY,
        EventId          UNIQUEIDENTIFIER NOT NULL,
        Action           VARCHAR(60)      NOT NULL,
        ActorPanelUserId INT              NULL,
        TargetType       VARCHAR(60)      NOT NULL,
        TargetId         VARCHAR(50)      NULL,
        BeforeJson       NVARCHAR(MAX)    NULL,
        AfterJson        NVARCHAR(MAX)    NULL,
        Ip               VARCHAR(45)      NULL,
        UserAgent        NVARCHAR(300)    NULL,
        CreatedAt        DATETIME2(3)     NOT NULL CONSTRAINT DF_PanelSecurityAuditLog_CreatedAt DEFAULT (SYSUTCDATETIME())
    );
    CREATE UNIQUE INDEX UX_PanelSecurityAuditLog_EventId ON dbo.PanelSecurityAuditLog(EventId);
    CREATE INDEX IX_PanelSecurityAuditLog_CreatedAt ON dbo.PanelSecurityAuditLog(CreatedAt DESC);
    CREATE INDEX IX_PanelSecurityAuditLog_Target ON dbo.PanelSecurityAuditLog(TargetType, TargetId);
    CREATE INDEX IX_PanelSecurityAuditLog_Actor ON dbo.PanelSecurityAuditLog(ActorPanelUserId) WHERE ActorPanelUserId IS NOT NULL;
END;

/* ---------------------------------------------------------------
   3.5  OutboxMessage
   ⚠ اگر سرویس از قبل جدول Outbox دارد، این بخش را اجرا نکن و از همان استفاده کن.
   --------------------------------------------------------------- */
IF OBJECT_ID('dbo.OutboxMessage') IS NULL
BEGIN
    CREATE TABLE dbo.OutboxMessage
    (
        Id          BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OutboxMessage PRIMARY KEY,
        EventId     UNIQUEIDENTIFIER NOT NULL,
        Type        VARCHAR(60)      NOT NULL,
        Payload     NVARCHAR(MAX)    NOT NULL,
        OccurredAt  DATETIME2(3)     NOT NULL,
        ProcessedAt DATETIME2(3)     NULL,
        Attempts    INT              NOT NULL CONSTRAINT DF_OutboxMessage_Attempts DEFAULT (0),
        LastError   NVARCHAR(1000)   NULL
    );
    CREATE UNIQUE INDEX UX_OutboxMessage_EventId ON dbo.OutboxMessage(EventId);
    CREATE INDEX IX_OutboxMessage_Pending ON dbo.OutboxMessage(OccurredAt) WHERE ProcessedAt IS NULL;
END;

/* ---------------------------------------------------------------
   3.6  FK منو ← مجوز (ستون در 02 اضافه شد)
   --------------------------------------------------------------- */
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_PanelMenu_RequiredPermission')
    ALTER TABLE dbo.PanelMenu ADD CONSTRAINT FK_PanelMenu_RequiredPermission
        FOREIGN KEY (RequiredPermissionId) REFERENCES dbo.Permission(Id);

COMMIT;
PRINT N'03 انجام شد.';
