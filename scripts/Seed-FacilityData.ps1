<#
  Seed-FacilityData.ps1 - puts the test data into the Facility database (SQL Server).

  Runs, in this order (both are idempotent: they do nothing when their companies already exist):
    facilitymanagement/Database/02_test_data.sql        3 companies (Alfa, Beta, Gamma), 14 people, 8 loan requests, plans, balances, change log
    facilitymanagement/Database/03_more_test_data.sql   7 more companies in 4 branches, one in every state, people, loans, balances

  The tables must exist: start Facility once in Development (it applies the migrations at startup), or use Run-FacilityDev.ps1.

  Usage
    powershell -ExecutionPolicy Bypass -File .\scripts\Seed-FacilityData.ps1
    powershell -ExecutionPolicy Bypass -File .\scripts\Seed-FacilityData.ps1 -SqlServer 'localhost' -Database FacilityPanel_Dev -SqlUser sa -SqlPassword '<pwd>'
  Default login is Windows authentication. Needs sqlcmd.
#>
param(
  [string]$SqlServer = '.\SQLEXPRESS',
  [string]$Database = 'FacilityPanel_Dev',
  [string]$SqlUser = '',
  [string]$SqlPassword = ''
)
$ErrorActionPreference = 'Stop'
if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) { throw 'sqlcmd was not found. Install the SQL Server command line tools.' }
$dir = Join-Path $PSScriptRoot '..\facilitymanagement\Database'

function Invoke-Sqlcmd2([string[]]$extra) {
  $a = @('-S', $SqlServer, '-d', $Database, '-C', '-b', '-I', '-f', '65001') + $extra
  if ($SqlUser) { $a += @('-U', $SqlUser, '-P', $SqlPassword) } else { $a += '-E' }
  & sqlcmd @a
  if ($LASTEXITCODE -ne 0) { throw "sqlcmd failed (exit $LASTEXITCODE)" }
}

$has = Invoke-Sqlcmd2 @('-h', '-1', '-W', '-Q', "SET NOCOUNT ON; SELECT CASE WHEN OBJECT_ID(N'panel.Schemes') IS NULL THEN 0 ELSE 1 END")
if ("$has".Trim() -ne '1') { throw "Database $Database has no panel.Schemes table. Start Facility once so it applies the migrations, then run this script again." }

foreach ($file in '02_test_data.sql', '03_more_test_data.sql') {
  Write-Host "== $file"
  Invoke-Sqlcmd2 @('-i', (Join-Path $dir $file))
}

Write-Host '== counts'
Invoke-Sqlcmd2 @('-W', '-Q', "SET NOCOUNT ON; SELECT (SELECT COUNT(*) FROM panel.Companies) AS Companies, (SELECT COUNT(*) FROM panel.Personnel) AS Personnel, (SELECT COUNT(*) FROM panel.LoanRequests) AS LoanRequests, (SELECT COUNT(*) FROM panel.ChangeLogs) AS ChangeLogs")
Write-Host "Done. Users are built from these companies: GET /DevIdentity/Users"
