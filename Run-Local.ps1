<#
  Run-Local.ps1 - clone (or update) branch v2, create the Facility test database, insert fake data,
  run all tests, start Admin.Api + Facility Admin.Api + frontend, and smoke-test them.

  Usage (PowerShell, from any folder):
    powershell -ExecutionPolicy Bypass -File .\Run-Local.ps1 -SqlPort 1433 -SqlUser sa -IdentityDb "IdentityDb_Dev"

  Parameters (all optional except what your machine needs):
    -Root               where the repo is cloned            (default D:\Projects\adminPanel-v2, or ~\Projects\adminPanel-v2 without D:)
    -SqlServer          SQL Server host or instance          (default localhost; named instance: .\SQLEXPRESS)
    -SqlPort            TCP port, e.g. 1433 for SQL Server in Docker (kept separate: a comma breaks powershell -File)
    -DockerSql          start (or create) a SQL Server 2022 container on -SqlPort (default 1433) when SQL Server is
                        not reachable; uses -SqlUser sa and -SqlPassword (default Dev@Pass2026). Needs Docker Desktop.
    -SqlUser/-SqlPassword  SQL login (e.g. sa). Empty user = Windows authentication. Missing password is asked for.
                        The password is not saved anywhere.
    -FacilityDb         Facility test database (created)     (default FacilityPanel_Test)
    -IdentityDb         your DEV Identity database; empty = skip Identity SQL (test users)
    -TemplateUser       existing panel user whose password the *.test users get (default admin)
                        Identity SQL = identityservice\Database 01 (5 new columns), 02 (keys, roles, matrix,
                        test users), 03 (PASS/FAIL checks). Re-runnable, only adds. Use on a DEV copy only.
    -IdentityProject    your real identityservice folder (its Admin.Api appsettings are copied, because
                        the ones in the repo have masked secrets) (default <Projects>\Identity\identityservice)
    -InternalKey        shared key between Admin.Api and Facility (default dev-internal-key-change-me)
    -CaptchaBypass      Captcha:DevBypass value for Admin.Api in Development, used by scripts\Test-PanelAccess.ps1
                        (default dev-captcha)
    -SkipTests / -SkipRun

  Output: <Root>\local-run\  (logs, test results, summary.txt). Stop everything: .\local-run\stop.ps1
