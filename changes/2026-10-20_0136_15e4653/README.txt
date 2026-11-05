Commit 15e4653  2026-10-20 01:36
Identity R1/R2: panel access and logout queries moved to IPanelAccessQueryRepository (Infrastructure, Scrutor-registered)

Changed (4):
  identityservice/Admin.Api/Authorization/LogoutAffectedPanelUsersAttribute.cs
  identityservice/Admin.Api/Authorization/PanelAccessProvider.cs
  identityservice/src/IdentityService.Domain/Services/UserManagementPanel/IPanelAccessQueryRepository.cs
  identityservice/src/IdentityService.Infrastructure/Repositories/UserManagementPanel/PanelAccessQueryRepository.cs
Deleted (0):

Run Apply.cmd (double-click) or: powershell -ExecutionPolicy Bypass -File Apply.ps1 -IdentityRoot <path> -FacilityRoot <path>
