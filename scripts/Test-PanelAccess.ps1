<#
  Test-PanelAccess.ps1 - end-to-end: log in each test user on Identity, send the token to Facility,
  check the response against the access matrix of the business document.

  Users and data come from:
    identityservice/Database/02_panel_access_seed.sql   (roles, matrix)
    identityservice/Database/02b_panel_access_test_users.sql   (users *.test)
    facilitymanagement/Database/02_test_data.sql            (companies: 1 Alfa / branch 150002, 3 Gamma / branch 150003)

  Modes:
    -Login (default)  real login: Identity  POST Authentication/Login  (needs Captcha:DevBypass in Development,
                      see README) -> token -> Facility.
    -FakeTokens       token = "jwt-<PanelUserId>" (for the local harness that replaces JWT/Redis only).

  Usage:
    pwsh ./scripts/Test-PanelAccess.ps1 -IdentityUrl http://localhost:5005 -FacilityUrl http://localhost:55454 -Password <pwd> -CaptchaBypass <value>
    pwsh ./scripts/Test-PanelAccess.ps1 -FakeTokens -IdentityDb "<connection string>"   (local harness)
  Also (-Login mode): admin.test creates two panel users one after the other (UserManagement/PanelUsers, the case that
  used to fail on the second user), then each new user logs in and must see only its branch in Facility.
  Identity's Authentication and UserManagement controllers are API version 2: requests send header x-api-version: 2.
  Output: table + scripts/out/panel-access-e2e.txt / .json
#>
param(
  [string]$IdentityUrl = 'http://localhost:5005',
  [string]$FacilityUrl = 'http://localhost:55454',
  [string]$Password = '',
  [string]$CaptchaBypass = '',
  [switch]$FakeTokens,
  [hashtable]$UserIds = @{}
)
$ErrorActionPreference = 'Stop'
$v2 = @{ 'x-api-version' = '2' }   # Admin.Api: Authentication/UserManagement are [ApiVersion("2")], default is 1

function Get-Token([string]$user) {
  if ($FakeTokens) {
    if ($user -eq '(none)') { return $null }
    if ($user -like 'revoked:*') { return 'revoked-' + $UserIds[$user.Substring(8)] }
    return 'jwt-' + $UserIds[$user]
  }
  if ($user -eq '(none)') { return $null }
  if ($user -like 'revoked:*') { $t = Get-Token $user.Substring(8); Invoke-WebRequest "$IdentityUrl/Authentication/Logout" -Headers ($v2 + @{ Authorization = "Bearer $t" }) -SkipHttpErrorCheck | Out-Null; return $t }
  $body = @{ username = $user; password = $Password; captchaToken = [guid]::NewGuid(); captchaValue = $CaptchaBypass } | ConvertTo-Json
  $r = Invoke-RestMethod "$IdentityUrl/Authentication/Login" -Method Post -ContentType 'application/json' -Body $body -Headers $v2 -SkipHttpErrorCheck
  return $r.data.token
}

function Call([string]$user, [string]$method, [string]$path, $body) {
  $headers = @{}
  $t = Get-Token $user
  if ($t) { $headers.Authorization = "Bearer $t" }
  $args = @{ Uri = "$FacilityUrl$path"; Method = $method; Headers = $headers; SkipHttpErrorCheck = $true }
  if ($null -ne $body) { $args.Body = ($body | ConvertTo-Json -Depth 5); $args.ContentType = 'application/json' }
  $resp = Invoke-WebRequest @args
  $json = $null
  try { $json = $resp.Content | ConvertFrom-Json } catch { }
  return [pscustomobject]@{ Status = [int]$resp.StatusCode; Json = $json }
}

