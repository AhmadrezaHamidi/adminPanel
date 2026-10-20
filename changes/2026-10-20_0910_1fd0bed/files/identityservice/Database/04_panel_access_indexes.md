# 04_panel_access_indexes - measurements (D2)

DB: `IdentityPanel_Db2_Local` (copy of `IdentityPanel_Local` + 01/02/02b), volume data:
20,011 users, 506 roles, 499 menus, 25,056 RolePanelMenu, 26,877 PanelUserRole, 30,000 ActiveTokens.
`SET STATISTICS IO/TIME ON`, warm cache, logical reads of run 1, avg elapsed of 5 runs.

| Query (caller) | Before reads | After reads | Before ms | After ms | Scans removed |
|---|---|---|---|---|---|
| P3 keys of user's roles: RolePanelMenu JOIN PanelMenu, IsActive, ActionName not null (PanelAccessProvider, every cache miss) | 75 (RolePanelMenu 68) | 12 (RolePanelMenu 5) | 4.6 | 0.5 | RolePanelMenu PK scan |
| L1 users of a role: PanelUserRole by RoleId (LogoutAffectedPanelUsers) | 62 | 2 | 1.2 | 0.0 | PanelUserRole index scan |
| L2 users of a menu: RolePanelMenu by PanelMenuId -> PanelUserRole (LogoutAffectedPanelUsers) | 130 | 139 | 4.9 | 1.4 | both scans |
| P1 user + person, P2 active roles of user | 4 / 8 | 4 / 8 | ~0 | ~0 | already seeks |

Notes
- ActionName prefix filter (`facility.` / `admin.`) runs in memory after P3, so it needs no index.
- L2: reads +9 because the most common menu sits in ~50 roles (one seek per role), but time drops 3.5x and no scan;
  reads would grow with table size before, stay flat after.
- PanelMenu PK scan in P3 stays (499 rows, 7 reads); not worth an index.
- Not changed: Person / ActiveTokens lookups by MobileNumber (Base tables, ActiveTokens is nvarchar(max)) - outside D2.

Checks: 04 run twice (re-runnable, only adds); 99 -> 01 -> 02 -> 02b -> 04 -> 03 twice: 31/31 PASS, 99 drops the 3 indexes.
03 on the volume data itself gives 6 FAIL by design (perf roles/menus change catalog counts), not caused by 04.
