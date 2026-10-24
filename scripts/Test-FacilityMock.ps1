<#
  Test-FacilityMock.ps1 - tests Facility with the mock Identity (Identity:Mock = true, Development only).

  What it does
    1. reads every user from GET /DevIdentity/Users (users are built from the panel data: admin, digital, branch.<code>,
       manager.<companyId>, hr.<companyId> and the short names of the login page)
    2. logs each user in (POST /Authentication/Login, the JWT comes in the response body, no cookie)
    3. checks Panel/Profile (scope = company number or branch code of the panel data)
    4. calls Facility with "Authorization: Bearer <JWT>" and compares the status code with what the role must get
    5. checks the failure cases: no token, bad token, a cookie with a valid token (must be refused)

  Usage
    powershell -ExecutionPolicy Bypass -File .\scripts\Test-FacilityMock.ps1                     (Facility on http://localhost:55454)
    powershell -ExecutionPolicy Bypass -File .\scripts\Test-FacilityMock.ps1 -FacilityUrl http://localhost:55464

  Output: table + scripts/out/facility-mock.txt ; exit code 1 when a case fails. Windows PowerShell 5.1 and 7.
#>
param(
  [string]$FacilityUrl = 'http://localhost:55454',
  [string]$CaptchaValue = '1234'
)
$ErrorActionPreference = 'Stop'

function Send([string]$uri, [string]$method, $headers, $body) {
  $p = @{ Uri = $uri; Method = $method; Headers = $headers; UseBasicParsing = $true; TimeoutSec = 120 }
  if ($null -ne $body) { $p.Body = ($body | ConvertTo-Json -Depth 5); $p.ContentType = 'application/json' }
  try { $r = Invoke-WebRequest @p; $status = [int]$r.StatusCode; $text = $r.Content }
  catch {
    $resp = $_.Exception.Response
    if (-not $resp) { throw }
    $status = [int]$resp.StatusCode
    $text = ''
    try { $sr = New-Object System.IO.StreamReader($resp.GetResponseStream()); $text = $sr.ReadToEnd() } catch { }
  }
  $json = $null
  try { $json = $text | ConvertFrom-Json } catch { }
  return [pscustomobject]@{ Status = $status; Json = $json }
}

$rows = New-Object System.Collections.ArrayList
function Check([string]$user, [string]$call, $expected, $got, [string]$detail = '') {
  [void]$rows.Add([pscustomobject]@{ Result = $(if ("$expected" -eq "$got") { 'PASS' } else { 'FAIL' }); User = $user; Call = $call; Expected = $expected; Got = $got; Detail = $detail })
}

$list = Send "$FacilityUrl/DevIdentity/Users" 'GET' @{} $null
if ($list.Status -ne 200) { throw "GET /DevIdentity/Users returned $($list.Status). Is Facility running with Identity:Mock = true (Development)?" }
$users = @($list.Json.data)
$companyUsers = @($users | Where-Object { $_.userName -like 'manager.*' })
Write-Host "Users from the panel data: $($users.Count) ($($companyUsers.Count) companies)"

function Login([string]$name) {
  $r = Send "$FacilityUrl/Authentication/Login" 'POST' @{} @{ username = $name; password = $name; captchaToken = 'dev-captcha'; captchaValue = $CaptchaValue }
  if ($r.Status -ne 200) { return $null }
  return $r.Json.data.token
}
function GetAs([string]$token, [string]$path) {
  $h = @{ 'x-api-version' = '2' }
  if ($token) { $h.Authorization = "Bearer $token" }
  return Send "$FacilityUrl$path" 'GET' $h $null
}
function CompanyIdOf($u) { [long]$u.scopeId }

# a company of another branch for the "other company is not visible" checks
$otherOf = @{}
foreach ($u in $companyUsers) { $otherOf[$u.userName] = ($companyUsers | Where-Object { $_.branchCode -ne $u.branchCode } | Select-Object -First 1) }

foreach ($u in $users) {
  $name = $u.userName
  $token = Login $name
  if (-not $token) { Check $name 'login' 'token' 'login failed'; continue }
  Check $name 'login' 'token' 'token'

  $me = GetAs $token '/Panel/Profile'
  Check $name 'Panel/Profile scope' "$($u.scopeType):$($u.scopeId)" "$([string]$(if ($me.Json.data.scopeType -eq 0) {'Global'} elseif ($me.Json.data.scopeType -eq 1) {'Branch'} else {'Company'})):$($me.Json.data.scopeId)"

  $profile = GetAs $token '/Panel/Me'
  Check $name 'Panel/Me = Panel/Profile' $me.Json.data.userName $profile.Json.data.userName

  switch ($u.role) {
    'admin' {
      foreach ($p in '/Companies?pageSize=100', '/Dashboard', '/ManagerApprovals', '/CreditApprovals', '/ChangeLogs', '/BasicInfo/1') { Check $name "GET $p" 200 (GetAs $token $p).Status }
    }
    'digital' {
      foreach ($p in '/Companies?pageSize=100', '/Dashboard', '/ManagerApprovals', '/CreditApprovals') { Check $name "GET $p" 200 (GetAs $token $p).Status }
    }
    'branch' {
      $c = GetAs $token '/Companies?pageSize=100'
      $branches = @($c.Json.data.page.items.branchCode | Sort-Object -Unique)
      Check $name 'GET /Companies' 200 $c.Status
      Check $name 'companies only of its branch' $u.branchCode ($branches -join ',') "branches seen: $($branches -join ',')"
      Check $name 'GET /CreditApprovals' 200 (GetAs $token '/CreditApprovals').Status
      Check $name 'GET /ManagerApprovals' 403 (GetAs $token '/ManagerApprovals').Status
    }
    'manager' {
      Check $name 'GET /Companies' 403 (GetAs $token '/Companies').Status
      Check $name 'GET /ManagerApprovals' 200 (GetAs $token '/ManagerApprovals').Status
      Check $name 'GET /Dashboard' 200 (GetAs $token '/Dashboard').Status
      Check $name "GET /Companies/$($u.scopeId)/Personnel (own company)" 200 (GetAs $token "/Companies/$($u.scopeId)/Personnel?pageSize=100").Status
      $o = $otherOf[$u.userName]
      if ($o) { Check $name "GET /Companies/$($o.scopeId)/Personnel (other company)" 404 (GetAs $token "/Companies/$($o.scopeId)/Personnel").Status }
    }
    'hr' {
      Check $name "GET /Companies/$($u.scopeId)/Personnel (own company)" 200 (GetAs $token "/Companies/$($u.scopeId)/Personnel?pageSize=100").Status
      Check $name 'GET /ManagerApprovals' 403 (GetAs $token '/ManagerApprovals').Status
      Check $name 'GET /Dashboard' 403 (GetAs $token '/Dashboard').Status
    }
  }
}

# failure cases
Check '(none)' 'GET /Companies without a token' 401 (GetAs $null '/Companies').Status
Check '(bad)' 'GET /Companies with a made-up token' 401 (GetAs 'not-a-jwt' '/Companies').Status
$adminToken = Login 'admin'
if ($adminToken) {
  $parts = $adminToken.Split('.')
  Check '(tampered)' 'GET /Companies, signature changed' 401 (GetAs ($parts[0] + '.' + $parts[1] + '.' + ('A' * $parts[2].Length)) '/Companies').Status
  $cookie = Send "$FacilityUrl/Companies" 'GET' @{ 'x-api-version' = '2'; Cookie = "token=$adminToken" } $null
  Check '(cookie)' 'GET /Companies, valid token only in a cookie' 401 $cookie.Status
}
$wrong = Send "$FacilityUrl/Authentication/Login" 'POST' @{} @{ username = 'admin'; password = 'wrong'; captchaToken = 'dev-captcha'; captchaValue = $CaptchaValue }
Check 'admin' 'login with a wrong password' 400 $wrong.Status
$noCaptcha = Send "$FacilityUrl/Authentication/Login" 'POST' @{} @{ username = 'admin'; password = 'admin'; captchaToken = 'dev-captcha'; captchaValue = '0000' }
Check 'admin' 'login with a wrong captcha' 400 $noCaptcha.Status

$out = Join-Path $PSScriptRoot 'out'
New-Item -ItemType Directory -Force $out | Out-Null
$rows | Format-Table -AutoSize | Out-String -Width 220 | Tee-Object (Join-Path $out 'facility-mock.txt')
$failed = @($rows | Where-Object { $_.Result -eq 'FAIL' }).Count
"Total $($rows.Count), passed $($rows.Count - $failed), failed $failed"
exit $(if ($failed) { 1 } else { 0 })