$preview = @{ planId = 1; mode = 1; amount = 50000000; items = @() }
# Story / user / call / expected status / extra check on the data
$cases = @(
  @{ S='US-A1';     U='admin.test';    M='GET';  P='/Companies?pageSize=100';             E=200; C={ param($j) "all companies: $($j.data.page.totalCount), branches $(@($j.data.page.items.branchCode | Sort-Object -Unique) -join ',')" } },
  @{ S='US-C1';     U='digital.test';  M='GET';  P='/Companies?pageSize=100';             E=200; C={ param($j) "all companies: $($j.data.page.totalCount), branches $(@($j.data.page.items.branchCode | Sort-Object -Unique) -join ',')" } },
  @{ S='US-B1';     U='branch.test';   M='GET';  P='/Companies?pageSize=100';             E=200; C={ param($j) $b = @($j.data.page.items.branchCode | Sort-Object -Unique) -join ','; if ($b -eq '150002') { "only branch 150002: $($j.data.page.totalCount) companies" } else { "FAIL branches=$b" } } },
  @{ S='US-B1';     U='branch2.test';  M='GET';  P='/Companies?pageSize=100';             E=200; C={ param($j) $b = @($j.data.page.items.branchCode | Sort-Object -Unique) -join ','; if ($b -eq '150003') { "only branch 150003: $($j.data.page.totalCount) companies" } else { "FAIL branches=$b" } } },
  @{ S='matrix';    U='manager.test';  M='GET';  P='/Companies';                          E=403 },
  @{ S='US-E1';     U='hr.test';       M='GET';  P='/Companies/1/Personnel?pageSize=100'; E=200; C={ param($j) "people=$($j.data.totalCount)" } },
  @{ S='criterion 4'; U='hr.test';     M='GET';  P='/Companies/3/Personnel';              E=404 },
  @{ S='US-D1';     U='manager.test';  M='GET';  P='/ManagerApprovals';                   E=200 },
  @{ S='personnel 5'; U='hr.test';     M='GET';  P='/ManagerApprovals';                   E=403 },
  @{ S='US-B7';     U='branch.test';   M='GET';  P='/CreditApprovals?pageSize=100';       E=200; C={ param($j) "requests=$($j.data.totalCount)" } },
  @{ S='process 3'; U='manager.test';  M='GET';  P='/CreditApprovals';                    E=403 },
  @{ S='US-A2';     U='admin.test';    M='GET';  P='/BasicInfo/1';                        E=200 },
  @{ S='US-A2';     U='digital.test';  M='PUT';  P='/BasicInfo/1';                        E=403; B=@{ rowVersion = '1' } },
  @{ S='US-C2';     U='digital.test';  M='PUT';  P='/Companies/1/Balances';               E=403; B=@{ rowVersion = '1'; months = @() } },
  @{ S='US-D7';     U='manager.test';  M='GET';  P='/Dashboard';                          E=200 },
  @{ S='personnel 5'; U='hr.test';     M='GET';  P='/Dashboard';                          E=403 },
  @{ S='US-B9';     U='branch.test';   M='GET';  P='/ChangeLogs';                         E=200 },
  @{ S='matrix';    U='hr.test';       M='GET';  P='/ChangeLogs';                         E=403 },
  @{ S='US-E5';     U='hr.test';       M='POST'; P='/Companies/1/LoanRequests/Preview';   E=200; B=$preview },
  @{ S='US-A3';     U='hr2.test';      M='POST'; P='/Companies/1/LoanRequests/Preview';   E=403; B=$preview },
  @{ S='security';  U='inactive.test'; M='GET';  P='/Companies';                          E=401 },
  @{ S='criterion 5'; U='noscope.test'; M='GET'; P='/Companies';                          E=401 },
  @{ S='criterion 6'; U='revoked:branch.test'; M='GET'; P='/Companies';                   E=401 },
  @{ S='security';  U='(none)';        M='GET';  P='/Companies';                          E=401 }
)

