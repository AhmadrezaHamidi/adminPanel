Commit f495e73  2026-10-22 20:21
Identity: create/edit panel users from the panel (second user no longer fails); InternalApi:Key placeholder

Changed (6):
  identityservice/Admin.Api/Controllers/V2/UserManagement/UserManagementController.cs
  identityservice/Admin.Api/appsettings.json
  identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/PanelUserHandlers.cs
  identityservice/src/IdentityService.Application/Handler/Admin/UserManagementPanel/RoleGroupHandlers.cs
  identityservice/src/IdentityService.Domain/Services/UserManagementPanel/IPanelAccessControlRepository.cs
  identityservice/src/IdentityService.Infrastructure/Repositories/UserManagementPanel/PanelAccessControlRepository.cs
Deleted (0):

Run Apply.cmd (double-click) or: powershell -ExecutionPolicy Bypass -File Apply.ps1 -IdentityRoot <path> -FacilityRoot <path>
