/*
  04_panel_access_indexes.sql - indexes for the panel access queries (run after 01/02; re-runnable, only adds).
  Base has no index on RolePanelMenu (only PK) and PanelUserRole is indexed by (PanelUserId, RoleId), so:
    - keys of the user's roles (PanelAccessProvider, every Resolve / Panel/Me on a cache miss): RolePanelMenu by RoleId
    - users of a role / of a menu (LogoutAffectedPanelUsers, on access changes): PanelUserRole by RoleId, RolePanelMenu by PanelMenuId
  Measured on 20k users, 500 roles, 25k role-menu rows (D2): see 04_panel_access_indexes.md.
  Rollback: section 0 of 99_panel_access_rollback.sql (three DROP INDEX).
*/
SET NOCOUNT ON;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RolePanelMenu_RoleId' AND object_id = OBJECT_ID(N'dbo.RolePanelMenu'))
    CREATE INDEX IX_RolePanelMenu_RoleId ON dbo.RolePanelMenu (RoleId) INCLUDE (PanelMenuId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RolePanelMenu_PanelMenuId' AND object_id = OBJECT_ID(N'dbo.RolePanelMenu'))
    CREATE INDEX IX_RolePanelMenu_PanelMenuId ON dbo.RolePanelMenu (PanelMenuId) INCLUDE (RoleId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PanelUserRole_RoleId' AND object_id = OBJECT_ID(N'dbo.PanelUserRole'))
    CREATE INDEX IX_PanelUserRole_RoleId ON dbo.PanelUserRole (RoleId) INCLUDE (PanelUserId);

PRINT N'04_panel_access_indexes: done';
