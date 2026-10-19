/* =====================================================================
   02 — ستون‌های جدید روی جدول‌های موجود (فقط افزودنی)
   ---------------------------------------------------------------------
   هیچ ستون یا جدولی از Base حذف یا کوچک نمی‌شود؛ همهٔ ستون‌های جدید NULL‌پذیرند
   یا پیش‌فرض دارند، پس کد فعلی پروژه بدون تغییر کار می‌کند. idempotent.
   پیش‌نیاز: 01b

   PanelUser   +FullName +UserCode +BranchCode +BranchName +CompanyId   (Email ← اختیاری)
   Role        +AllowedScopeType (0 سراسری، 1 شعبه، 2 شرکت) +IsSystem
   PanelMenu   +PermissionKey   (ردیف با کلید = یک مجوز؛ تب‌ها و دکمه‌ها)
   ===================================================================== */

SET XACT_ABORT ON;
GO

/* ── PanelUser ───────────────────────────────────────────────────── */

-- Email اختیاری؛ نوع و طول فعلی ستون حفظ می‌شود
IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.PanelUser') AND name = 'Email' AND is_nullable = 0)
BEGIN
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.PanelUser') AND name = 'UK_PanelUser_Email')
        THROW 50201, N'اول 01b_drop_legacy_indexes.sql را اجرا کن.', 1;

    DECLARE @type NVARCHAR(100) = (
        SELECT TYPE_NAME(c.user_type_id) +
               CASE WHEN c.max_length = -1 THEN N'(MAX)'
                    WHEN TYPE_NAME(c.user_type_id) IN (N'nvarchar', N'nchar') THEN N'(' + CAST(c.max_length / 2 AS NVARCHAR(10)) + N')'
                    ELSE N'(' + CAST(c.max_length AS NVARCHAR(10)) + N')' END
        FROM sys.columns c
        WHERE c.object_id = OBJECT_ID('dbo.PanelUser') AND c.name = 'Email');
    EXEC (N'ALTER TABLE dbo.PanelUser ALTER COLUMN Email ' + @type + N' NULL;');
END;
GO

IF COL_LENGTH('dbo.PanelUser', 'FullName') IS NULL
    ALTER TABLE dbo.PanelUser ADD FullName NVARCHAR(60) NULL;        -- نام و نام خانوادگی (فرم سند)
IF COL_LENGTH('dbo.PanelUser', 'UserCode') IS NULL
    ALTER TABLE dbo.PanelUser ADD UserCode VARCHAR(20) NULL;         -- کد کاربر (فرم سند)
IF COL_LENGTH('dbo.PanelUser', 'BranchCode') IS NULL
    ALTER TABLE dbo.PanelUser ADD BranchCode NVARCHAR(50) NULL;      -- کد شعبه (فرم سند؛ دامنهٔ کاربر شعبه)
IF COL_LENGTH('dbo.PanelUser', 'BranchName') IS NULL
    ALTER TABLE dbo.PanelUser ADD BranchName NVARCHAR(100) NULL;     -- نام شعبه (فرم سند)
IF COL_LENGTH('dbo.PanelUser', 'CompanyId') IS NULL
    ALTER TABLE dbo.PanelUser ADD CompanyId VARCHAR(50) NULL;        -- شرکت در Facility (دامنهٔ مدیر و منابع انسانی شرکت)
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.PanelUser') AND name = 'UK_PanelUser_Email')
    CREATE UNIQUE INDEX UK_PanelUser_Email ON dbo.PanelUser (Email) WHERE IsActive = 1 AND Email IS NOT NULL;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.PanelUser') AND name = 'UX_PanelUser_UserCode')
    CREATE UNIQUE INDEX UX_PanelUser_UserCode ON dbo.PanelUser (UserCode) WHERE UserCode IS NOT NULL;
GO

/* ── Role ────────────────────────────────────────────────────────── */

IF COL_LENGTH('dbo.Role', 'AllowedScopeType') IS NULL
    ALTER TABLE dbo.Role ADD AllowedScopeType TINYINT NOT NULL
        CONSTRAINT DF_Role_AllowedScopeType DEFAULT (0)
        CONSTRAINT CK_Role_AllowedScopeType CHECK (AllowedScopeType IN (0, 1, 2));
IF COL_LENGTH('dbo.Role', 'IsSystem') IS NULL
    ALTER TABLE dbo.Role ADD IsSystem BIT NOT NULL CONSTRAINT DF_Role_IsSystem DEFAULT (0);
GO

/* ── PanelMenu ───────────────────────────────────────────────────── */

IF COL_LENGTH('dbo.PanelMenu', 'PermissionKey') IS NULL
    ALTER TABLE dbo.PanelMenu ADD PermissionKey VARCHAR(150) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.PanelMenu') AND name = 'UX_PanelMenu_PermissionKey')
    CREATE UNIQUE INDEX UX_PanelMenu_PermissionKey ON dbo.PanelMenu (PermissionKey) WHERE PermissionKey IS NOT NULL;
GO

PRINT N'02 انجام شد.';
