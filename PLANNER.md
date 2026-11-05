# PLANNER - panel (تسهیلات سازمانی / نگین میثاق)

Plan source: `docs/TEAM-LEAD-PLAN.md`. Code map: `identityservice/docs/ARCHITECTURE.md`. Board owner: scrum-master; assigner: panel-hub.

## Current status
- 2026-10-24 branch `v3` (worktree `C:\Users\ASUS\Projects\adminPanel-v3`, from `feature/v2-combined`): `[AuthenticationUserAdminByCookie]` removed from Identity (`[RequirePermission]` only), Facility Resolve cache 30s via `Identity:AccessCacheSeconds`, local OmidBank.Common 14.7.4.8 stub so Facility builds/VS Code restore here. NOT committed. Details: `CHANGELOG-CLAUDE.md`.
- v3 (2026-10-24): Facility runs on SQL Server only, JWT Bearer only, with a dev-only mock Identity inside Facility (`Identity:Mock`, users and company numbers built from the panel data). `scripts/Run-FacilityDev.ps1` brings up DB + data + Facility + frontend + tests. Facility tests: 115, 114 pass, 1 skip (Minio), 0 fail; frontend tsc clean, vitest 100/100; `Test-FacilityMock.ps1` 193/193. Real Identity login still not testable here (Admin.Api does not build).
- `v2` at 7b912ee (frontend on `Panel/Me` + UserManagement, docs). Q5 changes (Facility) not committed yet.
- Identity cannot build here: `OmidBank.Common` 14.4.4 missing, feed `nuget.abromid.ir` unreachable -> U1..U6, R1..R10 blocked.
- Local up: Facility http://localhost:55454, frontend http://localhost:5173 (`dev:real`), SQLEXPRESS `FacilityPanel_Test`
  (11 companies, 41 loans; Alfa=1, Gamma=3), `IdentityPanel_Local` (Base subset + 01/02, 31/31). Logs: `local-run/`.
  Facility PID changes after Q5 restart (see Q5 report). Identity :5005 down.
- Running: Q5 backend-dev, Q7 frontend-dev, T1/T2 db-dev, Q4 facility-runner.

## Done
- Domain events (Loans + Approvals) in `facilitymanagement` (2026-10-23, branch `feat/v2-domain-events`): `DomainEntity` base, `Domain/Events/Loans`, dispatch inside `EfUnitOfWork.SaveChangesAsync` (before save, same transaction), ChangeLog written from events instead of 6 manual `Log(...)` calls (text/category/JSON unchanged). 5 new tests in `LoanDomainEventTests`; suite 86 pass / 17 fail, the same 17 as before the change (SQLite "APPLY" query in loan list, ER/migration scripts, access matrix). Also fixed 3 compile errors and stale tests on v2 HEAD.
- Access model on Base Identity: 5 columns, no new tables; SQL 01/02/03; `[RequirePermission]`, Resolve, `Panel/Me`, logout on access change.
- UserManagement endpoints protected; digital branch has user-management write (document matrix).
- `Run-Local.ps1` on SQL 01/02/03 + `Test-PanelAccess.ps1` (24/24 with fake JWT/Redis).
- Q1 frontend wired to `Panel/Me` + UserManagement (7b912ee, vitest 85/85, tsc ok).
- Q2 `IdentityPanel_Local` 31/31 PASS, re-runnable. Q3 contract Facility<->Resolve identical, 35/35 keys match.

## Tasks
| # | Owner | Task | Depends | Acceptance test | Status |
|---|---|---|---|---|---|
| Q4 | facility-runner | Restart frontend, smoke new UI (mock + real-mode login page) | Q1 | `npm run dev` per role in mock: tabs/buttons match seed matrix; real mode: login page 200 | done (all 5 roles match matrix) |
| Q5 | backend-dev | Test path -> `02_panel_access_seed.sql`; log Identity 401/403 in `IdentityAuthorizationClient.cs` | Q3 | `dotnet test facilitymanagement/FacilityManagement.sln` all green; Facility swagger 200 | done (67 pass; 9747e87) |
| Q6 | db-dev | Standing: re-run 03 + negative tests after any SQL change | T1,T2 | 03 31/31; injected wrong grant -> FAIL lines | done 8/8 caught; fixed test 26 (71a1ddd); repeats on every SQL change |
| Q7 | frontend-dev | Real mode: hide/disable user-management actions Identity has no endpoint for (create/edit user, role assignment, per-user grant/deny, reset password, force logout) instead of 501; fix audit tab key `admin.audit.read` (not granted by Identity) | Q1 | vitest + tsc green; real mode shows no action that returns 501; audit tab visibility uses a seeded key | done (vitest 86/86; 13d3841) |
| T1 | db-dev | `identityservice/Database/99_panel_access_rollback.sql` (drop 5 columns/constraints/index, delete seed rows), re-runnable | - | on `IdentityPanel_Local`: 01->02->99 => `sys.columns` == `local-run/00_base_schema.local.sql` | done (e3101c9) |
| T2 | db-dev | Split 02: production seed (keys, roles, matrix) vs test users (`*.test`) | T1 | fresh DB: 02 creates no `*.test`; with test-user script 03 still 31/31 | done (e3101c9) |
| T3 | team-lead | README deployment note: 01 -> 02 -> Admin.Api -> keys -> Facility; rollback = 99 | T1,T2 | reviewed by panel-hub | open |
| T4 | frontend-dev | Production build against real APIs, no mock in bundle | Q7 | `npm run build` 0 errors; grep bundle: no mock | done (.env.production, no mock in bundle) |
| T5 | backend-dev | Facility fixes from Q3 (= Q5) | Q3 | all Facility tests green | done |
| R3 | panel-hub | Ask bank: is `ActiveToken` shared with mobile app? (revoke by mobile logs out app too) | - | written answer; if shared -> R3 fix task | open (question) |
| U1 | backend-dev | Local NuGet source for OmidBank (VPN or `C:\nuget-local`) | OmidBank package | `dotnet restore identityservice/IdentityService.sln` exit 0 | blocked: OmidBank package |
| U2 | backend-dev | Full Identity build | U1 | `dotnet build ... -c Debug` 0 errors | blocked: U1 |
| U3 | db-dev | Restore real Base backup as `Identity_BaseCopy_Local`, run 01->02->03 | U2, Base backup | 31 PASS 0 FAIL; re-run unchanged | blocked: Base backup |
| U4 | backend-dev | Admin.Api :5005 on U3 DB, keys via env vars | U3, dev Redis | `/swagger` 200; no schema change by `InitialiseDatabaseAsync` | blocked: U3 |
| U5 | facility-runner | `pwsh scripts/Test-PanelAccess.ps1 -Password .. -CaptchaBypass ..` | U4 | 24/24 PASS | blocked: U4 |
| U6 | facility-runner | Manual: change role -> affected user 401 | U5 | criterion 6 on real Redis/ActiveToken | blocked: U5 |
| R1,R2 | backend-dev | Move DB queries of `PanelAccessProvider` / logout filter into a repository | U2 | U5 24/24, U6 | blocked: U2 |
| R4-R10 | backend-dev | BaseResult shape, permissionVersion, scope-lockout log, DevBypass startup warning, InternalApi:Key placeholder | U2 | per TEAM-LEAD-PLAN §2 | blocked: U2 |
| T6 | facility-runner | Full UI E2E per role | U5, Q7 | checklist per role in `scripts/out/` | blocked: U5 |

