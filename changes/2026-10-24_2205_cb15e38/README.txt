Commit cb15e38  2026-10-24 22:05
Change package for 11bc077 (Identity)

Changed (7):
  identityservice/Admin.Api/Authorization/PanelAccessProvider.cs
  identityservice/Admin.Api/Controllers/PanelAccessController.cs
  identityservice/Admin.Api/Controllers/V2/CustomerManagement/CustomerManagementController.cs
  identityservice/Admin.Api/Controllers/V2/Membership/AuthenticationApi.cs
  identityservice/Admin.Api/Controllers/V2/UserManagement/UserManagementController.cs
  identityservice/docs/ARCHITECTURE.md
  identityservice/src/IdentityService.Common/Authorization/RequirePermissionAttribute.cs
Deleted (1):
  identityservice/Admin.Api/Presentation/AuthenticationUserAdminByCookieAttribute.cs

Run Apply.cmd (double-click) or: powershell -ExecutionPolicy Bypass -File Apply.ps1 -IdentityRoot <path> -FacilityRoot <path>
