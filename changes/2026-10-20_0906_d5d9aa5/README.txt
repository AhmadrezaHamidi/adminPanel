Commit d5d9aa5  2026-10-20 09:06
D1/D4 WIP: 03 scope checks, deploy_panel_access.sql with pre/post checks, Build-DeployScript.ps1

Changed (5):
  identityservice/Database/03_panel_access_tests.sql
  identityservice/Database/Build-DeployScript.ps1
  identityservice/Database/deploy-parts/postcheck.sql
  identityservice/Database/deploy-parts/precheck.sql
  identityservice/Database/deploy_panel_access.sql
Deleted (0):

Run Apply.cmd (double-click) or: powershell -ExecutionPolicy Bypass -File Apply.ps1 -IdentityRoot <path> -FacilityRoot <path>
