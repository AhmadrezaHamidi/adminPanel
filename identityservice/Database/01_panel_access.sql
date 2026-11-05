/* ============================================================================
   01_panel_access.sql — مدل دسترسی پنل تسهیلات، با کمترین تغییر روی جدول‌های Base
   ----------------------------------------------------------------------------
   فقط اضافه می‌کند؛ چیزی حذف یا تغییرنام نمی‌شود. چند بار اجرا شود ضرری ندارد.

   جدول جدید: ندارد.
   ستون‌های جدید:
     PanelUser.UserCode        کد کاربر (فرم «تعریف کاربر»)
     PanelUser.BranchCode      کد شعبهٔ کاربر — دامنهٔ دادهٔ نقش «کاربر شعبه»
     PanelUser.BranchName      نام شعبه (فرم «تعریف کاربر»)
     PanelUser.CompanyId       شناسهٔ شرکت در Facility — دامنهٔ دادهٔ «مدیر» و «منابع انسانی» شرکت
     Role.AllowedScopeType     ۰ سراسری، ۱ شعبه، ۲ شرکت
   بدون تغییر ساختار (فقط داده، در 02):
     PanelMenu.ActionName      کلید مجوز (مثل facility.loans.create) — تب‌ها و سرویس‌های هر تب
     RolePanelMenu             ماتریس نقش × مجوز (چک‌باکس‌ها)
     PanelUserRole             نقش کاربر
   ============================================================================ */
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET NOCOUNT ON;
GO

IF COL_LENGTH('dbo.PanelUser', 'UserCode')   IS NULL ALTER TABLE dbo.PanelUser ADD UserCode   VARCHAR(20)   NULL;
IF COL_LENGTH('dbo.PanelUser', 'BranchCode') IS NULL ALTER TABLE dbo.PanelUser ADD BranchCode NVARCHAR(50)  NULL;
IF COL_LENGTH('dbo.PanelUser', 'BranchName') IS NULL ALTER TABLE dbo.PanelUser ADD BranchName NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.PanelUser', 'CompanyId')  IS NULL ALTER TABLE dbo.PanelUser ADD CompanyId  VARCHAR(50)   NULL;
IF COL_LENGTH('dbo.Role', 'AllowedScopeType') IS NULL
    ALTER TABLE dbo.Role ADD AllowedScopeType TINYINT NOT NULL CONSTRAINT DF_Role_AllowedScopeType DEFAULT (0);
GO

-- کد کاربر یکتا (وقتی پر است)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_PanelUser_UserCode' AND object_id = OBJECT_ID('dbo.PanelUser'))
    CREATE UNIQUE INDEX UX_PanelUser_UserCode ON dbo.PanelUser (UserCode) WHERE UserCode IS NOT NULL;

-- دامنهٔ مجاز
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_Role_AllowedScopeType')
    ALTER TABLE dbo.Role ADD CONSTRAINT CK_Role_AllowedScopeType CHECK (AllowedScopeType IN (0, 1, 2));

-- یکتایی کلید مجوز (ActionName با پیشوند facility./admin.) را 03_panel_access_tests.sql بررسی می‌کند؛
-- ایندکس یکتا روی ActionName ممکن نیست چون منوهای قدیمی ممکن است ActionName تکراری داشته باشند.
GO

PRINT N'01_panel_access: ستون‌ها و ایندکس‌ها آماده است.';
