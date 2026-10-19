# تغییرات Identity نسبت به Base

Base = export پروژه (commit ef14208). این پوشه فقط فایل‌های جدید و تغییرکردهٔ Identity را با همان ساختار پروژه دارد (`identityservice/...`).

## اعمال روی پروژه

1. روی `Apply.cmd` دوبار کلیک کنید (دوبار کلیک روی `.ps1` فقط Notepad را باز می‌کند).
2. مسیر پروژه را بدهید (پوشه‌ای که `IdentityService.sln` دارد، یا هر پوشه‌ای داخلش).
3. گزارش را ببینید و با `y` تأیید کنید. فایل‌ها **همان‌جا** جایگزین می‌شوند و از هر فایلی که عوض یا حذف می‌شود، اول در `backup-<زمان>` همین پوشه نسخهٔ پشتیبان گرفته می‌شود.

از خط فرمان: `Apply.cmd -Target "D:\Projects\Identity\identityservice"` (فقط گزارش) و با `-Apply` (اعمال).

برای دیتابیس migration لازم نیست (پروژه migration ندارد)؛ تغییرات دیتابیس با اسکریپت‌های SQL پوشهٔ `Database` است.
اگر خواستید `dotnet ef` اجرا کنید، DbContext در Infrastructure است: `dotnet ef ... --project src/IdentityService.Infrastructure --startup-project <پروژهٔ API>`.

بعد از اعمال: `dotnet build IdentityService.sln`، سپس روی دیتابیس توسعه به ترتیب `Database\01b`، `02`، `03`، `04`، `05` (فقط اضافه می‌کنند).

## تغییرکرده (13)

- `src/IdentityService.IoC/DependencyContainer.cs` — اسکن Scrutor نوع‌های تودرتو و recordها را ثبت نمی‌کند (رفع خطای `PanelSessionResolver+CacheEntry ... Unable to resolve service`)

- `Admin.Api/Controllers/V2/Membership/AuthenticationApi.cs`
- `Admin.Api/Controllers/V2/UserManagement/UserManagementController.cs`
- `Admin.Api/Program.cs`
- `IdentityService.sln`
- `src/IdentityService.Application/Handler/Admin/LoginHandler.cs`
- `src/IdentityService.Application/Handler/Admin/LogoutHandler.cs`
- `src/IdentityService.Domain/Entity/PanelMenuEntity.cs`
- `src/IdentityService.Domain/Entity/PanelUserEntity.cs`
- `src/IdentityService.Domain/Entity/RoleEntity.cs`
- `src/IdentityService.Domain/IRepositories/IPanelUserRepository.cs`
- `src/IdentityService.Infrastructure/Configuration/PanelUserEntityConfiguration.cs`
- `src/IdentityService.Infrastructure/IdentityService.Infrastructure.csproj`

## جدید (96)

