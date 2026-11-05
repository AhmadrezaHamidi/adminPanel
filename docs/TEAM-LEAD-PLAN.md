# Team-lead plan: from here to "ready for the bank's test environment"

Date: 2026-10-20. Owner: team-lead. Board: `PLANNER.md`. Code map: `identityservice/docs/ARCHITECTURE.md`.
Running now (not repeated here): Q1 frontend-dev (UI on `Panel/Me`), Q3 backend-dev (Facility contract/keys check).

## 0. State
- Facility + frontend run locally (SQLEXPRESS `FacilityPanel_Test`). `IdentityPanel_Local` passes SQL 01/02/03 (31/31, re-runnable).
- Identity does not build here: `OmidBank.Common` 14.4.4 (referenced only by `src/IdentityService.Domain`) is missing.
- Everything that needs a real token (login, `Panel/Me`, Resolve, authorized Facility calls, `Test-PanelAccess.ps1`) is untested on real code.

## 1. Unblock OmidBank.Common (critical path)
Need from the bank side (any one):
  a) bank VPN so `custom-nuget/NuGet.Config` (`nuget-group`, nuget.abromid.ir) resolves; or
  b) `OmidBank.Common.14.4.4.nupkg` (+ its dependencies) copied to `C:\nuget-local`; or
  c) `bin/` of a successful Identity build (contains `OmidBank.Common.dll`) to pack into (b).
Also: a dev Redis (or the bank dev Redis address), and a copy (backup) of the real Base Identity DB, for (3) below.

Steps once available (owner: backend-dev, then db-dev, then facility-runner):
| # | Step | Acceptance |
|---|---|---|
| U1 | `dotnet nuget add source C:\nuget-local -n omid-local` (only for b/c) | `dotnet restore identityservice/IdentityService.sln` exits 0 |
| U2 | `dotnet build identityservice/IdentityService.sln -c Debug` | 0 errors; warnings count recorded |
| U3 | Restore Base backup as `Identity_BaseCopy_Local`; run `Database/01` -> `02` (`@TemplateUserName` = a real dev user) -> `03` | 03: 31 PASS, 0 FAIL; second run of 01+02 unchanged |
| U4 | Admin.Api on :5005, `ASPNETCORE_ENVIRONMENT=Development`, `ConnectionStrings:IdentityConnection` -> U3 DB, `InternalApi:Key`, `Captcha:DevBypass` set via env vars (never in a committed appsettings) | `/swagger` 200; `InitialiseDatabaseAsync` makes no schema change on the copy (compare `sys.columns` before/after) |
| U5 | Facility with same `InternalApi__Key`; `pwsh scripts/Test-PanelAccess.ps1 -Password <pwd> -CaptchaBypass <v>` | 24/24 PASS (`scripts/out/panel-access-e2e.txt`) |
| U6 | Manual: change a role in UserManagement as admin, affected user's next call -> 401 | criterion 6 proven on real Redis/ActiveToken |
Risk: `InitialiseDatabaseAsync` may try EF migrations/seed on the copy -> run it only on the copy, never on shared DBs.

