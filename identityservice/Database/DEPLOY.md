# Panel access model: deploy guide for the bank DBA

Stage step-by-step (Identity + Facility, Persian): `docs/STAGE-DEPLOY.md`.

Target: the bank's **Identity** database (Base schema: `PanelUser`, `Role`, `PanelMenu`, `PanelUserRole`,
`RolePanelMenu`, `Person`). No new tables. SQL Server 2016+ (2017+ only for the optional test script 03).

## What the deploy changes
| Kind | Object |
|---|---|
| New columns | `PanelUser.UserCode varchar(20)`, `PanelUser.BranchCode nvarchar(50)`, `PanelUser.BranchName nvarchar(100)`, `PanelUser.CompanyId varchar(50)` (all NULL), `Role.AllowedScopeType tinyint NOT NULL DEFAULT 0` |
| New constraints / index | `DF_Role_AllowedScopeType`, `CK_Role_AllowedScopeType` (0 global, 1 branch, 2 company), `UX_PanelUser_UserCode` (unique, filtered `WHERE UserCode IS NOT NULL`) |
| Performance indexes (04) | `IX_RolePanelMenu_RoleId (RoleId) INCLUDE (PanelMenuId)`, `IX_RolePanelMenu_PanelMenuId (PanelMenuId) INCLUDE (RoleId)`, `IX_PanelUserRole_RoleId (RoleId) INCLUDE (PanelUserId)`; see `04_panel_access_indexes.md` |
| Data | 9 tab rows in `PanelMenu` get a permission key in `ActionName` (existing rows matched by `Url`, created if missing), 30 service rows under them (`IsInternalMenu = 1`), 5 roles (`admin`, `digital_branch`, `branch_user`, `company_manager`, `company_hr`) and their default matrix in `RolePanelMenu` |
| Not touched | Other menus, other roles and their links, users and their roles. No test users. |

Business rule kept from the document matrix: `digital_branch` has `admin.users.write` and `admin.roles.write`.

## Files
| File | Use |
|---|---|
| `deploy_panel_access.sql` | **Run this one.** Generated from `deploy-parts/precheck.sql` + `01` + `02` + `04` + `deploy-parts/postcheck.sql` by `Build-DeployScript.ps1`; do not edit by hand. |
| `99_panel_access_rollback.sql` | Rollback after a committed deploy. |
| `01_panel_access.sql`, `02_panel_access_seed.sql`, `04_panel_access_indexes.sql` | The same steps as separate scripts (development), in the order 01 -> 02 -> 04. |
| `02b_panel_access_test_users.sql`, `03_panel_access_tests.sql` | Test users and tests. **Test/UAT copies only, never on production.** |
| `05_vw_PanelUserAccess.sql` | Optional view `dbo.vw_PanelUserAccess`: each panel user's roles, effective scope, keys and the access result (same rule as PanelAccessProvider). Safe on production (read-only object). |
| `06_assign_panel_users.sql` | Assign one of the 5 roles + branch/company to existing panel users. Fill `@Assign`, run with `@Apply = 0` (preview), then `@Apply = 1`. |
| `02c_panel_access_more_test_users.sql` | More test users for the extra Facility test companies (03_more_test_data). **Test/UAT only.** |

## Steps
1. Take a backup (`BACKUP DATABASE ... WITH COPY_ONLY`). Stop or drain Admin.Api if possible.
2. Run (keep `-b`: sqlcmd then stops at the first error and returns exit code 1):
   ```
   sqlcmd -S <server> -d <IdentityDb> -E -b -I -f 65001 -i deploy_panel_access.sql -o deploy.log
   ```
   Use `-U <login> -P <password>` instead of `-E` for SQL authentication. `-f 65001` is required (Persian titles).
3. Check `deploy.log`:
   - Success: exit code 0 and the last line `deploy_panel_access: RESULT = SUCCESS`.
   - Failure: exit code 1 and a `FAIL` row / message. Nothing is changed in that case:
     - `pre-check FAILED`: a blocker in the current data (rows printed, e.g. a duplicated permission key or a
       column with another type). Fix it or send the log to the development team; nothing ran.
     - `post-check FAILED` / `transaction is gone`: 01 + 02 + 04 ran in one transaction (`XACT_ABORT ON`) and were
       rolled back. Send the log.
   - `INFO` rows only say that an existing role with the same title is reused.
4. Deploy (or restart) the Admin.Api version that uses the new columns.

Re-running the deploy is safe: it gives the same result (the 5 roles' panel-key links are synced to the matrix again,
so changes made to those 5 roles' keys in the panel are reset; personal and other roles are kept).

## Verify on a test/UAT copy (optional)
```
sqlcmd -S <server> -d <IdentityTestDb> -E -b -I -f 65001 -i 02b_panel_access_test_users.sql
sqlcmd -S <server> -d <IdentityTestDb> -E -b -I -f 65001 -W -s "|" -i 03_panel_access_tests.sql
```
The last row of 03 is `Total|Passed|Failed`; `Failed` must be 0 (48 tests today). 02b sets the test users'
password to the hash of the user `admin` if it exists.

## Rollback
```
sqlcmd -S <server> -d <IdentityDb> -E -b -I -f 65001 -i 99_panel_access_rollback.sql -o rollback.log
```
Drops the 3 indexes of 04 first, then removes test users (if any), the 5 roles if the deploy created them, the 30 service rows, tab rows the deploy created,
the tab keys, and the 01 columns/constraints/index. Base data that existed before is kept. Known limits: a tab's
previous `ActionName` value and links that old roles already had to existing tab rows cannot be told apart and stay.
Safe to run more than once. A later deploy works again on the rolled-back database.

## Tested (local copy of the Identity schema, SQL Server 2025 Express)
deploy -> 02b -> 03: 48/48 PASS; 12 injected wrong-data cases each caught by 03; 99 -> clean (0 new columns,
0 IX_ indexes, 0 keys); 99 again clean; deploy twice -> 02b twice -> 03: 48/48 PASS; deploy with a duplicated key -> pre-check
FAIL, no change; deploy with an extra key -> post-check FAIL, everything rolled back.