- `Admin.Api/Attributes/InternalApiKeyAttribute.cs`
- `Admin.Api/Attributes/PermissionAuthorizationFilter.cs`
- `Admin.Api/Attributes/RequirePermissionAttribute.cs`
- `Admin.Api/Controllers/InternalAuthorizationController.cs`
- `Admin.Api/Controllers/LookupsController.cs`
- `Admin.Api/Controllers/PanelUserManagementController.cs`
- `Admin.Api/Swagger/AdminPanel-Flows.md`
- `Admin.Api/Swagger/HideIgnoredParametersFilter.cs`
- `CHANGES-AdminPanel.md`
- `CHANGES-Old-vs-New.md`
- `Database/01b_drop_legacy_indexes.sql`
- `Database/02_modifications.sql`
- `Database/03_new_tables.sql`
- `Database/04_seed_permissions.sql`
- `Database/05_seed_facility_permissions.sql`
- `Database/07_optional_prototype_roles.sql`
- `Database/08_test_users.sql`
- `Database/08b_more_test_data.sql`
- `Database/09_examples_access_queries.sql`
- `docs/User-Storage.html`
- `docs/User-Storage.pdf`
- `src/IdentityService.Application/Authorization/IPermissionProvider.cs`
- `src/IdentityService.Application/Authorization/PanelSessionResolver.cs`
- `src/IdentityService.Application/Authorization/PermissionProvider.cs`
- `src/IdentityService.Application/Common/AssignmentResolver.cs`
- `src/IdentityService.Application/Common/CommandGuards.cs`
- `src/IdentityService.Application/Common/Directories.cs`
- `src/IdentityService.Application/Common/GrantGuard.cs`
- `src/IdentityService.Application/Common/PanelMenuBuilder.cs`
- `src/IdentityService.Application/Common/PasswordHasher.cs`
- `src/IdentityService.Application/Common/RolePermissionsUpdater.cs`
- `src/IdentityService.Application/Common/SecurityAudit.cs`
- `src/IdentityService.Application/Common/UserManagementResult.cs`
- `src/IdentityService.Application/Contracts/Authentication/AuthenticationContracts.cs`
- `src/IdentityService.Application/Contracts/Authentication/InternalAuthorizationContracts.cs`
- `src/IdentityService.Application/Contracts/Authentication/MenuContracts.cs`
- `src/IdentityService.Application/Contracts/UserManagement/AuditAndLookupContracts.cs`
- `src/IdentityService.Application/Contracts/UserManagement/Common.cs`
- `src/IdentityService.Application/Contracts/UserManagement/IUserManagementReadRepository.cs`
- `src/IdentityService.Application/Contracts/UserManagement/PanelUserContracts.cs`
- `src/IdentityService.Application/Contracts/UserManagement/PermissionContracts.cs`
- `src/IdentityService.Application/Contracts/UserManagement/RoleContracts.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/ChangeOwnPassword/ChangeOwnPasswordCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/CreatePanelUser/CreatePanelUserCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/CreateRole/CreateRoleCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/ResetPanelUserPassword/ResetPanelUserPasswordCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/RevokePanelUserSessions/RevokePanelUserSessionsCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/SetPanelUserActive/SetPanelUserActiveCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/SetRoleActive/SetRoleActiveCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/UpdateAccessMatrix/UpdateAccessMatrixCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/UpdatePanelUser/UpdatePanelUserCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/UpdatePanelUserAssignments/UpdatePanelUserAssignmentsCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/UpdatePanelUserPermissions/UpdatePanelUserPermissionsCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/UpdatePermission/UpdatePermissionCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/UpdateRole/UpdateRoleCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Commands/UpdateRolePermissions/UpdateRolePermissionsCommandHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/GetAccessMatrix/GetAccessMatrixQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/GetBranchLookup/GetBranchLookupQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/GetCompanyLookup/GetCompanyLookupQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/GetMe/GetMeQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/GetPanelMenu/GetPanelMenuQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/GetPanelUser/GetPanelUserQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/GetPanelUserEffectivePermissions/GetPanelUserEffectivePermissionsQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/GetPermission/GetPermissionQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/GetPermissionTree/GetPermissionTreeQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/GetRole/GetRoleQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/GetRoleLookup/GetRoleLookupQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/ResolvePanelSession/ResolvePanelSessionQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/SearchPanelUsers/SearchPanelUsersQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/SearchPermissions/SearchPermissionsQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/SearchRoles/SearchRolesQueryHandler.cs`
- `src/IdentityService.Application/Handler/Admin/UserManagementPanel/CQS/Queries/SearchSecurityAudit/SearchSecurityAuditQueryHandler.cs`
- `src/IdentityService.Domain/Authorization/AccessScope.cs`
- `src/IdentityService.Domain/Authorization/AdminPermissionKeys.cs`
- `src/IdentityService.Domain/Authorization/EffectivePermissions.cs`
- `src/IdentityService.Domain/Authorization/IdentityDomainException.cs`
- `src/IdentityService.Domain/Entity/PanelMenuEntity.Behavior.cs`
- `src/IdentityService.Domain/Entity/PanelSecurityAuditLogEntity.cs`
- `src/IdentityService.Domain/Entity/PanelUserEntity.Behavior.cs`
- `src/IdentityService.Domain/Entity/PanelUserMenuEntity.cs`
- `src/IdentityService.Domain/Entity/RoleEntity.Behavior.cs`
- `src/IdentityService.Domain/IRepositories/IPanelRoleRepository.cs`
- `src/IdentityService.Domain/IRepositories/IPanelSecurityAuditRepository.cs`
- `src/IdentityService.Domain/IRepositories/IPermissionRepository.cs`
- `src/IdentityService.Infrastructure/AdminPanelServiceRegistration.cs`
- `src/IdentityService.Infrastructure/Configurations/AuthorizationEntityConfigurations.cs`
- `src/IdentityService.Infrastructure/Repositories/Directories.cs`
- `src/IdentityService.Infrastructure/Repositories/PanelRoleRepository.cs`
- `src/IdentityService.Infrastructure/Repositories/PanelUserRepository.cs`
- `src/IdentityService.Infrastructure/Repositories/PermissionRepository.cs`
- `src/IdentityService.Infrastructure/Repositories/UserManagementReadRepository.cs`
- `test/IdentityService.AdminPanel.Tests/ApplicationRuleTests.cs`
- `test/IdentityService.AdminPanel.Tests/IdentityService.AdminPanel.Tests.csproj`
- `test/IdentityService.AdminPanel.Tests/ScopeAndPermissionTests.cs`
- `test/IdentityService.AdminPanel.Tests/TestData.cs`
- `test/IdentityService.AdminPanel.Tests/UserAndRoleRuleTests.cs`

## حذف (فقط اگر نسخهٔ قبلی v2 را گذاشته‌اید؛ 8)

- `Database/01_deletions_data.sql`
- `Database/06_panel_user_branch.sql`
- `src/IdentityService.Domain/Authorization/FacilityPermissionKeys.cs`
- `src/IdentityService.Domain/Entity/OutboxMessageEntity.cs`
- `src/IdentityService.Domain/Entity/PanelUserPermissionEntity.cs`
- `src/IdentityService.Domain/Entity/PermissionEntity.cs`
- `src/IdentityService.Domain/Entity/RolePermissionEntity.cs`
- `src/IdentityService.Domain/Models/ActiveTokenChanges.md`
