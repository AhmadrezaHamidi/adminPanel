<#
  Run-FacilityDev.ps1 - brings the whole panel up on this machine, without the real Identity.

    SQL Server (Express)  database FacilityPanel_Dev: migrations (applied by Facility at startup) + test data (Seed-FacilityData.ps1)
    Facility Admin.Api    Development, Identity:Mock = true (login, JWT and Panel/Profile are served by Facility itself;
                          users and company numbers come from the panel data)
    Frontend              npm run dev:real style (vite --mode real), both API addresses point to Facility
    Test                  scripts/Test-FacilityMock.ps1 (every user logs in and calls Facility with Authorization: Bearer)

  Usage
    powershell -ExecutionPolicy Bypass -File .\scripts\Run-FacilityDev.ps1
    powershell -ExecutionPolicy Bypass -File .\scripts\Run-FacilityDev.ps1 -SqlServer 'localhost' -SqlUser sa -SqlPassword '<pwd>'
    powershell -ExecutionPolicy Bypass -File .\scripts\Run-FacilityDev.ps1 -SkipFrontend -SkipTests
    powershell -ExecutionPolicy Bypass -File .\scripts\Run-FacilityDev.ps1 -Stop

  Needs: dotnet 8, node, sqlcmd, a running SQL Server. Logs and process ids: scripts/out/
  The login page shows a "quick login" list; every password is the user name.
#>
param(
  [string]$SqlServer = '.\SQLEXPRESS',
  [string]$Database = 'FacilityPanel_Dev',
  [string]$SqlUser = '',
  [string]$SqlPassword = '',
  [int]$FacilityPort = 55454,
  [int]$FrontendPort = 5173,
  [switch]$SkipSeed,
  [switch]$SkipFrontend,
  [switch]$SkipTests,
  [switch]$Stop
)
$ErrorActionPreference = 'Stop'
$repo = Resolve-Path (Join-Path $PSScriptRoot '..')
$out = Join-Path $PSScriptRoot 'out'
New-Item -ItemType Directory -Force $out | Out-Null
$pidFile = Join-Path $out 'facility-dev.pids'

function Stop-Started {
  if (Test-Path $pidFile) {
    foreach ($line in Get-Content $pidFile) {
      $id = [int]($line -split '\s+')[0]
      $p = Get-Process -Id $id -ErrorAction SilentlyContinue
      if ($p) { Stop-Process -Id $id -Force -ErrorAction SilentlyContinue; Write-Host "stopped $line" }
    }
    Remove-Item $pidFile -Force
  }
  # dotnet run leaves the app as a child process
  Get-CimInstance Win32_Process -Filter "Name='Admin.Api.exe'" -ErrorAction SilentlyContinue |
    Where-Object { $_.ExecutablePath -like "$repo*" } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
}
if ($Stop) { Stop-Started; return }

function Get-FreePort([int]$start) {
  $port = $start
  while (Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue) { $port++ }
  return $port
}

Stop-Started
$FacilityPort = Get-FreePort $FacilityPort
$facilityUrl = "http://localhost:$FacilityPort"

# 1) Facility (Development: applies the migrations at startup; sample data comes from Seed-FacilityData.ps1)
$auth = if ($SqlUser) { "User Id=$SqlUser;Password=$SqlPassword" } else { 'Trusted_Connection=True' }
$env:ConnectionStrings__FacilityConnection = "Server=$SqlServer;Database=$Database;$auth;TrustServerCertificate=True"
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:FacilityPanel__SeedSampleData = 'false'
$env:Identity__Mock = 'true'
Write-Host "== building Facility"
dotnet build (Join-Path $repo 'facilitymanagement\Admin.Api\Admin.Api.csproj') --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Facility build failed. If it cannot restore OmidBank.Common, see tools\OmidBank.Common.Local\README.md.' }
Write-Host "== starting Facility on $facilityUrl (database $Database on $SqlServer)"
$facility = Start-Process dotnet -PassThru -WindowStyle Hidden -WorkingDirectory (Join-Path $repo 'facilitymanagement\Admin.Api') `
  -ArgumentList "run --no-build --project `"$(Join-Path $repo 'facilitymanagement\Admin.Api\Admin.Api.csproj')`" --urls $facilityUrl" `
  -RedirectStandardOutput (Join-Path $out 'facility.log') -RedirectStandardError (Join-Path $out 'facility.err')
"$($facility.Id) facility" | Set-Content $pidFile

$ready = $false
for ($i = 0; $i -lt 90 -and -not $ready; $i++) {
  Start-Sleep -Seconds 2
  try { $ready = (Invoke-WebRequest "$facilityUrl/DevIdentity/Users" -UseBasicParsing -TimeoutSec 30).StatusCode -eq 200 } catch { }
}
if (-not $ready) { throw "Facility did not start. See $out\facility.log and facility.err" }

# 2) data
if (-not $SkipSeed) {
  & (Join-Path $PSScriptRoot 'Seed-FacilityData.ps1') -SqlServer $SqlServer -Database $Database -SqlUser $SqlUser -SqlPassword $SqlPassword
  Start-Sleep -Seconds 6   # the user list is cached for 5 seconds
}

# 3) frontend
$frontendUrl = $null
if (-not $SkipFrontend) {
  $fe = Join-Path $repo 'frontend'
  if (-not (Test-Path (Join-Path $fe 'node_modules'))) { Write-Host '== npm ci'; Push-Location $fe; npm ci --no-audit --no-fund --loglevel=error; Pop-Location }
  $FrontendPort = Get-FreePort $FrontendPort
  $env:ADMIN_API_URL = $facilityUrl
  $env:FACILITY_API_URL = $facilityUrl
  $vite = Start-Process cmd -PassThru -WindowStyle Hidden -WorkingDirectory $fe -ArgumentList "/c npx vite --mode real --port $FrontendPort --strictPort" `
    -RedirectStandardOutput (Join-Path $out 'frontend.log') -RedirectStandardError (Join-Path $out 'frontend.err')
  "$($vite.Id) frontend" | Add-Content $pidFile
  $frontendUrl = "http://localhost:$FrontendPort"
  Start-Sleep -Seconds 8
}

# 4) tests
$exit = 0
if (-not $SkipTests) {
  & (Join-Path $PSScriptRoot 'Test-FacilityMock.ps1') -FacilityUrl $facilityUrl
  $exit = $LASTEXITCODE
}

Write-Host ''
Write-Host "Facility   $facilityUrl/swagger   (database $Database)"
if ($frontendUrl) { Write-Host "Frontend   $frontendUrl   (login page: use the quick login list, password = user name)" }
Write-Host "Users      $facilityUrl/DevIdentity/Users"
Write-Host "Stop       powershell -File .\scripts\Run-FacilityDev.ps1 -Stop"
exit $exit
