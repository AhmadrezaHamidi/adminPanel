# Default super admin username test (pentest WSTG-AUTH-08), no Postman needed.
# Works on Windows PowerShell 5.1 and PowerShell 7. Output is English only.
#
# Checks (Identity Admin.Api, x-api-version 2):
#   1. No panel user has a default / guessable name (admin, administrator, root, superadmin, sa, ...).
#      GET /UserManagement/PanelUsers?term=...   (read only)
#   2. Creating a user with such a name is rejected.
#      POST /UserManagement/PanelUsers with userName only: the new check rejects it before anything is saved.
#   3. Renaming a user to such a name is rejected.
#      PUT /UserManagement/PanelUsers/{your own id}: the body repeats your current data, so even an old
#      server would only write the same values back. Your own session is not revoked by this call.
#   4. (only with -CaptchaBypass) Login with "admin" and with a random unknown name give the same answer,
#      so the login does not tell which username exists.
#
# Optional rename of the default account (the actual fix on stage/production, no SQL needed):
#   -RenameUserId <id> -NewUserName <name>   renames that panel user (PUT /UserManagement/PanelUsers/{id}).
#   That user's other sessions are closed. If you rename yourself, log in again with the new name.
#
# Login: the script logs in to Identity (POST {IdentityUrl}/Authentication/Login) and takes the token itself.
#   -CaptchaBypass <value>  the Captcha:DevBypass value of Identity (works only when Identity runs as Development)
#   (nothing)               the captcha image is saved and opened, and you type the 5 digits (within 1 minute)
#   -Token <jwt>            skip the login and use this token
# The user needs the admin.users.read and admin.users.write permissions.
#
# Usage:
#   powershell -ExecutionPolicy Bypass -File .\Test-DefaultAdminUsername.ps1
#   powershell -ExecutionPolicy Bypass -File .\Test-DefaultAdminUsername.ps1 -CaptchaBypass <value>
#   .\Test-DefaultAdminUsername.ps1 -UserName <user> -Password <pwd> -IdentityUrl https://<identity> -SkipCertificateCheck
#   .\Test-DefaultAdminUsername.ps1 -Token "<login token>"
#   .\Test-DefaultAdminUsername.ps1 -RenameUserId 1 -NewUserName "x-superuser-7421"

param(
    [string]$IdentityUrl = "http://localhost:5005",
    [string]$UserName = "Admin",
    [string]$Password = "Admin@123",
    [string]$CaptchaBypass = "",
    [string]$Token = "",
    [int]$RenameUserId = 0,
    [string]$NewUserName = "",
    [switch]$SkipCertificateCheck
)

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Net.Http

$handler = New-Object System.Net.Http.HttpClientHandler
$handler.AllowAutoRedirect = $false
if ($SkipCertificateCheck) { $handler.ServerCertificateCustomValidationCallback = { $true } }
$client = New-Object System.Net.Http.HttpClient($handler)
$client.Timeout = [TimeSpan]::FromSeconds(30)
$identity = $IdentityUrl.TrimEnd('/')

function Send-Json([string]$method, [string]$path, $bodyObject, [string]$token) {
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), "$identity$path")
    $request.Headers.Add("x-api-version", "2")
    if ($token) { $request.Headers.Add("Authorization", "Bearer $token") }
    if ($null -ne $bodyObject) {
        $json = $bodyObject | ConvertTo-Json -Depth 5
        $request.Content = New-Object System.Net.Http.StringContent($json, [System.Text.Encoding]::UTF8, "application/json")
    }
    try {
        $response = $client.SendAsync($request).GetAwaiter().GetResult()
        $text = $response.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    }
    catch {
        return [pscustomobject]@{ Status = 0; Json = $null; Text = $_.Exception.GetBaseException().Message }
    }
    $body = $null
    try { $body = $text | ConvertFrom-Json } catch { }
    # JSON may escape Persian as \uXXXX, so keep the unescaped text too.
    try { $text = $text + " " + [regex]::Unescape($text) } catch { }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Json = $body; Text = $text }
}

