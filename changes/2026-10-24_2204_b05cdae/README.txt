Commit b05cdae  2026-10-24 22:04
Facility backend: Bearer JWT only, SQL Server only, dev mock Identity, tests green

Changed (29):
  facilitymanagement/Admin.Api/DevIdentity/DevIdentityEndpoints.cs
  facilitymanagement/Admin.Api/DevIdentity/DevIdentityProvider.cs
  facilitymanagement/Admin.Api/DevIdentity/DevJwt.cs
  facilitymanagement/Admin.Api/DevIdentity/DevRoles.cs
  facilitymanagement/Admin.Api/DevIdentity/DevUserCatalog.cs
  facilitymanagement/Admin.Api/Program.cs
  facilitymanagement/Admin.Api/Swagger/FacilitySwaggerSetup.cs
  facilitymanagement/Admin.Api/appsettings.Development.json
  facilitymanagement/Admin.Api/appsettings.json
  facilitymanagement/Database/facility_panel_migrations.sql
  facilitymanagement/README.md
  facilitymanagement/docs/Facility-ER.html
  facilitymanagement/docs/Facility-ER.md
  facilitymanagement/src/FacilityManagement.Api/appsettings.Development.json
  facilitymanagement/src/FacilityManagement.Domain/Entity/Common/VersionedEntity.cs
  facilitymanagement/src/FacilityManagement.Infrastructure/DBContext/FacilityDBContextInitialiser.cs
  facilitymanagement/src/FacilityManagement.Infrastructure/DependencyInjectionExtension.cs
  facilitymanagement/src/FacilityManagement.Infrastructure/FacilityManagement.Infrastructure.csproj
  facilitymanagement/src/FacilityManagement.Infrastructure/Migrations/20261013044718_SeedNeginMisaghScheme.cs
  facilitymanagement/src/FacilityManagement.Infrastructure/Seed/FacilityPanelSeed.cs
  facilitymanagement/src/FacilityManagement.Services/Services/IdentityAuthorizationService.cs
  facilitymanagement/test/FacilityManagement.Tests/FacilityManagement.Tests.csproj
  facilitymanagement/test/FacilityManagement.Tests/FileRulesAndClientTests.cs
  facilitymanagement/test/FacilityManagement.Tests/Handlers/CompanyStoryTests.cs
  facilitymanagement/test/FacilityManagement.Tests/Handlers/DevIdentityTests.cs
  facilitymanagement/test/FacilityManagement.Tests/Handlers/FacilityTestHost.cs
  facilitymanagement/test/FacilityManagement.Tests/Handlers/HttpPipelineTests.cs
  facilitymanagement/test/FacilityManagement.Tests/Handlers/MinioStorageTests.cs
  facilitymanagement/test/FacilityManagement.Tests/Handlers/PanelAccessE2ETests.cs
Deleted (0):

Run Apply.cmd (double-click) or: powershell -ExecutionPolicy Bypass -File Apply.ps1 -IdentityRoot <path> -FacilityRoot <path>
