Commit 7f6672a  2026-10-20 01:23
Identity SQL: 99 rollback script; test users split from 02 into 02b (02 = production seed); run order updated

Changed (4):
  identityservice/Database/02_panel_access_seed.sql
  identityservice/Database/02b_panel_access_test_users.sql
  identityservice/Database/03_panel_access_tests.sql
  identityservice/Database/99_panel_access_rollback.sql
Deleted (0):

Run Apply.cmd (double-click) or: powershell -ExecutionPolicy Bypass -File Apply.ps1 -IdentityRoot <path> -FacilityRoot <path>