$rows = foreach ($c in $cases) {
  $r = Call $c.U $c.M $c.P $c.B
  $detail = if ($c.C -and $r.Json) { & $c.C $r.Json } else { $r.Json.message }
  $ok = $r.Status -eq $c.E -and -not "$detail".StartsWith('FAIL')
  [pscustomobject]@{ Result = $(if ($ok) { 'PASS' } else { 'FAIL' }); Story = $c.S; User = $c.U; Call = "$($c.M) $($c.P)"; Expected = $c.E; Got = $r.Status; Detail = "$detail" }
}
# ── create two panel users in a row (Person.MobileNumber / PanelUser.Email are unique: the 2nd used to fail) ──
function Identity([string]$token, [string]$method, [string]$path, $body) {
  $args = @{ Uri = "$IdentityUrl$path"; Method = $method; Headers = ($v2 + @{ Authorization = "Bearer $token" }); SkipHttpErrorCheck = $true }
  if ($null -ne $body) { $args.Body = ($body | ConvertTo-Json -Depth 5); $args.ContentType = 'application/json; charset=utf-8' }
  $resp = Invoke-WebRequest @args
  $json = $null
  try { $json = $resp.Content | ConvertFrom-Json } catch { }
  return [pscustomobject]@{ Status = [int]$resp.StatusCode; Json = $json }
}
if (-not $FakeTokens) {
  $adminToken = Get-Token 'admin.test'
  $roles = Identity $adminToken 'GET' '/UserManagement/Roles?page=1&pageSize=100'
  $branchRole = @($roles.Json.data.items | Where-Object { $_.title -eq 'branch_user' })[0]
  $stamp = Get-Date -Format 'HHmmss'
  foreach ($n in 1, 2) {
    $name = "e2e$stamp.$n"
    $pwd = "E2e$($stamp)pass$n"
    $create = Identity $adminToken 'POST' '/UserManagement/PanelUsers' @{
      userName = $name; password = $pwd; fullName = "کاربر آزمون $n"; userCode = "E$stamp$n"
      branchCode = '150002'; branchName = 'شعبه بازار تهران'; roleIds = @($branchRole.id) }
    $created = $create.Status -eq 200 -and $create.Json.isSuccess -and $create.Json.data -gt 0
    $rows = @($rows) + [pscustomobject]@{ Result = $(if ($created) { 'PASS' } else { 'FAIL' }); Story = 'R5 create user'; User = 'admin.test'
      Call = "POST /UserManagement/PanelUsers ($name)"; Expected = 200; Got = $create.Status; Detail = "id=$($create.Json.data) $($create.Json.message)" }
    if (-not $created) { continue }
    $login = Invoke-RestMethod "$IdentityUrl/Authentication/Login" -Method Post -ContentType 'application/json' -Headers $v2 -SkipHttpErrorCheck `
      -Body (@{ username = $name; password = $pwd; captchaToken = [guid]::NewGuid(); captchaValue = $CaptchaBypass } | ConvertTo-Json)
    $r = Invoke-WebRequest "$FacilityUrl/Companies?pageSize=100" -Headers @{ Authorization = "Bearer $($login.data.token)" } -SkipHttpErrorCheck
    $b = try { @(($r.Content | ConvertFrom-Json).data.page.items.branchCode | Sort-Object -Unique) -join ',' } catch { '' }
    $ok = [int]$r.StatusCode -eq 200 -and $b -eq '150002'
    $rows = @($rows) + [pscustomobject]@{ Result = $(if ($ok) { 'PASS' } else { 'FAIL' }); Story = 'R5 new user logs in'; User = $name
      Call = 'GET /Companies'; Expected = 200; Got = [int]$r.StatusCode; Detail = "branches=$b" }
  }
}

$out = Join-Path $PSScriptRoot 'out'
New-Item -ItemType Directory -Force $out | Out-Null
$rows | Format-Table -AutoSize | Out-String -Width 220 | Tee-Object (Join-Path $out 'panel-access-e2e.txt')
$rows | ConvertTo-Json | Set-Content (Join-Path $out 'panel-access-e2e.json') -Encoding UTF8
$failed = @($rows | Where-Object Result -eq 'FAIL').Count
"Total $($rows.Count), passed $($rows.Count - $failed), failed $failed"
exit $(if ($failed) { 1 } else { 0 })
