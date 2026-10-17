/* =====================================================================
   02 — تغییر جدول‌های موجود (فقط افزودنی و سازگار با کد فعلی)
   ---------------------------------------------------------------------
   همهٔ ستون‌های جدید یا NULL‌پذیرند یا Default دارند، پس کد فعلی بدون
   تغییر کار می‌کند. اسکریپت idempotent است (اجرای دوباره خطا نمی‌دهد).

   ScopeType:  0 = Global   1 = Branch   2 = Company
   ⚠ نام جدول‌ها را با دیتابیس تطبیق بده.
   ===================================================================== */

SET XACT_ABORT ON;
BEGIN TRAN;

/* ---------------------------------------------------------------
   2.1  PanelUser
   --------------------------------------------------------------- */

-- Email: در فرم کاربر سند وجود ندارد → اختیاری
-- ⚠ طول فعلی ستون را چک کن و همان را بگذار؛ اگر ایندکس روی Email هست اول حذف و بعد دوباره بساز.
ALTER TABLE dbo.PanelUser ALTER COLUMN Email NVARCHAR(256) NULL;

-- PersonId: منتظر تصمیم D3 (آیا کاربر پنل باید Person داشته باشد؟)
-- اگر تصمیم «اختیاری» شد، این خط را باز کن:
-- ALTER TABLE dbo.PanelUser ALTER COLUMN PersonId INT NULL;

IF COL_LENGTH('dbo.PanelUser', 'FullName') IS NULL
    ALTER TABLE dbo.PanelUser ADD FullName NVARCHAR(60) NULL;

IF COL_LENGTH('dbo.PanelUser', 'UserCode') IS NULL
    ALTER TABLE dbo.PanelUser ADD UserCode VARCHAR(20) NULL;

IF COL_LENGTH('dbo.PanelUser', 'PermissionVersion') IS NULL
    ALTER TABLE dbo.PanelUser ADD PermissionVersion INT NOT NULL
        CONSTRAINT DF_PanelUser_PermissionVersion DEFAULT (1);

IF COL_LENGTH('dbo.PanelUser', 'LastPermissionChangeAt') IS NULL
    ALTER TABLE dbo.PanelUser ADD LastPermissionChangeAt DATETIME2(3) NULL;

IF COL_LENGTH('dbo.PanelUser', 'LastLoginAt') IS NULL
    ALTER TABLE dbo.PanelUser ADD LastLoginAt DATETIME2(3) NULL;

IF COL_LENGTH('dbo.PanelUser', 'UpdatedAt') IS NULL
    ALTER TABLE dbo.PanelUser ADD UpdatedAt DATETIME2(3) NULL;

IF COL_LENGTH('dbo.PanelUser', 'UpdatedByPanelUserId') IS NULL
    ALTER TABLE dbo.PanelUser ADD UpdatedByPanelUserId INT NULL;

IF COL_LENGTH('dbo.PanelUser', 'RowVersion') IS NULL
    ALTER TABLE dbo.PanelUser ADD RowVersion ROWVERSION;

-- یکتایی نام کاربری (اگر قبلاً نیست)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_PanelUser_UserName')
    CREATE UNIQUE INDEX UX_PanelUser_UserName ON dbo.PanelUser(UserName);

-- یکتایی کد کاربری (فقط برای مقادیر پرشده)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_PanelUser_UserCode')
    CREATE UNIQUE INDEX UX_PanelUser_UserCode ON dbo.PanelUser(UserCode)
        WHERE UserCode IS NOT NULL;


/* ---------------------------------------------------------------
   2.2  Role  (نقش و گروه؛ Kind: 0=Role, 1=Group)
   --------------------------------------------------------------- */

-- دامنه‌ای که انتساب این نقش مجاز است داشته باشد
IF COL_LENGTH('dbo.Role', 'AllowedScopeType') IS NULL
    ALTER TABLE dbo.Role ADD AllowedScopeType TINYINT NOT NULL
        CONSTRAINT DF_Role_AllowedScopeType DEFAULT (0);

IF COL_LENGTH('dbo.Role', 'IsSystem') IS NULL
    ALTER TABLE dbo.Role ADD IsSystem BIT NOT NULL
        CONSTRAINT DF_Role_IsSystem DEFAULT (0);

IF COL_LENGTH('dbo.Role', 'UpdatedAt') IS NULL
    ALTER TABLE dbo.Role ADD UpdatedAt DATETIME2(3) NULL;

IF COL_LENGTH('dbo.Role', 'UpdatedByPanelUserId') IS NULL
    ALTER TABLE dbo.Role ADD UpdatedByPanelUserId INT NULL;

IF COL_LENGTH('dbo.Role', 'RowVersion') IS NULL
    ALTER TABLE dbo.Role ADD RowVersion ROWVERSION;

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Role_AllowedScopeType')
    ALTER TABLE dbo.Role ADD CONSTRAINT CK_Role_AllowedScopeType CHECK (AllowedScopeType IN (0, 1, 2));

/* یکتایی عنوان به‌ازای Kind.
   ⚠ اول تکراری‌ها را پیدا و رفع کن:
   SELECT Kind, Title, COUNT(*) FROM dbo.Role GROUP BY Kind, Title HAVING COUNT(*) > 1; */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Role_Kind_Title')
   AND NOT EXISTS (SELECT 1 FROM dbo.Role GROUP BY Kind, Title HAVING COUNT(*) > 1)
    CREATE UNIQUE INDEX UX_Role_Kind_Title ON dbo.Role(Kind, Title);