function Get-Captcha {
    if ($CaptchaBypass) { return @{ Token = [guid]::NewGuid().ToString(); Value = $CaptchaBypass } }
    $captcha = Send-Json "GET" "/Authentication/Generate" $null ""
    if ($captcha.Status -ne 200 -or -not $captcha.Json.data) { Write-Host "Captcha request failed: HTTP $($captcha.Status) from $identity" -ForegroundColor Red; exit 1 }
    $png = Join-Path ([System.IO.Path]::GetTempPath()) "identity-captcha.png"
    [System.IO.File]::WriteAllBytes($png, [Convert]::FromBase64String($captcha.Json.data.base64Image))
    Write-Host "Captcha image opened: $png"
    try { Start-Process $png } catch { Write-Host "Open the file above yourself." }
    $value = Read-Host "Type the captcha digits (within 1 minute)"
    return @{ Token = "$($captcha.Json.data.token)"; Value = $value }
}

function Invoke-Login([string]$user, [string]$pwd) {
    $c = Get-Captcha
    return Send-Json "POST" "/Authentication/Login" @{ username = $user; password = $pwd; captchaToken = $c.Token; captchaValue = $c.Value } ""
}

if (-not $Token) {
    $login = Invoke-Login $UserName $Password
    $Token = if ($login.Json -and $login.Json.data) { "$($login.Json.data.token)" } else { "" }
    if (-not $Token) {
        $code = if ($login.Json) { $login.Json.statusCode } else { "" }
        Write-Host "Login failed for '$UserName': HTTP $($login.Status) statusCode=$code (wrong password/captcha, or too many tries)" -ForegroundColor Red
        exit 1
    }
    Write-Host "Logged in as '$UserName'." -ForegroundColor Green
}

# Same list as PanelUserRules.ReservedUserNames on the server (compared without case and without . - _).
$reserved = @("admin", "administrator", "superadmin", "superuser", "root", "sa", "sysadmin", "system",
    "adminpanel", "paneladmin", "webadmin", "test", "user", "guest", "manager", "operator", "support")
function Test-Reserved([string]$name) { return $reserved -contains ($name -replace '[._-]', '').ToLowerInvariant() }
# Persian word "hads" (guess) from the new server error, built from code points so this file stays ASCII.
$reservedWord = [regex]::Unescape("\u062D\u062F\u0633")

$results = New-Object System.Collections.Generic.List[object]
function Add-Result([string]$name, [bool]$pass, [string]$note) {
    $results.Add([pscustomobject]@{ Result = $(if ($pass) { "PASS" } else { "FAIL" }); Test = $name; Note = $note })
}

function Find-PanelUsers([string]$term) {
    $r = Send-Json "GET" ("/UserManagement/PanelUsers?term=" + [uri]::EscapeDataString($term) + "&page=1&pageSize=100") $null $Token
    if ($r.Status -ne 200 -or -not $r.Json -or -not $r.Json.data) { return $null }
    $d = $r.Json.data
    if ($d.items) { return ,@($d.items) }
    if ($d.page -and $d.page.items) { return ,@($d.page.items) }
    return ,@()
}

$probe = Send-Json "GET" "/UserManagement/PanelUsers?page=1&pageSize=1" $null $Token
if ($probe.Status -eq 401) { Write-Host "Identity rejected the token (HTTP 401)." -ForegroundColor Red; exit 1 }
if ($probe.Status -eq 403) { Write-Host "Token works but user lacks admin.users.read (HTTP 403). Is MustChangePassword set for this user?" -ForegroundColor Red; exit 1 }

# Optional rename first, so check 1 below already sees the new name.
if ($RenameUserId -gt 0) {
    if (-not $NewUserName) { Write-Host "-RenameUserId needs -NewUserName." -ForegroundColor Red; exit 1 }
    if (Test-Reserved $NewUserName) { Write-Host "'$NewUserName' is itself a default name. Pick another one." -ForegroundColor Red; exit 1 }
    $cur = Send-Json "GET" "/UserManagement/PanelUsers/$RenameUserId" $null $Token
    if ($cur.Status -ne 200 -or -not $cur.Json.data) { Write-Host "User $RenameUserId not found: HTTP $($cur.Status)" -ForegroundColor Red; exit 1 }
    $u = $cur.Json.data
    $oldName = "$($u.userName)"
    $body = @{ fullName = $u.fullName; userCode = $u.userCode; branchCode = $u.branchCode; branchName = $u.branchName; email = $u.email; userName = $NewUserName }
    $r = Send-Json "PUT" "/UserManagement/PanelUsers/$RenameUserId" $body $Token
    $ok = $r.Status -eq 200 -and $r.Json.isSuccess -and "$($r.Json.data.userName)" -eq $NewUserName
    Add-Result "Rename user $RenameUserId '$oldName' -> '$NewUserName'" $ok "HTTP $($r.Status), userName now '$($r.Json.data.userName)' $($r.Json.message)"
    if ($ok -and $oldName -eq $UserName) { Write-Host "You renamed yourself: next time log in with -UserName $NewUserName" -ForegroundColor Yellow }
}

