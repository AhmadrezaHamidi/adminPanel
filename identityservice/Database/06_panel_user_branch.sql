/* =====================================================================
   06 — نام و کد شعبهٔ کاربر پنل (فرم کاربر سند و نمونهٔ پنل، جدول ورودی‌ها فیلد ۲۵۷)
   ---------------------------------------------------------------------
   فقط پروفایل و «ثبت‌کننده» است؛ دامنهٔ دسترسی همچنان از PanelUserRole.ScopeId می‌آید.
   idempotent.
   ===================================================================== */

IF COL_LENGTH('dbo.PanelUser', 'BranchCode') IS NULL
    ALTER TABLE dbo.PanelUser ADD BranchCode NVARCHAR(50) NULL;

IF COL_LENGTH('dbo.PanelUser', 'BranchName') IS NULL
    ALTER TABLE dbo.PanelUser ADD BranchName NVARCHAR(100) NULL;
GO

-- کاربرانی که فقط یک انتساب شعبه دارند: کد شعبه از همان انتساب پر شود (نام بعداً از پنل)
UPDATE u SET u.BranchCode = x.ScopeId
FROM dbo.PanelUser u
CROSS APPLY (SELECT MIN(ur.ScopeId) AS ScopeId, COUNT(DISTINCT ur.ScopeId) AS Cnt
             FROM dbo.PanelUserRole ur WHERE ur.PanelUserId = u.Id AND ur.ScopeType = 1) x
WHERE u.BranchCode IS NULL AND x.Cnt = 1;

PRINT N'06 انجام شد.';
