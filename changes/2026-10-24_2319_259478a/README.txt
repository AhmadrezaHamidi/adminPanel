Commit 259478a  2026-10-24 23:19
Facility Domain: delete rule in CompanyRules, safer personnel restore, balances version only on change

Changed (4):
  facilitymanagement/src/FacilityManagement.Application/Handler/Companies/Commands/DeleteCompany/DeleteCompanyCommandHandler.cs
  facilitymanagement/src/FacilityManagement.Domain/Rules/Companies/CompanyRules.cs
  facilitymanagement/src/FacilityManagement.Domain/Rules/Employees/PersonnelRules.cs
  facilitymanagement/test/FacilityManagement.Tests/DomainRulesTests.cs
Deleted (0):

Run Apply.cmd (double-click) or: powershell -ExecutionPolicy Bypass -File Apply.ps1 -IdentityRoot <path> -FacilityRoot <path>
