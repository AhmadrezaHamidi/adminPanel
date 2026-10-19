# PLANNER - panel (تسهیلات سازمانی / نگین میثاق)

## Current status
- Branch `v2` at 7da4afc + local: `identityservice/docs/ARCHITECTURE.md` (not pushed yet).
- Identity cannot build on this machine: `OmidBank.Common` 14.4.4 package missing, feed `nuget.abromid.ir` unreachable.
- Running agent: frontend-dev (wire UI to `Panel/Me` + UserManagement).
- Local up: Facility http://localhost:55454 (PID 16176), frontend http://localhost:5173 (PID 25092), SQLEXPRESS
  `FacilityPanel_Test` (11 companies, 41 loan requests; Alfa=1, Gamma=3). Logs: `local-run/`.
  Stop: `Stop-Process -Id 16176,25092,21640,18468 -Force`. Identity :5005 down (blocks login and authorized calls).

## Done
- Access model on Base Identity: 5 columns, no new tables; SQL 01/02/03 (31/31 PASS on a Base copy).
- `[RequirePermission]` (IdentityService.Common), `Internal/Authorization/Resolve`, `Panel/Me`, logout on access change.
- UserManagement endpoints protected; digital branch has user-management write (document matrix).
- `Run-Local.ps1` updated to SQL 01/02/03 and `scripts/Test-PanelAccess.ps1` (E2E 24/24 with fake JWT/Redis).
- Architecture map of Identity: `identityservice/docs/ARCHITECTURE.md`.

## Next task
- Review and push the frontend-dev result; record what facility-runner brought up.

## Task queue (idle agent takes the first open task of its kind; panel-hub assigns)
| # | Owner | Task | Status |
|---|---|---|---|
| Q1 | frontend-dev | Wire UI to `Panel/Me` + UserManagement (key-based tabs/buttons) | running |
| Q2 | db-dev | `IdentityPanel_Local`: minimal Base schema of the 7 tables 01/02/03 use (from Entity + Configuration), then run 01 -> 02 -> 03 | done: 31/31 PASS, re-run same (DDL: local-run/00_base_schema.local.sql) |
| Q3 | backend-dev | Facility: run all tests; check Facility's Identity client matches `Internal/Authorization/Resolve` and that Facility enforces the keys of the matrix (incl. digital approval) | done: contract OK, 35/35 keys match; tests 64/3 fail (1 stale path to 05_*.sql) |
| Q4 | facility-runner | After Q1: restart frontend, smoke the new UI against the mock backend | open |
| Q5 | backend-dev | Fix test path to 02_panel_access_seed.sql, log Identity 401/403 in IdentityAuthorizationClient, rerun tests | running |
| Q6 | db-dev | Re-run 03 + negative tests after any SQL change | open |

## Backlog
- Get `OmidBank.Common` (bank VPN or .nupkg) -> full Identity build, SQL 01/02/03 on a Base DB, real-login E2E.
- Open question: unclear request "Facility name like Identity".

Last updated: 2026-10-20
