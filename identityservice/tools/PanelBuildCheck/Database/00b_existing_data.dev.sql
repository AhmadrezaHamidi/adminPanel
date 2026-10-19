/* =====================================================================
   00b (فقط توسعه) — داده‌ای شبیه دیتابیس فعلی پروژه، قبل از اسکریپت‌های پنل
   ---------------------------------------------------------------------
   - نُه تب طرح که در پنل فعلی هست (بدون PermissionKey)
   - یک منوی دیگر پروژه (مدیریت مشتریان) و نقش ادمین فعلی SuperAdmin با همان منو
   بعد از 01b..05 این ردیف‌ها باید دست‌نخورده بمانند (فقط PermissionKey تب‌ها پر می‌شود).
   ===================================================================== */

SET NOCOUNT ON;
DECLARE @now DATETIME = GETDATE();

INSERT dbo.PanelMenu (ParentId, Title, Url, IsRootMenu, IsInternalMenu, CreationTime, IsActive)
VALUES (NULL, N'اطلاعات پایه طرح', '/basic-info', 1, 0, @now, 1),
       (NULL, N'مدیریت شرکت‌ها', '/companies', 1, 0, @now, 1),
       (NULL, N'پرسنل شرکت', '/personnel', 1, 0, @now, 1),
       (NULL, N'تخصیص وام', '/loan-allocation', 1, 0, @now, 1),
       (NULL, N'تأیید مدیر شرکت', '/manager-approval', 1, 0, @now, 1),
       (NULL, N'تأیید اعتبارات', '/credit-approval', 1, 0, @now, 1),
       (NULL, N'داشبورد مدیریتی', '/dashboard', 1, 0, @now, 1),
       (NULL, N'مدیریت کاربران', '/user-management', 1, 0, @now, 1),
       (NULL, N'گزارش تغییرات', '/change-log', 1, 0, @now, 1),
       (NULL, N'مدیریت مشتریان', '/customers', 1, 0, @now, 1);

INSERT dbo.Role (Title, PersianTitle, IsActive, Description, CreatedAt, Kind)
VALUES ('SuperAdmin', N'مدیر ارشد سامانه', 1, N'نقش فعلی پروژه', SYSUTCDATETIME(), 0);

INSERT dbo.RolePanelMenu (RoleId, PanelMenuId)
SELECT r.Id, m.Id FROM dbo.Role r CROSS JOIN dbo.PanelMenu m
WHERE r.Title = 'SuperAdmin' AND m.Url IN ('/customers', '/user-management');
GO
