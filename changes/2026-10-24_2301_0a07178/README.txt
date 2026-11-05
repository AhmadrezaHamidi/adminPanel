Commit 0a07178  2026-10-24 23:01
Move panel authorization to OmidBank.Common.Authorization; test permission messages

Changed (28):
  facilitymanagement/Admin.Api/Base/BaseFacilityAdminApi.cs
  facilitymanagement/Admin.Api/DevIdentity/DevIdentityEndpoints.cs
  facilitymanagement/Admin.Api/DevIdentity/DevIdentityProvider.cs
  facilitymanagement/Admin.Api/DevIdentity/DevUserCatalog.cs
  facilitymanagement/Admin.Api/GlobalUsing.cs
  facilitymanagement/src/FacilityManagement.Application/Authorization/FacilityCurrentUserAccessor.cs
  facilitymanagement/src/FacilityManagement.Application/Authorization/FacilityPanelUser.cs
  facilitymanagement/src/FacilityManagement.Application/GlobalUsing.cs
  facilitymanagement/src/FacilityManagement.Common/FacilityManagement.Common.csproj
  facilitymanagement/src/FacilityManagement.Domain/FacilityManagement.Domain.csproj
  facilitymanagement/src/FacilityManagement.IoC/ServiceCollectionExtensions.cs
  facilitymanagement/src/FacilityManagement.Services/FacilityManagement.Services.csproj
  facilitymanagement/src/FacilityManagement.Services/IServices/IIdentityAuthorizationService.cs
  facilitymanagement/test/FacilityManagement.Tests/Handlers/DevIdentityTests.cs
  facilitymanagement/test/FacilityManagement.Tests/Handlers/FacilityTestHost.cs
  facilitymanagement/test/FacilityManagement.Tests/Handlers/HttpPipelineTests.cs
  facilitymanagement/test/FacilityManagement.Tests/PanelPermissionsTests.cs
  facilitymanagement/test/FacilityManagement.Tests/RequirePermissionTests.cs
  identityservice/Admin.Api/Admin.Api.csproj
  identityservice/Admin.Api/Authorization/LogoutAffectedPanelUsersAttribute.cs
  identityservice/Admin.Api/Authorization/PanelAccessProvider.cs
  identityservice/Admin.Api/Controllers/InternalAuthorizationController.cs
  identityservice/Admin.Api/Controllers/PanelAccessController.cs
  identityservice/Admin.Api/Controllers/V2/Membership/AuthenticationApi.cs
  identityservice/Admin.Api/Controllers/V2/UserManagement/UserManagementController.cs
  identityservice/Admin.Api/Program.cs
  identityservice/IdentityService.sln
  identityservice/docs/ARCHITECTURE.md
Deleted (9):
  facilitymanagement/src/FacilityManagement.Common/Authorization/IPanelAccessProvider.cs
  facilitymanagement/src/FacilityManagement.Common/Authorization/PanelAccess.cs
  facilitymanagement/src/FacilityManagement.Common/Authorization/PanelAccessHttpContext.cs
  facilitymanagement/src/FacilityManagement.Common/Authorization/PanelScopeType.cs
  facilitymanagement/src/FacilityManagement.Common/Authorization/RequirePermissionAttribute.cs
  identityservice/src/IdentityService.Common/Authorization/IPanelAccessProvider.cs
  identityservice/src/IdentityService.Common/Authorization/PanelAccess.cs
  identityservice/src/IdentityService.Common/Authorization/RequirePermissionAttribute.cs
  identityservice/src/IdentityService.Common/IdentityService.Common.csproj

Run Apply.cmd (double-click) or: powershell -ExecutionPolicy Bypass -File Apply.ps1 -IdentityRoot <path> -FacilityRoot <path>
