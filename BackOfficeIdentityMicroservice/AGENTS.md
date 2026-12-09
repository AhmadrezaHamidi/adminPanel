# AGENTS.md — Repository scaffolding conventions

Portable playbook for coding agents, taken from OmidBank.Facility and kept in step with it. Apply to keep uniformity when adding features.

## 1. Foldering structure

```
src/
  Core/
    *.Domain/              # aggregates, value objects / payloads
    *.Contracts/           # DTOs, options, enums, ports, persistence interfaces
    *.ApplicationService/  # use-cases, validators, app mapping, orchestration
    *.DomainService/       # optional domain services
  Infrastructure/
    Data/
      *.EfSqlServer/       # persistence entities, repos, DbContext
      *.EfCoreMigration/   # migrations / design-time
    Services/              # external adapters (HTTP providers, etc.)
    *.InversionOfControl/  # composition glue
  Endpoints/
    *.WebApi/              # controllers / HTTP surface
    *.Host/                # bootstrap, DI host, config, health, observability
  Resource/
    *.Resource.Globals/    # shared error codes / messages
tests/
  *.UnitTest/
  *.IntegrationTest/
  Test.Common/
```

Feature folders: plural capability name. Pick one plural form and keep it across the solution.

## 2. Subproject structure

| Layer | Role |
|-------|------|
| Domain | Aggregate + payload/value model |
| Contracts | Request/Response/Options/Enums/Abstractions/DAL ports |
| Application | Query/Command, Handler, Validators, Profile, facade/orchestration service |
| Infrastructure.Services | Factory + provider folders (`{Provider}/{Request,Response,Service,MappingProfile}`) |
| Infrastructure.Data | Entity + EntityProfile + Command/Query repositories |
| WebApi | Endpoint actions only |
| Host | Config sections + external base URLs/paths |
| Resource | User-facing error strings/codes |
| Tests | Unit + Integration mirroring feature |

**Dependency rule:** Domain ← Contracts ← Application ← Infrastructure / Endpoints. Endpoints never talk to adapters or repos directly.

## 3. Naming convention

| Kind | Pattern |
|------|---------|
| Feature folder | `{Feature}` pluralized consistently |
| Aggregate | `{Feature}` or `{Feature}{Operation}` |
| Nested payload | `{Feature}Payload` |
| API DTOs | `{Feature}Request` / `{Feature}Response` |
| Provider enum | `E{Feature}Provider` |
| Options | `{Feature}Options` + `SectionName` const |
| Ports | `I{Feature}Service`, `I{Feature}Factory` |
| Adapter types | `{Provider}{Feature}…` |
| EF entity | `{Feature}Entity` |
| Repos | `I{Feature}sCommandRepository`, `{Feature}QueryRepository` |
| MediatR | `{Feature}Query` / `{Feature}Command` + matching Handler |
| Validators | `{Feature}RequestValidator` + query/command validator |
| Route | kebab-case capability path |
| Facade method | `{Feature}(…)` on application facade |
| Config path prop | `{Feature}Path` (or equivalent) on provider options |
| Errors | `{Feature}Failed` + field messages |

PascalCase types. Namespaces follow folders. JSON names on adapter DTOs match upstream contracts.

## 4. Pattern usage

### Vertical flow

```
Controller → MediatR → FluentValidation → Application facade
  → persistence lookup + validity window hit?
  → else Factory.Create(Options.Provider).Call
  → map to domain payload → Register / Renew → SaveChanges
  → Result<T>
```

### Patterns in force

- Clean / onion layers
- CQRS-lite via MediatR
- Factory + multi-provider enum
- Result type for success/failure
- Optional DB-backed freshness cache (e.g. Days/Hours window)
- Static mapping profiles
- Convention DI scan: `*Service`, `*Factory`, `*Repository`
- Options bind in Application DI
- Domain factory methods: `Register` / `Reconstitute` / `IsValid` / `Renew`
- Thin handlers delegate to facade only
- Host = composition; WebApi = transport

### New feature — must edit manually

Contracts, Domain, Application (CQS/validators/profile/facade method/DI options), provider adapter stack, provider options path, EF entity/repos/DbContext, controller, errors, host config (+ integration stubs if tests exist).

### New feature — auto-wired

