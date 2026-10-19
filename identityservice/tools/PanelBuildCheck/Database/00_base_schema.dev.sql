/* =====================================================================
   00 (فقط توسعه) — جدول‌های پنل همان‌طور که در Base هستند
   ---------------------------------------------------------------------
   از Entityها و پیکربندی‌های EF خود شاخهٔ identityservice-base تولید شده
   (PanelUser، Role، PanelUserRole، PanelMenu، RolePanelMenu، Person بدون ناوبری‌های دیگر)
   + ActiveToken حداقلی. DevelopmentHost اول این را می‌سازد و بعد اسکریپت‌های
   identityservice/Database/01b..05 را رویش اجرا می‌کند؛ پس migration واقعی تست می‌شود.
   روی دیتابیس واقعی اجرا نشود.
   ===================================================================== */

CREATE TABLE [PanelMenu] (
    [Id] int NOT NULL IDENTITY,
    [ParentId] int NULL,
    [Title] nvarchar(100) NOT NULL,
    [EnTitle] varchar(100) NULL,
    [Url] varchar(200) NULL,
    [IconName] varchar(50) NULL,
    [ActionName] varchar(50) NULL,
    [ControllerName] varchar(50) NULL,
    [IsRootMenu] bit NOT NULL,
    [IsInternalMenu] bit NOT NULL,
    [CreationTime] datetime NOT NULL,
    [IsActive] bit NOT NULL,
    [Description] nvarchar(max) NULL,
    CONSTRAINT [PK_AdminPanelMenu] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PanelMenu_PanelMenu] FOREIGN KEY ([ParentId]) REFERENCES [PanelMenu] ([Id])
);
GO


CREATE TABLE [Person] (
    [Id] int NOT NULL IDENTITY,
    [FirstName] nvarchar(50) NULL,
    [LastName] nvarchar(50) NULL,
    [NationalCode] varchar(11) NULL,
    [MobileNumber] varchar(11) NOT NULL,
    [BirthDate] datetime NULL,
    [NationalCardSeries] nvarchar(10) NOT NULL,
    [CreationTime] datetime NOT NULL,
    [IsVerified] bit NULL,
    CONSTRAINT [PK_Person] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Role] (
    [Id] int NOT NULL IDENTITY,
    [Title] varchar(100) NOT NULL,
    [PersianTitle] nvarchar(100) NOT NULL,
    [IsActive] bit NOT NULL,
    [Description] nvarchar(max) NULL,
    [CreatedAt] datetime2 NULL,
    [CreatedByPanelUserId] int NULL,
    [Kind] int NOT NULL,
    CONSTRAINT [PK_Role] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [PanelUser] (
    [Id] int NOT NULL IDENTITY,
    [PersonId] int NOT NULL,
    [UserName] nvarchar(50) NOT NULL,
    [PasswordHash] varchar(100) NOT NULL,
    [Email] nvarchar(100) NOT NULL,
    [IsActive] bit NOT NULL,
    [CreationTime] datetime NOT NULL,
    CONSTRAINT [PK_BackOfficeUser] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PanelUser_Person] FOREIGN KEY ([PersonId]) REFERENCES [Person] ([Id])
);
GO


CREATE TABLE [RolePanelMenu] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] int NOT NULL,
    [PanelMenuId] int NOT NULL,
    CONSTRAINT [PK_RoleMenu] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RolePanelMenu_PanelMenu] FOREIGN KEY ([PanelMenuId]) REFERENCES [PanelMenu] ([Id]),
    CONSTRAINT [FK_RolePanelMenu_Role] FOREIGN KEY ([RoleId]) REFERENCES [Role] ([Id])
);
GO


CREATE TABLE [PanelUserRole] (
    [Id] int NOT NULL IDENTITY,
    [PanelUserId] int NOT NULL,
    [RoleId] int NOT NULL,
    CONSTRAINT [PK_PanelUserRole] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PanelUserRole_PanelUser] FOREIGN KEY ([PanelUserId]) REFERENCES [PanelUser] ([Id]),
    CONSTRAINT [FK_PanelUserRole_Role] FOREIGN KEY ([RoleId]) REFERENCES [Role] ([Id])
);
GO


CREATE INDEX [IX_PanelMenu_IsActive] ON [PanelMenu] ([IsActive]);
GO


CREATE INDEX [IX_PanelMenu_ParentId] ON [PanelMenu] ([ParentId]);
GO


CREATE INDEX [IX_PanelUser_IsActive] ON [PanelUser] ([IsActive]);
GO


CREATE UNIQUE INDEX [UK_PanelUser_Email] ON [PanelUser] ([Email]) WHERE ([IsActive]=(1));
GO


CREATE UNIQUE INDEX [UX_PanelUser_PersonId] ON [PanelUser] ([PersonId]);
GO


CREATE UNIQUE INDEX [UX_PanelUser_UserName] ON [PanelUser] ([UserName]);
GO


CREATE INDEX [IX_PanelUserRole_RoleId] ON [PanelUserRole] ([RoleId]);
GO


CREATE UNIQUE INDEX [UX_PanelUserRole_PanelUserId_RoleOd] ON [PanelUserRole] ([PanelUserId], [RoleId]);
GO


CREATE UNIQUE INDEX [UX_Person_MobileNumber] ON [Person] ([MobileNumber]);
GO


CREATE UNIQUE INDEX [UX_Person_NationalCode_MobileNumber] ON [Person] ([NationalCode], [MobileNumber]) WHERE [NationalCode] IS NOT NULL;
GO


CREATE UNIQUE INDEX [UX_Role_PersianTitle] ON [Role] ([PersianTitle]);
GO


CREATE UNIQUE INDEX [UX_Role_Title] ON [Role] ([Title]);
GO


CREATE INDEX [IX_RolePanelMenu_PanelMenuId] ON [RolePanelMenu] ([PanelMenuId]);
GO


CREATE INDEX [IX_RolePanelMenu_RoleId] ON [RolePanelMenu] ([RoleId]);
GO



CREATE TABLE [ActiveToken] (
    [Id] bigint NOT NULL IDENTITY,
    [Token] nvarchar(max) NULL,
    [MobileNumber] nvarchar(20) NULL,
    [DeviceInfo] nvarchar(200) NULL,
    [Version] nvarchar(50) NULL,
    [Ip] nvarchar(50) NULL,
    [TimeStamp] bigint NULL,
    [IsActive] bit NOT NULL CONSTRAINT [DF_ActiveToken_IsActive] DEFAULT (1),
    CONSTRAINT [PK_ActiveToken] PRIMARY KEY ([Id])
);
GO