| U0 | backend-dev | Local dev OmidBank.Common (tools/OmidBank.Common.Local) in Identity style | - | Identity build 0 errors with local package | running (option 3); full build blocked: ~15 Identity files masked by a secret scanner -> need clean files from the bank repo |
| R1,R2 | backend-dev-2 | (worktree be2) DB queries of PanelAccessProvider / logout filter -> repository | - | same behaviour; compiles after U0 | running |
| B2 | backend-dev-3 | (worktree be3) Facility in-process E2E with fake Identity Resolve, 24 cases | - | dotnet test green | running |
| D1 | db-dev | (worktree db1) 03: scope vs users for every role, duplicate keys, orphan rows | - | 03 all PASS + negative tests caught | running |
| D4 | db-dev | (worktree db1) deploy_panel_access.sql + DEPLOY.md for the bank DBA | T1,T2 | deploy -> 02b -> 03 PASS; 99 clean; redeploy PASS | running |
| D2 | db-dev-2 | (worktree db2) volume data, query plans, 04_panel_access_indexes.sql if worth it | - | before/after logical reads | running |

```mermaid
gantt
  title Panel - to bank test environment (relative days)
  dateFormat X
  axisFormat d%s
  section Now
  Q5 Facility fixes        :active, q5, 0, 1
  Q7 UI real-mode actions  :active, q7, 0, 1
  T1 rollback 99           :active, t1, 0, 1
  T2 seed split            :active, t2, after t1, 1
  Q4 UI smoke              :active, q4, 0, 1
  Q6 SQL re-test           :q6, after t2, 1
  T4 prod build            :t4, after q7, 1
  T3 deploy note           :t3, after t2, 1
  section Blocked (after OmidBank package)
  OmidBank package         :crit, pkg, 2, 1
  U1-U2 restore+build      :u12, after pkg, 1
  U3 Base copy SQL         :u3, after u12, 1
  U4 Admin.Api up          :u4, after u3, 1
  U5-U6 real E2E           :u56, after u4, 1
  R1-R10 review fixes      :r, after u12, 2
  T6 UI E2E                :t6, after u56, 1
```

## Next task
- Review v3 changes, then commit/push `v3` (not done). Then decide: restore a dev Identity host (`PanelBuildCheck`, deleted in 2576c77) for a real login test, or get the OmidBank package.
- Run scripts/Test-BearerLogin.ps1 against the real Identity (needs the OmidBank package / a running Identity).

## Backlog
- [ ] **Domain events, remaining 18 manual `Log(...)` sites** in `facilitymanagement` Application: Companies (7), Employees (6), BasicInfo (6: CreateReason, DeleteReason, UpdateReason, UpdateBasicInfo, SaveScheme, DeleteScheme). These carry restore payloads (RestoreKinds, versions, snapshots), so events must carry that data; port one context at a time with parity tests. Then Outbox/Inbox and Gateway (see `Docs/Domain-Events-Design.md` on `feat/facility-domain-events`).
- [ ] v2 test suite: 17 baseline failures (EF SQLite "APPLY" in loan list query, ER doc and migration script tests, PanelAccessE2E matrix, SampleData). Not caused by domain events.
- OmidBank package (bank VPN, `.nupkg`, or `bin` of a working build) + dev Redis + real Base DB backup -> unblocks U1..U6, R1..R10.

## Questions for the user
1. OmidBank: VPN, `OmidBank.Common.14.4.4.nupkg`, or a build `bin` folder - which can you provide? Also dev Redis address and a Base Identity DB backup.
2. R3: is the `ActiveToken` table shared with the mobile app? (Access change currently logs the person out everywhere.)
3. Contract duration "3 ماه": is 3 months the default value?
4. Digital-branch approval step: is removing `facility.digital-approval.decide` from the role enough, or a global on/off in Basic Info?
5. "Facility name like Identity": one example please.

Last updated: 2026-10-24 22:00