## 2. Code review of the new Identity code (owner: backend-dev; after U2 so it can be compiled)
| # | Finding (file) | House-style fix | Risk | Test |
|---|---|---|---|---|
| R1 | `Admin.Api/Authorization/PanelAccessProvider.cs` queries `ApplicationDBContext` directly from the API layer | Move the 3 queries to `IPanelAccessReadRepository` in `src/IdentityService.Domain/Services/UserManagementPanel/` + impl in `src/IdentityService.Infrastructure/Repositories/UserManagementPanel/` (Scrutor registers it); provider keeps token/Redis/JWT and scope rule only | low (pure move) | U5 still 24/24 |
| R2 | `LogoutAffectedPanelUsersAttribute.cs` also uses the DbContext + `ExecuteUpdateAsync` in a filter | Same repository (`GetAffectedUserIdsAsync`, `RevokeSessionsAsync`); filter only orchestrates | low | U6 |
| R3 | **Revoke by `Person.MobileNumber` deactivates every `ActiveToken` of that mobile** - if mobile-app tokens share the table, an access change logs the person out of the mobile app too | Confirm with the bank whether `ActiveToken` is shared; if yes filter by panel tokens (token issued by Admin.Api login, e.g. Redis key existence or a device/app marker) | **high** (customer impact) | query `ActiveToken` on a real copy: count rows per mobile by app |
| R4 | `InternalAuthorizationController` / `PanelAccessController` return anonymous objects; rest of Admin.Api uses `BaseResult(MessageResponse.GenerateMessageResponse(...))` | Keep the exact JSON shape (Facility depends on it) but build it via `BaseMessageResponse<T>` + `EResponseStatusCode`; verify serialized field names are identical before switching | medium (contract) | Facility client unit test + U5 |
| R5 | Resolve returns HTTP 200 with body `statusCode=401` for a bad token, HTTP 401 for a bad key | Document in the controller summary and README (Facility reads the body); do not change without changing Facility | low | - |
| R6 | `permissionVersion` is always 0 | If Facility caches grants (Q3 tells), return a real version (e.g. max of `RolePanelMenu`/`PanelUserRole` change time) or make Facility not cache; otherwise drop the promise from docs | medium (stale access after change) | change role -> Facility reflects it on next request |
| R7 | Every guarded request = Redis read + JWT validate + 3 DB queries; Facility calls Resolve per request | Per-request cache already exists (`HttpContext.Items`); add nothing until load is measured; note for the bank perf test | low | - |
| R8 | Scope conflict (`types.Count != 1`) or missing branch/company silently returns null -> user sees 401 | Log a warning with user id and reason (house logger) so support can explain the lockout | low | 03 already covers data; check log line |
| R9 | `Captcha:DevBypass` honoured whenever `ASPNETCORE_ENVIRONMENT=Development` | Make sure the bank test env is not "Development"; add a startup warning log when bypass is configured | medium (security) | grep test-env config; startup log |
| R10 | **done (fix/open-tasks)**: `InternalApi:Key` absent from appsettings -> Resolve closed (by design) | Add an empty placeholder key + README line for ops; value only from env/secret store | low | Run-Local smoke "Resolve with shared key" |
| R11 | **done (fix/open-tasks)**: panel users could not be created from the panel; a Person with an empty mobile / empty email made the 2nd user fail on `UX_Person_MobileNumber` / `UK_PanelUser_Email` | `POST/PUT UserManagement/PanelUsers*` (create, profile, roles, reset password, revoke sessions); placeholder mobile `P`+10 digits, email `<user>@panel.local`; password via `UserModel.SetPassword` | medium (needs U2 build) | `Test-PanelAccess.ps1` creates 2 users in a row and logs both in; vitest `users-create.stories` |

## 3. Release readiness for the bank test environment
| # | Item | Owner | Depends | Acceptance |
|---|---|---|---|---|
| T1 | `identityservice/Database/99_panel_access_rollback.sql`: drop the 5 columns/constraints/index and delete the seed rows (keys `facility.`/`admin.`, test `*.test` users), re-runnable | db-dev | - | on `IdentityPanel_Local`: 01->02->99 leaves Base schema == `00_base_schema.local.sql` (compare `sys.columns`) |
| T2 | Split 02: production seed (keys, roles, matrix) vs test users (`*.test`) so test users never reach the bank | db-dev | T1 | 02 on a fresh DB creates no `*.test`; 03 still 31/31 with the test-user script added |
| T3 | Deployment note in README: order Identity SQL 01 -> 02 -> deploy Admin.Api -> set keys -> deploy Facility; rollback = 99 | team-lead | T1,T2 | reviewed by panel-hub |
| T4 | Frontend build against real APIs (`npm run build`), no mock in prod bundle | frontend-dev | Q1 | `npm run build` 0 errors; grep bundle for mock |
| T5 | Facility: fix what Q3 reports | backend-dev | Q3 | `dotnet test facilitymanagement/FacilityManagement.sln` all green |
| T6 | Full local E2E once U5 passes, through the UI (each test user sees only its tabs/buttons) | facility-runner | U5,Q1 | checklist per role in `scripts/out/` |

## 4. Open document decisions (owner: panel-hub -> user)
- Contract duration: unit is months (`ContractDurationMonths`); user said "3 ماه" - confirm whether 3 is the **default** value.
- Digital branch user management: decided = document matrix (write). Done in 02/03.
- Digital-branch approval step is optional per document ("admin decides"): today = admin removes `facility.digital-approval.decide` from the role. Confirm that is enough (vs a global on/off setting in Basic Info).
- "Facility name like Identity": still unclear; ask the user for one example.

## 5. Order (critical path first)
1) U1-U6 (blocked on the bank) 2) R3 (ask the bank now, no build needed) 3) T1, T2 (db-dev, can start now)
4) R1, R2, R4-R10 after U2 5) T4, T5 after Q1/Q3 6) T3, T6 last.
Can start today without the bank: R3 question, T1, T2, T3 draft, T4/T5 after Q1/Q3.
