-- 02a: حذف ایندکس‌های یکتای قدیمیِ پروژهٔ اصلی که با طراحی جدید تناقض دارند
--  - UK_PanelUser_Email: Email حالا اختیاری است (چند NULL مجاز باشد)
--  - UX_PanelUserRole_PanelUserId_RoleOd: یک نقش را می‌شود در چند دامنه (شعبه/شرکت) به کاربر داد → جایگزین: UX_PanelUserRole_User_Role_Scope
--  - UX_Role_Title: یکتایی Title حالا روی (Kind, Title) است
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name='UK_PanelUser_Email' AND object_id=OBJECT_ID('dbo.PanelUser'))
    DROP INDEX UK_PanelUser_Email ON dbo.PanelUser;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_PanelUserRole_PanelUserId_RoleOd' AND object_id=OBJECT_ID('dbo.PanelUserRole'))
    DROP INDEX UX_PanelUserRole_PanelUserId_RoleOd ON dbo.PanelUserRole;
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name='UX_Role_Title' AND object_id=OBJECT_ID('dbo.Role'))
    DROP INDEX UX_Role_Title ON dbo.Role;
