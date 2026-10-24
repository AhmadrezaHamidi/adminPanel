<#
  Test-BearerLogin.ps1 - log in several users on Identity, take the JWT from the login response, call Facility with
  "Authorization: Bearer <JWT>" only (no cookie), and check the status codes.

  Modes
    real (default)  Identity  POST Authentication/Login  { username, password, captchaToken, captchaValue }
                    users: the *.test users from identityservice/Database/02b_panel_access_test_users.sql
                    needs -Password and -CaptchaBypass (Captcha:DevBypass of Identity, Development only)
    -Fake           local fake Identity (scripts/dev-fake-identity.js), users admin / digital / branch / manager / hr / nobody,
                    password = user name

  Usage
    # real Identity
    powershell -ExecutionPolicy Bypass -File .\scripts\Test-BearerLogin.ps1 -Password <pwd> -CaptchaBypass <value>

    # without the real Identity
    node .\scripts\dev-fake-identity.js                                                       (terminal 1, port 5005)
    dotnet run --project .\facilitymanagement\Admin.Api --urls http://localhost:55454         (terminal 2, SQL Server)
    powershell -ExecutionPolicy Bypass -File .\scripts\Test-BearerLogin.ps1 -Fake             (terminal 3)

  Output: table + scripts/out/bearer-login.txt ; exit code 1 when a case fails.
  Works in Windows PowerShell 5.1 and PowerShell 7.
#>
param(
  [string]$IdentityUrl = 'http://localhost:5005',
  [string]$FacilityUrl = 'http://localhost:55454',
  [string]$Password = '',
  [string]$CaptchaBypass = '',
  [switch]$Fake
)
$ErrorActionPreference = 'Stop'
$v2 = @{ 'x-api-version' = '2' }