#>
param(
  [string]$Root = '',
  [string]$SqlServer = 'localhost',
  [int]$SqlPort = 0,
  [string]$SqlUser = '',
  [string]$SqlPassword = '',
  [string]$FacilityDb = 'FacilityPanel_Test',
  [string]$IdentityDb = '',
  [string]$TemplateUser = 'admin',
  [switch]$DockerSql,
  [string]$DockerSqlName = 'adminpanel-sql',
  [string]$IdentityProject = '',
  [string]$InternalKey = 'dev-internal-key-change-me',
  [string]$CaptchaBypass = 'dev-captcha',
  [switch]$SkipTests,
  [switch]$SkipRun
)
$ErrorActionPreference = 'Stop'
if ($DockerSql) {
  if (-not $SqlUser) { $SqlUser = 'sa' }
  if (-not $SqlPassword) { $SqlPassword = 'Dev@Pass2026' }
  if ($SqlPort -le 0) { $SqlPort = 1433 }
  # Docker Desktop on Windows: "localhost" may resolve to ::1 and the IPv6 port forward hangs (TCP wait timeout)
  if ($SqlServer -eq 'localhost') { $SqlServer = '127.0.0.1' }
}
if ($SqlServer -match '^(.+?)[,:](\d+)$') { $SqlServer = $Matches[1]; $SqlPort = [int]$Matches[2] }
if ($SqlPort -gt 0) { $SqlServer = "tcp:$SqlServer,$SqlPort" }
if ($SqlUser -and -not $SqlPassword) {
  $secure = Read-Host "Password for SQL login '$SqlUser'" -AsSecureString
  $SqlPassword = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure))
}
# @(...) around the whole if: an if statement unrolls a one-item array, and splatting the string '-E' breaks sqlcmd
$sqlAuth = @(if ($SqlUser) { '-U', $SqlUser, '-P', $SqlPassword } else { '-E' })
$connAuth = if ($SqlUser) { "User Id=$SqlUser;Password=$SqlPassword" } else { 'Trusted_Connection=True' }
Write-Host "SQL Server: $SqlServer   auth: $(if ($SqlUser) { "SQL login '$SqlUser'" } else { 'Windows' })   Facility DB: $FacilityDb   Identity DB: $(if ($IdentityDb) { $IdentityDb } else { '(skipped)' })"
# D:\Projects when the machine has a D: drive, otherwise the user's own Projects folder
$projects = if (Test-Path 'D:\') { 'D:\Projects' } else { Join-Path $HOME 'Projects' }
if (-not $Root) { $Root = Join-Path $projects 'adminPanel-v2' }
if (-not $IdentityProject) { $IdentityProject = Join-Path $projects 'Identity\identityservice' }
$results = [System.Collections.Generic.List[string]]::new()
function Step($m) { Write-Host "`n=== $m ===" -ForegroundColor Cyan }
function Ok($m)   { Write-Host "  OK   $m" -ForegroundColor Green;  $results.Add("OK    $m") }
function Bad($m)  { Write-Host "  FAIL $m" -ForegroundColor Red;    $results.Add("FAIL  $m") }
# Windows PowerShell 5.1 turns stderr of a redirected native command into a terminating error when
# ErrorActionPreference is Stop. Native tools (sqlcmd, dotnet, npm) write normal messages to stderr,
# so they always run through this helper; their exit code is checked instead.
function Native([scriptblock]$Command) {
  $previous = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
  try { & $Command } finally { $ErrorActionPreference = $previous }
}
function Info($m) { Write-Host "  ..   $m";                          $results.Add("INFO  $m") }

# ---------------------------------------------------------------- prerequisites
Step 'Prerequisites'
foreach ($t in 'git', 'dotnet', 'node', 'npm', 'sqlcmd') {
  if (Get-Command $t -ErrorAction SilentlyContinue) { Ok "$t found" } else { Bad "$t not found in PATH"; throw "Install $t first." }
}

# ---------------------------------------------------------------- clone / update
Step 'Repository'
if (Test-Path "$Root\.git") {
  Native { git -C $Root fetch origin v2; git -C $Root checkout v2; git -C $Root pull --ff-only origin v2 }
  Ok "updated $Root"
} else {
  New-Item -ItemType Directory -Force (Split-Path $Root -Parent) | Out-Null
  Native { git clone -b v2 https://github.com/AhmadrezaHamidi/adminPanel.git $Root }
  if ($LASTEXITCODE -ne 0) { throw "git clone into $Root failed (folder or repo access)." }
  Ok "cloned into $Root"
}
$out = Join-Path $Root 'local-run'; New-Item -ItemType Directory -Force $out | Out-Null
$results.Add("commit $(git -C $Root rev-parse --short HEAD)")

function Sql([string]$db, [string]$file, [string]$label) {
  $log = Join-Path $out ("sql-" + [IO.Path]::GetFileNameWithoutExtension($file) + '.log')
  Native { & sqlcmd -S $SqlServer @sqlAuth -d $db -b -I -f 65001 -i $file -o $log }
  if ($LASTEXITCODE -eq 0) { Ok "$label" } else { Bad "$label (see $log)"; throw "SQL failed: $file" }
}
function SqlScalar([string]$db, [string]$q) {
  $v = Native { & sqlcmd -S $SqlServer @sqlAuth -d $db -b -h -1 -W -Q "SET NOCOUNT ON; $q" }
  return ($v | Where-Object { $_ -and $_.Trim() } | Select-Object -First 1).Trim()
}

# ---------------------------------------------------------------- SQL Server in Docker (optional)
$script:LastSqlError = ''
function SqlReachable {
  $text = Native { & sqlcmd -S $SqlServer @sqlAuth -b -l 5 -Q "SELECT 1" 2>&1 } | Out-String
  $ok = ($LASTEXITCODE -eq 0)
  # keep only the meaningful part of the ODBC message, e.g. "Login failed for user 'sa'."
  $script:LastSqlError = (($text -split "`r?`n") | Where-Object { $_ -match 'Error|failed|refused' } | ForEach-Object { ($_ -replace '^.*Microsoft ODBC Driver \d+ for SQL Server\s*:\s*', '').Trim() } | Select-Object -First 2) -join ' | '
  return $ok
}
if ($DockerSql -and -not (SqlReachable)) {
  Step "SQL Server container '$DockerSqlName'"
  if (-not (Get-Command docker -ErrorAction SilentlyContinue)) { Bad 'docker not found'; throw 'Install/start Docker Desktop or drop -DockerSql.' }
  Native { docker info *> $null }
  if ($LASTEXITCODE -ne 0) {
    $desktop = @("$env:ProgramFiles\Docker\Docker\Docker Desktop.exe", "$env:LOCALAPPDATA\Docker\Docker Desktop.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $desktop) { Bad 'Docker Desktop is not running and was not found'; throw 'Start Docker Desktop, then run again.' }
    Info 'starting Docker Desktop (first start can take 1-2 minutes)'
    Start-Process $desktop
    $deadline = (Get-Date).AddSeconds(240)
    do {
      if ((Get-Date) -gt $deadline) { Bad 'Docker engine did not start in 240 s'; throw 'Open Docker Desktop, wait until it says "Engine running", then run again.' }
      Start-Sleep 5; Native { docker info *> $null }
    } while ($LASTEXITCODE -ne 0)
    Ok 'Docker engine running'
  }
  $exists = Native { docker ps -a --filter "name=^$DockerSqlName$" --format '{{.Names}}' }
  if ($exists) { Native { docker start $DockerSqlName | Out-Null }; Info "started existing container $DockerSqlName" }
  else {
    Native { docker run -d --name $DockerSqlName -e 'ACCEPT_EULA=Y' -e "MSSQL_SA_PASSWORD=$SqlPassword" -p "$($SqlPort):1433" mcr.microsoft.com/mssql/server:2022-latest | Out-Null }
    if ($LASTEXITCODE -ne 0) { Bad 'docker run failed'; throw 'Is Docker Desktop running? Is the port free?' }
    Info "created container $DockerSqlName (sa password: the -SqlPassword value)"
  }
  # SQL Server inside the container is ready when its log says so; then a failing login is a real error, not "still starting"
  function ContainerReady { (Native { docker logs $DockerSqlName 2>&1 } | Out-String) -match 'Recovery is complete' }
  function LoginInsideContainer {
    foreach ($tool in '/opt/mssql-tools18/bin/sqlcmd', '/opt/mssql-tools/bin/sqlcmd') {
      Native { docker exec $DockerSqlName $tool -S localhost -U $SqlUser -P $SqlPassword -C -l 5 -Q 'SELECT 1' *> $null }
      if ($LASTEXITCODE -eq 0) { return $true }
    }
    return $false
  }
  $deadline = (Get-Date).AddSeconds(300)
  $shown = $false
  while (-not (SqlReachable)) {
    $running = Native { docker inspect -f '{{.State.Running}}' $DockerSqlName }
    if ($running -ne 'true') {
      Native { docker logs --tail 200 $DockerSqlName *> (Join-Path $out 'sql-container.log') }
      Bad "SQL Server container stopped (log: local-run\sql-container.log)"
      throw 'The container exited. Check local-run\sql-container.log (often: password too weak, or not enough memory).'
    }
    if (ContainerReady) {
      if (-not $shown) {
        Info 'SQL Server in the container is ready; checking the login'; $shown = $true
        $soon = (Get-Date).AddSeconds(30); if ($soon -lt $deadline) { $deadline = $soon }
      }
      if ($script:LastSqlError -match 'Login failed') {
        Bad "login refused: $($script:LastSqlError)"
        throw "The sa password of container '$DockerSqlName' is not '$SqlPassword'. Pass the right one with -SqlPassword, or recreate it: docker rm -f $DockerSqlName"
      }
      if ((Get-Date) -gt $deadline) {
        $inside = LoginInsideContainer
        Bad "cannot connect from Windows: $($script:LastSqlError)"
        if ($inside) { throw "The login works inside the container but not from Windows on $SqlServer. Check that port $SqlPort is published (docker ps) and not used by another SQL Server; try -SqlServer 127.0.0.1." }
        throw "The login also fails inside the container: the sa password is not '$SqlPassword'. Use -SqlPassword or recreate: docker rm -f $DockerSqlName"
      }
    } elseif ((Get-Date) -gt $deadline) {
      Bad 'SQL Server in the container did not finish starting in 300 s'
      throw "Check: docker logs $DockerSqlName"
    }
    Start-Sleep 5
  }
  Ok "SQL Server ready on $SqlServer"
}

# ---------------------------------------------------------------- Facility database + fake data
Step "Facility database [$FacilityDb] on $SqlServer"
Native { & sqlcmd -S $SqlServer @sqlAuth -b -l 15 -Q "IF DB_ID(N'$FacilityDb') IS NULL CREATE DATABASE [$FacilityDb]" }
if ($LASTEXITCODE -ne 0) {
  Bad "cannot reach SQL Server '$SqlServer'"
  throw "SQL Server not reachable. Add -DockerSql to start one in Docker, or point -SqlServer/-SqlPort at a running instance."
}
Ok 'database ready'
Sql $FacilityDb "$Root\facilitymanagement\Database\facility_panel_migrations.sql" 'tables + Negin Misagh scheme (migrations)'
Sql $FacilityDb "$Root\facilitymanagement\Database\02_test_data.sql" 'fake data: 3 companies, 14 personnel, 8 loan requests'
Sql $FacilityDb "$Root\facilitymanagement\Database\03_more_test_data.sql" 'more fake data: 7 companies in 4 branches, 44 personnel, 33 loan requests, change log'
$alfa  = SqlScalar $FacilityDb "SELECT Id FROM panel.Companies WHERE NationalId='10101010101' AND DeletedAt IS NULL"
$gamma = SqlScalar $FacilityDb "SELECT Id FROM panel.Companies WHERE NationalId='30303030303' AND DeletedAt IS NULL"
$delta = SqlScalar $FacilityDb "SELECT Id FROM panel.Companies WHERE NationalId='40404040404' AND DeletedAt IS NULL"
$zeta  = SqlScalar $FacilityDb "SELECT Id FROM panel.Companies WHERE NationalId='60606060606' AND DeletedAt IS NULL"
$loans = SqlScalar $FacilityDb "SELECT COUNT(*) FROM panel.LoanRequests"
Ok "company ids: Alfa=$alfa Gamma=$gamma Delta=$delta Zeta=$zeta, loan requests=$loans"

# ---------------------------------------------------------------- Identity: schema (optional) + test users
if ($IdentityDb) {
  Step "Identity database [$IdentityDb]"
  $db = "$Root\identityservice\Database"
  Sql $IdentityDb "$db\01_panel_access.sql" 'Identity 01: PanelUser.UserCode/BranchCode/BranchName/CompanyId + Role.AllowedScopeType'
  Sql $IdentityDb "$db\02_panel_access_seed.sql" 'Identity 02: 37 keys, 5 roles, matrix'
  Sql $IdentityDb "$db\05_vw_PanelUserAccess.sql" 'Identity 05: view dbo.vw_PanelUserAccess'
  foreach ($name in '02b_panel_access_test_users', '02c_panel_access_more_test_users') {
    $seed = Join-Path $out "$name.local.sql"
    $text = [IO.File]::ReadAllText("$db\$name.sql", [Text.Encoding]::UTF8)
    $text = $text -replace "(@TemplateUserName NVARCHAR\(100\) = N')[^']*'", "`${1}$TemplateUser'"
    $text = $text -replace "(@AlfaCompanyId\s+VARCHAR\(50\) = ')[^']*'", "`${1}$alfa'"
    $text = $text -replace "(@GammaCompanyId\s+VARCHAR\(50\) = ')[^']*'", "`${1}$gamma'"
    $text = $text -replace "(@DeltaCompanyId\s+VARCHAR\(50\) = ')[^']*'", "`${1}$delta'"
    $text = $text -replace "(@ZetaCompanyId\s+VARCHAR\(50\) = ')[^']*'", "`${1}$zeta'"
    [IO.File]::WriteAllText($seed, $text, [Text.UTF8Encoding]::new($true))
    Sql $IdentityDb $seed "Identity $($name.Substring(0, 3)): *.test users (password = $TemplateUser's; Alfa=$alfa Gamma=$gamma Delta=$delta Zeta=$zeta)"
  }
  Sql $IdentityDb "$db\03_panel_access_tests.sql" 'Identity 03: access checks'
  $check = Join-Path $out 'sql-03_panel_access_tests.log'
  $fails = @(Select-String -Path $check -Pattern 'FAIL').Count
  $passes = @(Select-String -Path $check -Pattern 'PASS').Count
  if ($fails) { Bad "Identity SQL checks: $passes PASS, $fails FAIL (see $check)" } else { Ok "Identity SQL checks: $passes PASS" }
} else { Info 'Identity SQL skipped (pass -IdentityDb to add the columns and the *.test users)' }

# ---------------------------------------------------------------- tests
if (-not $SkipTests) {
  Step 'Tests'
  function DotnetTest([string]$path, [string]$label) {
    $name = ($label -replace '\W', '-')
    Native { dotnet test $path --logger "trx;LogFileName=$name.trx" --results-directory $out *> (Join-Path $out "$name.log") }
    $code = $LASTEXITCODE
    $summary = Select-String -Path (Join-Path $out "$name.log") -Pattern '(Passed!|Failed!).*' | Select-Object -Last 1
    $line = if ($summary) { $summary.Line.Trim() } else { '' }
    if ($code -eq 0) { Ok "$label  $line" } else { Bad "$label  $line  (see local-run\$name.log)" }
  }
  DotnetTest "$Root\facilitymanagement\FacilityManagement.sln" 'Facility backend tests'
  Push-Location "$Root\frontend"
  Native { npm ci *> (Join-Path $out 'npm-ci.log') }
  Native { npx vitest run *> (Join-Path $out 'frontend-tests.log') }
  $code = $LASTEXITCODE
  $fe = Select-String -Path (Join-Path $out 'frontend-tests.log') -Pattern 'Tests\s+.*' | Select-Object -Last 1
  $line = if ($fe) { $fe.Line.Trim() } else { '' }
  if ($code -eq 0) { Ok "Frontend tests  $line" } else { Bad "Frontend tests  $line  (see local-run\frontend-tests.log)" }
  Pop-Location
}

# ---------------------------------------------------------------- run services
if (-not $SkipRun) {
  Step 'Start services'
  $adminSettings = Join-Path $IdentityProject 'Admin.Api\appsettings.Development.json'
  $adminProject = "$Root\identityservice\Admin.Api"
  if (Test-Path $adminSettings) {
    Copy-Item $adminSettings "$adminProject\appsettings.Development.json" -Force
    Ok "Admin.Api settings copied from $IdentityProject (repo copy has masked secrets)"
  } else { Info "no $adminSettings - Admin.Api uses the repo settings (masked secrets; Redis/SQL may fail)" }

  $env:ASPNETCORE_ENVIRONMENT = 'Development'
  $env:InternalApi__Key = $InternalKey
  $env:Captcha__DevBypass = $CaptchaBypass
  $env:FacilityPanel__Provider = 'SqlServer'
  $env:FacilityPanel__SeedSampleData = 'false'       # data already inserted by 02_test_data.sql
  $env:ConnectionStrings__FacilityPanel = "Server=$($SqlServer -replace '^tcp:', 'tcp:');Database=$FacilityDb;$connAuth;TrustServerCertificate=True"
  $env:Identity__BaseUrl = 'http://localhost:5005'

  $procs = @()
  $procs += Start-Process dotnet -ArgumentList "run --project `"$adminProject`" --urls http://localhost:5005" -PassThru -WindowStyle Minimized `
            -RedirectStandardOutput "$out\admin-api.log" -RedirectStandardError "$out\admin-api.err.log"
  $procs += Start-Process dotnet -ArgumentList "run --project `"$Root\facilitymanagement\Admin.Api`" --urls http://localhost:55454" -PassThru -WindowStyle Minimized `
            -RedirectStandardOutput "$out\facility-api.log" -RedirectStandardError "$out\facility-api.err.log"
  $procs += Start-Process npm.cmd -ArgumentList 'run dev:real' -WorkingDirectory "$Root\frontend" -PassThru -WindowStyle Minimized `
            -RedirectStandardOutput "$out\frontend.log" -RedirectStandardError "$out\frontend.err.log"
  "Get-Process -Id $(($procs.Id) -join ',') -ErrorAction SilentlyContinue | Stop-Process -Force; Get-Process dotnet,node -ErrorAction SilentlyContinue | Where-Object { `$_.StartTime -gt (Get-Date '$((Get-Date).ToString('s'))') } | Stop-Process -Force" |
    Set-Content "$out\stop.ps1"

  function WaitUp([string]$url, [string]$label, [int]$seconds = 180) {
    $deadline = (Get-Date).AddSeconds($seconds)
    while ((Get-Date) -lt $deadline) {
      try { $r = Invoke-WebRequest $url -UseBasicParsing -TimeoutSec 5; Ok "$label up ($url -> $($r.StatusCode))"; return $true }
      catch { if ($_.Exception.Response) { Ok "$label up ($url -> $([int]$_.Exception.Response.StatusCode))"; return $true } }
      Start-Sleep 3
    }
    Bad "$label did not start in $seconds s (see local-run logs)"; return $false
  }
  $adminUp = WaitUp 'http://localhost:5005/swagger/index.html' 'Admin.Api' 300
  $facUp   = WaitUp 'http://localhost:55454/swagger/index.html' 'Facility Admin.Api'
  $feUp    = WaitUp 'http://localhost:5173' 'Frontend'

  Step 'Smoke tests'
  function Status([scriptblock]$call) { try { & $call | Out-Null; return 200 } catch { if ($_.Exception.Response) { return [int]$_.Exception.Response.StatusCode } else { return -1 } } }
  if ($facUp) {
    $s = Status { Invoke-WebRequest 'http://localhost:55454/Companies' -UseBasicParsing }
    if ($s -eq 401) { Ok 'Facility without token -> 401 (permission filter active)' } else { Bad "Facility without token -> $s (expected 401)" }
  }
  if ($adminUp) {
    $s = Status { Invoke-WebRequest 'http://localhost:5005/Authentication/Generate' -UseBasicParsing }
    if ($s -eq 200) { Ok 'Admin.Api captcha -> 200' } else { Bad "Admin.Api captcha -> $s" }
    $body = '{"token":"not-a-real-token"}'
    $s = Status { Invoke-WebRequest 'http://localhost:5005/Internal/Authorization/Resolve' -Method Post -Body $body -ContentType 'application/json' -Headers @{ 'X-Api-Key' = 'wrong-key' } -UseBasicParsing }
    if ($s -eq 401 -or $s -eq 403) { Ok "Internal Resolve with wrong key -> $s (rejected)" } else { Bad "Internal Resolve with wrong key -> $s (expected 401/403)" }
    $s = Status { Invoke-WebRequest 'http://localhost:5005/Internal/Authorization/Resolve' -Method Post -Body $body -ContentType 'application/json' -Headers @{ 'X-Api-Key' = $InternalKey } -UseBasicParsing }
    if ($s -ne 401 -and $s -ne 403 -and $s -gt 0) { Ok "Internal Resolve with shared key -> $s (key accepted)" } else { Bad "Internal Resolve with shared key -> $s (InternalApi:Key not applied?)" }
  }
  if ($adminUp -and $facUp -and $IdentityDb) {
    # real login of every *.test user -> token -> Facility, checked against the access matrix
    $e2ePassword = Read-Host "password of '$TemplateUser' (= password of the *.test users) for the end-to-end test, empty = skip"
    if ($e2ePassword) {
      Native { pwsh -NoProfile -File "$Root\scripts\Test-PanelAccess.ps1" -Password $e2ePassword -CaptchaBypass $CaptchaBypass *> (Join-Path $out 'panel-access-e2e.log') }
      $line = (Get-Content (Join-Path $out 'panel-access-e2e.log') | Select-String '^Total' | Select-Object -Last 1).Line
      if ($LASTEXITCODE -eq 0) { Ok "end-to-end access test: $line" } else { Bad "end-to-end access test: $line (see scripts\out\panel-access-e2e.txt)" }
    } else { Info 'end-to-end test skipped; run scripts\Test-PanelAccess.ps1 -Password <pwd> -CaptchaBypass <value>' }
  }
  if ($feUp) { Start-Process 'http://localhost:5173' }
}

# ---------------------------------------------------------------- summary
$results.Add('')
$results.Add('Log in at http://localhost:5173 with admin.test / digital.test / branch.test / branch2.test / manager.test / hr.test / manager3.test / hr2.test')
$results.Add("Password of every *.test user = password of '$TemplateUser'.  Stop everything: $out\stop.ps1")
$results | Set-Content "$out\summary.txt" -Encoding UTF8
Step "Summary  ($out\summary.txt)"
$results | ForEach-Object { Write-Host $_ }
