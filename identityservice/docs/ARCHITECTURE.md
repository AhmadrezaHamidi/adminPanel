# IdentityService architecture map (where things live, how to add code)

Paths are relative to `identityservice/`.

## Projects
| Project | References | Notes |
|---|---|---|
| `Admin.Api` | Common, Application, Infrastructure, IoC | panel API (MediatR 12.4); global usings for `OmidBank.Common*` |
| `src/IdentityService.Api` | Application, IoC, Services | legacy/mobile API |
| `src/IdentityService.Application` | Contracts, Domain, Services | handlers, `DependencyInjection.cs` |
| `src/IdentityService.Contracts` | Domain, Services | `Transaction/IUnitOfWork`, `ITransactionManager`, Command/Query repo interfaces |
| `src/IdentityService.Infrastructure` | Contracts, Services | EF Core 8 SqlServer, Dapper, MongoDB |
| `src/IdentityService.IoC` | Infrastructure, Services | Scrutor 4.2.2 |
| `src/IdentityService.Services` | Domain | |
| `src/IdentityService.Domain` | none | **only `PackageReference OmidBank.Common 14.4.4`** (others get it transitively) |
| (not a project) | `OmidBank.Common.Authorization` | panel access: `[RequirePermission]`, `IPanelAccessProvider`, `PanelAccess`, `PanelScopeType`, shared with Facility; see `docs/OmidBank.Common-Authorization.md` |

Private feed: `custom-nuget/NuGet.Config` (source `nuget-group`, `nuget.abromid.ir`), bank network only.

## DI
- `src/IdentityService.IoC/DependencyContainer.cs` `RegisterServices`: Scrutor scans classes in the namespace of
  `BaseRepository` (`IdentityService.Infrastructure.Repositories.**`) and `BaseService` (`IdentityService.Services.Services`),
  `.AsSelf().AsImplementedInterfaces().WithScopedLifetime()`. New repositories there are registered automatically.
- `src/IdentityService.Infrastructure/DependencyInjectionExtension.cs` `InfrastructureRegisterServices`:
  `AddDbContextPool<ApplicationDBContext>` on `ConnectionStrings:IdentityConnection`, initialiser, explicit repos
  (`IPanelAccessControlRepository`, ActiveToken, ...), `ICacheManager`, `ICookieManager`, Minio options.
- `src/IdentityService.Application/DependencyInjection.cs` `AddApplicationService`: MediatR scans Application
  (handlers need no registration), login/OTP/KYC factories, `IJwtService`, brute-force detection (Redis).
- `Admin.Api/Program.cs` order: OmidBank base/Tosan/OmidTech config -> `AddMemoryCache` ->
  `IPanelAccessProvider`=`Admin.Api.Authorization.PanelAccessProvider` -> Redis -> rate limiting -> options ->
  Infrastructure + Application -> `IJwtService`=`JwtService` (last registration wins) -> AutoMapper, CORS, explicit
  services, `IAdminHandlerUtility` -> `DependencyContainer.RegisterServices` -> Mongo, versioning, Swagger v2 ->
  middleware -> `InitialiseDatabaseAsync()`.
- Gotcha: do not add more duplicate registrations in Program.cs for repos that Scrutor already registers.

## Request flow (copy this style)
- Request: `sealed record XQuery(...) : BaseQuery<BaseMessageResponse<T>>` / `BaseCommand<...>` (`OmidBank.Common.Base.MediatR`).
- Handler: `sealed class XHandler : IBaseHandler<XQuery, BaseMessageResponse<T>>`, in `src/IdentityService.Application/Handler/**`;
  return `MessageResponse.GenerateMessageResponse<T>(EResponseStatusCode.DoneSuccessfully, data)`.
- Controller: inherits `Admin.Api/Base/BaseIdentityApplicationApi.cs` (or `BaseAdminApi.cs`),
  `return BaseResult(await _mediator.Send(query, ct));`.
- Example: `Admin.Api/Controllers/V2/UserManagement/UserManagementController.cs`
  -> `src/IdentityService.Application/Handler/Admin/UserManagementPanel/AccessHandlers.cs`
  -> `src/IdentityService.Domain/Services/UserManagementPanel/IPanelAccessControlRepository.cs`
  -> `src/IdentityService.Infrastructure/Repositories/UserManagementPanel/PanelAccessControlRepository.cs`.
- Panel endpoints: `[RequirePermission("admin.x.read")]` (token from the cookie or Bearer; session-only: `[RequirePermission]`); access changes also
  `[LogoutAffectedPanelUsers(PanelAccessTarget.User|Role|Menu)]` (`Admin.Api/Authorization/`).

## Domain and data
- Entities: `src/IdentityService.Domain/Entity/` (flat `*Entity.cs`, mostly anemic `public partial class`, `bool IsActive`,
  `CreationTime`; some `BaseEntity<int>`). Feature folders hold entity + repo interface.
- Repository interfaces: `src/IdentityService.Domain/IRepositories/I<Name>Repository.cs` and `Domain/Services/**`;
  extend `IBaseGenericRepository<TEntity,TKey>`.
- DbContext: `src/IdentityService.Infrastructure/DBContext/ApplicationDBContext.cs` (namespace `IdentityService.Infrastructure.Contexts`),
  `ApplyConfigurationsFromAssembly`; add a `DbSet` for a new entity.
- Configurations: `src/IdentityService.Infrastructure/Configuration/**/<Entity>Configuration.cs` (`IEntityTypeConfiguration<T>`), applied automatically.
- Unit of work: `src/IdentityService.Infrastructure/Repositories/Transactions/EfUnitOfWork.cs`.
- Panel access SQL: `Database/01_panel_access.sql` -> `02_panel_access_seed.sql` -> `03_panel_access_tests.sql`.

## Config keys (names only, never commit values)
`ConnectionStrings:IdentityConnection`, `RedisSetting:*`, `JwtSettings:*`, `JwtTokenEncryptorKey`,
`MongoIdentityServiceSettings:*`, `InternalApi:Key` (not in appsettings: set it, or Resolve stays closed),
`Captcha:DevBypass` (Development only), `Minio`, `TosanSetting`, `OmidTechAuthService`.

## What OmidBank.Common provides
`Enums`/`MessageResponse`, `Base.MediatR`, `Base.Model`, `Controller.V2` (`BaseApplicationApi`, `BaseResult`), `Repository`
(`BaseGenericRepository`), `Cache` (Redis), `Cookie`, `JwtHelper`, `Cryptography`, `Handler.Admin`, `Helper.*`,
`Middleware`, `Mongo`, third-party clients. Without the package nothing in Identity builds.