# One request: returns the status code (errors included) and the parsed JSON body.
function Send([string]$uri, [string]$method, $headers, $body) {
  $p = @{ Uri = $uri; Method = $method; Headers = $headers; UseBasicParsing = $true; TimeoutSec = 90 }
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

# Log in and return the JWT (null when the login fails).
function Login([string]$user) {
  if ($Fake) { $body = @{ username = $user; password = $user; captchaToken = 'captcha'; captchaValue = '1234' } }
  else { $body = @{ username = $user; password = $Password; captchaToken = [guid]::NewGuid(); captchaValue = $CaptchaBypass } }
  $r = Send "$IdentityUrl/Authentication/Login" 'POST' $v2 $body
  if ($r.Status -ne 200) { return $null }
  return $r.Json.data.token
}

# Case: User, Method, Path, Expected status. User '(none)' = no header, '(bad)' = a made-up token,
# '(cookie)' = only a cookie with a valid token (must NOT be accepted any more).
if ($Fake) {
  $cases = @(
    @{ U = '(none)';    M = 'GET'; P = '/Companies';         E = 401 },
    @{ U = '(bad)';     M = 'GET'; P = '/Companies';         E = 401 },
    @{ U = '(cookie)';  M = 'GET'; P = '/Companies';         E = 401 },
    @{ U = 'admin';     M = 'GET'; P = '/Companies';         E = 200 },
    @{ U = 'admin';     M = 'GET'; P = '/Dashboard';         E = 200 },
    @{ U = 'admin';     M = 'GET'; P = '/ManagerApprovals';  E = 200 },
    @{ U = 'admin';     M = 'GET'; P = '/CreditApprovals';   E = 200 },
    @{ U = 'admin';     M = 'GET'; P = '/ChangeLogs';        E = 200 },
    @{ U = 'digital';   M = 'GET'; P = '/Companies';         E = 200 },
    @{ U = 'branch';    M = 'GET'; P = '/Companies';         E = 200 },
    @{ U = 'branch';    M = 'GET'; P = '/CreditApprovals';   E = 200 },
    @{ U = 'branch';    M = 'GET'; P = '/ManagerApprovals';  E = 403 },
    @{ U = 'manager';   M = 'GET'; P = '/ManagerApprovals';  E = 200 },
    @{ U = 'manager';   M = 'GET'; P = '/Companies';         E = 403 },
    @{ U = 'hr';        M = 'GET'; P = '/ManagerApprovals';  E = 403 },
    @{ U = 'hr';        M = 'GET'; P = '/Dashboard';         E = 403 },
    @{ U = 'nobody';    M = 'GET'; P = '/Companies';         E = 403 },
    @{ U = 'ghost';     M = 'GET'; P = '/Companies';         E = 'LOGIN-FAILS' }
  )
} else {
  $cases = @(
    @{ U = '(none)';        M = 'GET'; P = '/Companies';         E = 401 },
    @{ U = '(bad)';         M = 'GET'; P = '/Companies';         E = 401 },
    @{ U = '(cookie)';      M = 'GET'; P = '/Companies';         E = 401; As = 'admin.test' },
    @{ U = 'admin.test';    M = 'GET'; P = '/Companies?pageSize=100'; E = 200 },
    @{ U = 'digital.test';  M = 'GET'; P = '/Companies?pageSize=100'; E = 200 },
    @{ U = 'branch.test';   M = 'GET'; P = '/Companies?pageSize=100'; E = 200 },
    @{ U = 'branch.test';   M = 'GET'; P = '/ManagerApprovals';  E = 403 },
    @{ U = 'branch.test';   M = 'GET'; P = '/CreditApprovals';   E = 200 },
    @{ U = 'manager.test';  M = 'GET'; P = '/Companies';         E = 403 },
    @{ U = 'manager.test';  M = 'GET'; P = '/ManagerApprovals';  E = 200 },
    @{ U = 'manager.test';  M = 'GET'; P = '/Dashboard';         E = 200 },
    @{ U = 'hr.test';       M = 'GET'; P = '/ManagerApprovals';  E = 403 },
    @{ U = 'hr.test';       M = 'GET'; P = '/Dashboard';         E = 403 },
    @{ U = 'inactive.test'; M = 'GET'; P = '/Companies';         E = 'LOGIN-FAILS' }
  )
}

$tokens = @{}
$rows = foreach ($c in $cases) {
  $u = $c.U
  $headers = @{ 'x-api-version' = '2' }
  if ($u -eq '(bad)') { $headers.Authorization = 'Bearer not-a-real-token' }
  elseif ($u -eq '(cookie)') {
    $who = if ($c.As) { $c.As } else { 'admin' }
    if (-not $tokens.ContainsKey($who)) { $tokens[$who] = Login $who }
    $headers.Cookie = "token=$($tokens[$who])"
  }
  elseif ($u -ne '(none)') {
    if (-not $tokens.ContainsKey($u)) { $tokens[$u] = Login $u }
    $token = $tokens[$u]
    if ($c.E -eq 'LOGIN-FAILS') {
      $ok = -not $token
      [pscustomobject]@{ Result = $(if ($ok) { 'PASS' } else { 'FAIL' }); User = $u; Call = 'login'; Expected = 'login must fail'; Got = $(if ($token) { 'login succeeded' } else { 'login failed' }) }
      continue
    }
    if (-not $token) {
      [pscustomobject]@{ Result = 'FAIL'; User = $u; Call = 'login'; Expected = 'login ok'; Got = 'login failed' }
      continue
    }
    $headers.Authorization = "Bearer $token"
  }
  $r = Send "$FacilityUrl$($c.P)" $c.M $headers $null
  [pscustomobject]@{ Result = $(if ($r.Status -eq $c.E) { 'PASS' } else { 'FAIL' }); User = $u; Call = "$($c.M) $($c.P)"; Expected = $c.E; Got = $r.Status }
}

$out = Join-Path $PSScriptRoot 'out'
New-Item -ItemType Directory -Force $out | Out-Null
$rows | Format-Table -AutoSize | Out-String -Width 200 | Tee-Object (Join-Path $out 'bearer-login.txt')
$failed = @($rows | Where-Object { $_.Result -eq 'FAIL' }).Count
"Total $(@($rows).Count), passed $(@($rows).Count - $failed), failed $failed"
exit $(if ($failed) { 1 } else { 0 })