/* ---------------------------------------------------------------
   2.3  PanelUserRole  → انتساب نقش «همراه دامنه»
   --------------------------------------------------------------- */

-- انتساب‌های موجود Global می‌شوند. این رفتار فعلی پنل را حفظ می‌کند و
-- دسترسی Facility نمی‌دهد، چون نقش‌های قدیمی هیچ کلید مجوز Facility ندارند.
IF COL_LENGTH('dbo.PanelUserRole', 'ScopeType') IS NULL
    ALTER TABLE dbo.PanelUserRole ADD ScopeType TINYINT NOT NULL
        CONSTRAINT DF_PanelUserRole_ScopeType DEFAULT (0);

-- کد شعبه یا شناسهٔ شرکت؛ برای Global خالی
IF COL_LENGTH('dbo.PanelUserRole', 'ScopeId') IS NULL
    ALTER TABLE dbo.PanelUserRole ADD ScopeId VARCHAR(50) NULL;

IF COL_LENGTH('dbo.PanelUserRole', 'CreatedAt') IS NULL
    ALTER TABLE dbo.PanelUserRole ADD CreatedAt DATETIME2(3) NOT NULL
        CONSTRAINT DF_PanelUserRole_CreatedAt DEFAULT (SYSUTCDATETIME());

IF COL_LENGTH('dbo.PanelUserRole', 'CreatedByPanelUserId') IS NULL
    ALTER TABLE dbo.PanelUserRole ADD CreatedByPanelUserId INT NULL;

COMMIT;
GO  -- ستون‌های جدید باید قبل از Constraintها کامپایل شوند

SET XACT_ABORT ON;
BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_PanelUserRole_Scope')
    ALTER TABLE dbo.PanelUserRole ADD CONSTRAINT CK_PanelUserRole_Scope CHECK (
        (ScopeType = 0 AND ScopeId IS NULL) OR
        (ScopeType IN (1, 2) AND ScopeId IS NOT NULL));

/* ⚠ اگر ایندکس یکتای قدیمی روی (PanelUserId, RoleId) هست، باید حذف شود،
   چون یک نقش حالا می‌تواند در چند دامنه به یک کاربر داده شود. */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_PanelUserRole_User_Role_Scope')
    CREATE UNIQUE INDEX UX_PanelUserRole_User_Role_Scope
        ON dbo.PanelUserRole(PanelUserId, RoleId, ScopeType, ScopeId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_PanelUserRole_Scope')
    CREATE INDEX IX_PanelUserRole_Scope ON dbo.PanelUserRole(ScopeType, ScopeId)
        INCLUDE (PanelUserId, RoleId);


/* ---------------------------------------------------------------
   2.4  PanelMenu  → فقط نمایش؛ اتصال به مجوز لازم
   (FK بعد از ساخت جدول Permission در فایل 03 اضافه می‌شود)
   --------------------------------------------------------------- */
IF COL_LENGTH('dbo.PanelMenu', 'RequiredPermissionId') IS NULL
    ALTER TABLE dbo.PanelMenu ADD RequiredPermissionId INT NULL;

IF COL_LENGTH('dbo.PanelMenu', 'SortOrder') IS NULL
    ALTER TABLE dbo.PanelMenu ADD SortOrder INT NOT NULL
        CONSTRAINT DF_PanelMenu_SortOrder DEFAULT (0);


/* ---------------------------------------------------------------
   2.5  ActiveToken  → اتصال نشست به کاربر پنل
   ⚠ نام جدول ActiveTokenModel را چک کن.
   --------------------------------------------------------------- */
IF COL_LENGTH('dbo.ActiveToken', 'PanelUserId') IS NULL
    ALTER TABLE dbo.ActiveToken ADD PanelUserId INT NULL;

IF COL_LENGTH('dbo.ActiveToken', 'SessionId') IS NULL
    ALTER TABLE dbo.ActiveToken ADD SessionId UNIQUEIDENTIFIER NULL;

IF COL_LENGTH('dbo.ActiveToken', 'PermissionVersion') IS NULL
    ALTER TABLE dbo.ActiveToken ADD PermissionVersion INT NULL;

IF COL_LENGTH('dbo.ActiveToken', 'RevokedAt') IS NULL
    ALTER TABLE dbo.ActiveToken ADD RevokedAt DATETIME2(3) NULL;

IF COL_LENGTH('dbo.ActiveToken', 'RevokeReason') IS NULL
    ALTER TABLE dbo.ActiveToken ADD RevokeReason VARCHAR(50) NULL;

COMMIT;
GO

SET XACT_ABORT ON;
BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_ActiveToken_PanelUserId')
    CREATE INDEX IX_ActiveToken_PanelUserId ON dbo.ActiveToken(PanelUserId)
        WHERE PanelUserId IS NOT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_ActiveToken_SessionId')
    CREATE UNIQUE INDEX UX_ActiveToken_SessionId ON dbo.ActiveToken(SessionId)
        WHERE SessionId IS NOT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_ActiveToken_PanelUser')
    ALTER TABLE dbo.ActiveToken ADD CONSTRAINT FK_ActiveToken_PanelUser
        FOREIGN KEY (PanelUserId) REFERENCES dbo.PanelUser(Id);

COMMIT;