Handlers, validators, scanned `*Service` / `*Factory` / `*Repository`.

## 5. Test generation

### Unit

- Domain aggregate tests
- Profile / Handler / RequestValidator / QueryValidator tests
- Factory + provider service/profile tests
- Update facade test harness (new deps in CreateSut)
- Update DI registration tests + options coverage

### Integration

- `{Feature}EndToEndTests` on shared infrastructure collection
- Test host factory: `With{Feature}Provider(…)`
- External stub: success (and failure) HTTP fixtures
- Stub path equals configured provider path
- Ensure schema available in test host (`EnsureCreated` or migrations)

### Style

Mocking library + FluentAssertions. Assert cache hit skips external call; cover insert vs renew paths.

## 6. Other uniformity rules

1. Validate freshness window when caching is used.
2. Lookup keys = natural identity fields of the request.
3. Normalize/transform at adapter boundary; store clean domain shape.
4. Shared token/session cache for provider auth when needed.
5. User-facing errors live in the Resource project.
6. No business rules in controllers.
7. Clone nearest complete feature slice; do not invent a new shape.
8. Primary constructors, file-scoped namespaces, nullable enabled.
9. Shipping real DB → add migration; tests may bootstrap schema.
10. One capability = one vertical slice across all layers.
11. Consume shared OmidBank packages only as NuGet `PackageReference`. Never add them as solution projects, submodules, or `ProjectReference`, even when sibling repos exist under `../`:
    - `OmidBank.Common`: version `0.0.18`, packed from the repo-root `Common/` folder (`cd Common && dotnet pack -c Release -o ../BackOfficeIdentityMicroservice/nupkgs`) and committed in `nupkgs/`, the only local feed in `nuget.config`, so a fresh clone restores without sibling folders. When Common changes, bump `<Version>` in `Common/OmidBank.Common.csproj`, repack, delete the old .nupkg and update the PackageReference versions.
    - No Observability code: `OmidBank.Observability` is not used and Common has no `Observability` folder (removed on request), so there is no shared request logging or exception-to-status middleware.
13. One top-level type per file (class, record, struct, enum, interface, delegate), named after the type, e.g. `CreateWageDefinitionCommand.cs`. Never group related DTOs, enums, validators, handlers, EF configurations or profiles in one file. Nested types stay inside their parent. No `file`-scoped types. Split any multi-type file you touch.


## 7. BackOffice.Identity specifics

- Aggregates: `PanelUser` (with `PanelUserRole` memberships), `Role` (Kind = Role or Group, Scope = Global/Branch/Company, with `RolePermission` grants), `Permission` (menu item and/or API key), `PanelSession` (one per access token, stored by token hash), `LoginChallenge` (the SMS step of a login), `LoginThrottle` (failed passwords per user name), `OtpThrottle` (wrong SMS codes and login SMS per user, `Login:Otp*`) and `SecurityEvent` (append-only).
- Aggregates refer to each other by `BusinessId` only. Work across aggregates goes through `IPanelSessionPolicy` (DomainService) and one `SaveChanges`. No domain events.
- Passwords: bcrypt (cost 12) behind `IPasswordHasher`; a new or reset password sets `MustChangePassword`, and such a user gets no permission keys until the password is changed (pentest AUTH-03).
- Login: `Login` (captcha → throttle → password, sends the SMS code) → `login/otp` (SMS code) → session; when the password is temporary or expired `login/otp` answers `mustChangePassword` without a session and `login/change-password` (same tracker, only after the right code) replaces the password and opens the session. A session is tied to the browser (`X-Client-User-Agent` fingerprint, SESS-07) and `Login:MaxSessions` ends older sessions (SESS-09).
- Any change to a user's roles, status or password, and any change to a role's permissions or members, ends the affected users' sessions.
- `SecurityEvent` rows are never updated or deleted: the repository only inserts, `AppDbContext` refuses modified/deleted entries, and the migration adds an INSTEAD OF UPDATE, DELETE trigger.
- Dates use `DateTime.Now` (local time), never `UtcNow`. Schema changes are EF Core migrations only, never hand-written SQL scripts (the append-only trigger is the one `migrationBuilder.Sql` in the initial migration).
- Reserved user names (`admin`, `root`, ...) are refused for new users (AUTH-08).