# 1. No user with a default name
$found = New-Object System.Collections.Generic.List[object]
foreach ($term in @("admin", "root", "sa", "super", "sys", "test", "user", "guest", "manager", "operator", "support")) {
    $items = Find-PanelUsers $term
    if ($null -eq $items) { Add-Result "Search users '$term'" $false "search failed"; continue }
    foreach ($i in $items) {
        if ((Test-Reserved "$($i.userName)") -and -not ($found | Where-Object { $_.id -eq $i.id })) { $found.Add($i) }
    }
}
if ($found.Count -eq 0) { Add-Result "No panel user has a default username" $true "searched admin, root, sa, super, ..." }
foreach ($f in $found) {
    Add-Result "Default username '$($f.userName)' (id $($f.id)) still exists" $false "rename it: -RenameUserId $($f.id) -NewUserName <new name>"
}

# 2. Create with a default name is rejected (rejected before any other check, so nothing is saved)
foreach ($name in @("admin", "Administrator", "super_admin", "ROOT")) {
    $r = Send-Json "POST" "/UserManagement/PanelUsers" @{ userName = $name; password = "Aa12345678x" } $Token
    $pass = ($r.Status -ne 200 -or -not $r.Json.isSuccess) -and $r.Text.Contains($reservedWord)
    $msg = if ($r.Json) { $r.Json.message } else { "" }
    Add-Result "Create user '$name' is rejected" $pass "HTTP $($r.Status), expected 400 with 'default/guessable name' error. $msg"
}

# 3. Rename (own account, same data) to a default name is rejected
$me = $null
$meName = $UserName
if ($RenameUserId -gt 0 -and $oldName -eq $UserName) { $meName = $NewUserName }
$items = Find-PanelUsers $meName
if ($items) { $me = @($items | Where-Object { "$($_.userName)" -eq $meName })[0] }
if (-not $me) {
    Add-Result "Rename to 'Admin' is rejected" $false "skipped: could not find own user '$meName' (with -Token, pass -UserName too)"
}
else {
    $cur = Send-Json "GET" "/UserManagement/PanelUsers/$($me.id)" $null $Token
    $u = $cur.Json.data
    $body = @{ fullName = $u.fullName; userCode = $u.userCode; branchCode = $u.branchCode; branchName = $u.branchName; email = $u.email; userName = "Admin" }
    $r = Send-Json "PUT" "/UserManagement/PanelUsers/$($me.id)" $body $Token
    $pass = ($r.Status -ne 200 -or -not $r.Json.isSuccess) -and $r.Text.Contains($reservedWord)
    $msg = if ($r.Json) { $r.Json.message } else { "" }
    Add-Result "Rename own user to 'Admin' is rejected" $pass "HTTP $($r.Status), expected 400 with 'default/guessable name' error. $msg"
}

# 4. Login does not reveal whether a username exists (needs -CaptchaBypass, else 2 more captchas)
if ($CaptchaBypass) {
    $wrong = "Wrong" + [guid]::NewGuid().ToString("N").Substring(0, 8) + "9"
    $a = Invoke-Login "admin" $wrong
    $b = Invoke-Login ("nouser" + [guid]::NewGuid().ToString("N").Substring(0, 8)) $wrong
    $same = $a.Status -eq $b.Status -and "$($a.Json.statusCode)" -eq "$($b.Json.statusCode)" -and "$($a.Json.message)" -eq "$($b.Json.message)"
    Add-Result "Login 'admin' and unknown user look the same" ($same -and $a.Status -ne 200) "admin: HTTP $($a.Status) code=$($a.Json.statusCode); unknown: HTTP $($b.Status) code=$($b.Json.statusCode)"
}
else {
    Write-Host "Check 4 (same login answer for 'admin' and an unknown user) skipped: run with -CaptchaBypass to include it."
}

Write-Host ""
Write-Host "Target: $identity"
$results | Format-Table -AutoSize -Wrap | Out-String -Width 220 | Write-Host
$failed = @($results | Where-Object { $_.Result -eq "FAIL" }).Count
$color = if ($failed) { "Red" } else { "Green" }
Write-Host "Total $($results.Count), passed $($results.Count - $failed), failed $failed" -ForegroundColor $color
exit $(if ($failed) { 1 } else { 0 })
