<#
  تست End-to-End صفحهٔ «دانلود قرارداد تسهیلات»: ورود واقعی هر کاربر به AdminPanel (کپچا → رمز → تغییر رمز موقت → پیامک)
  و صدا زدن سرویس قرارداد با همان نشست (کوکی، مثل مرورگر؛ توکنی وجود ندارد). اول New-PanelRolesAndUsers.ps1 را اجرا کنید.

    .\Test-FacilityContractsE2E.ps1 -AdminPanelUrl http://localhost:7095 -ContractsUrl http://localhost:7200 -CaptchaFromRedis -OtpCode 123456

  بدون -CaptchaFromRedis کپچا و کد پیامک را برای هر کاربر می‌پرسد. سرویس قرارداد باید با منبع نمونه
  (FacilityContracts:UseSampleSource=true) اجرا شده باشد، چون انتظارها روی دادهٔ نمونه نوشته شده‌اند.
#>
param(
    [string]$AdminPanelUrl = "http://localhost:7095",
    [string]$ContractsUrl = "http://localhost:7200",
    [string]$TempPassword = "Temp1234ab",
    [string]$NewPassword = "Strong1234x",
    [string]$OtpCode,
    [switch]$CaptchaFromRedis
)
$ErrorActionPreference = "Stop"
$script:failed = 0
$script:passed = 0

# نشست = کوکی‌های __Host-AdminPanel.Sid و __Host-AdminPanel.Csrf که login/otp می‌گذارد. کوکی‌ها Secure هستند و
# PowerShell آن‌ها را روی http نمی‌فرستد، پس مثل مرورگر روی HTTPS، دستی در هدر Cookie می‌فرستیم؛ X-CSRF-Token هم مثل Frontend.
function SessionFrom($Headers) {
    $raw = @($Headers["Set-Cookie"]) -join "`n"
    $sid = [regex]::Match($raw, '__Host-AdminPanel\.Sid=([^;,\s]+)').Groups[1].Value
    $csrf = [regex]::Match($raw, '__Host-AdminPanel\.Csrf=([^;,\s]+)').Groups[1].Value
    if (-not $sid) { return $null }
    return @{ cookie = "__Host-AdminPanel.Sid=$sid; __Host-AdminPanel.Csrf=$csrf"; csrf = $csrf; sid = $sid }
}

function Send([string]$Method, [string]$Url, [string]$UserAgent, $Session, $Body = $null, [string]$OutFile) {
    $req = @{ Method = $Method; Uri = $Url; UserAgent = $UserAgent; Headers = @{ "X-Client-User-Agent" = $UserAgent } }
    if ($Session) { $req.Headers.Cookie = $Session.cookie; $req.Headers["X-CSRF-Token"] = $Session.csrf }
    if ($Body -ne $null) {
        $req.Body = [Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 5))
        $req.ContentType = "application/json; charset=utf-8"
    }
    try {
        if ($OutFile) { Invoke-WebRequest @req -OutFile $OutFile -UseBasicParsing | Out-Null; return [pscustomobject]@{ status = 200 } }
        $r = Invoke-WebRequest @req -UseBasicParsing
        $json = $null
        if ($r.Content -and ($r.Headers["Content-Type"] -join "") -match "json") { $json = $r.Content | ConvertFrom-Json }
        return [pscustomobject]@{ status = [int]$r.StatusCode; json = $json; headers = $r.Headers; text = $r.Content }
    } catch {
        $code = 0
        if ($_.Exception.Response) { $code = [int]$_.Exception.Response.StatusCode }
        return [pscustomobject]@{ status = $code; json = $null; error = $_.ErrorDetails.Message }
    }
}

function Check([string]$Name, [bool]$Ok, [string]$Detail = "") {
    if ($Ok) { $script:passed++; Write-Host "PASS  $Name" -ForegroundColor Green }
    else { $script:failed++; Write-Host "FAIL  $Name  $Detail" -ForegroundColor Red }
}

function CaptchaValue($cap, [string]$UserAgent) {
    if ($CaptchaFromRedis) { return (& redis-cli hget ("admin-panel:admin-panel:captcha:" + $cap.token.Replace("-", "")) data) }
    $png = Join-Path ([IO.Path]::GetTempPath()) "panel-captcha.png"
    [IO.File]::WriteAllBytes($png, [Convert]::FromBase64String($cap.image))
    return (Read-Host "Captcha ($png)")
}

# ورود کامل؛ رمز جدید اول امتحان می‌شود (اجرای دوباره)، بعد رمز موقت + تغییر رمز.
function Login([string]$UserName, [string]$UserAgent) {
    $api = $AdminPanelUrl.TrimEnd('/') + "/api/v1/authentication"
    foreach ($password in @($NewPassword, $TempPassword)) {
        $cap = (Send GET "$api/captcha" $UserAgent $null).json.data
        $login = Send POST "$api/login" $UserAgent $null @{ userName = $UserName; password = $password; captchaToken = $cap.token; captchaValue = (CaptchaValue $cap $UserAgent) }
        if ($login.status -ne 200 -or -not $login.json.isSuccess) { continue }
        $tracker = $login.json.data.otpTracker
        if ($login.json.data.mustChangePassword) {
            $c = Send POST "$api/login/change-password" $UserAgent $null @{ otpTracker = $tracker; newPassword = $NewPassword }
            if ($c.json.data.otpTracker) { $tracker = $c.json.data.otpTracker }
        }
        $code = $OtpCode; if (-not $code) { $code = Read-Host "SMS code for $UserName" }
        $otp = Send POST "$api/login/otp" $UserAgent $null @{ otpTracker = $tracker; code = $code }
        if ($otp.json.isSuccess) {
            Check "$($UserName): login/otp body has no token or session id" ($otp.text -notmatch '"(token|sessionId)"\s*:\s*"')
            $session = SessionFrom $otp.headers
            Check "$($UserName): login/otp set the session cookies" ($session -and $session.csrf)
            return $session
        }
    }
    throw "Login failed for $UserName"
}

$me = $AdminPanelUrl.TrimEnd('/') + "/api/v1/panel-access/me"
$fc = $ContractsUrl.TrimEnd('/') + "/api/v1/facility-contracts"
$tmp = [IO.Path]::GetTempPath()

$cases = @(
    @{ user = "super.panel";    scope = 0; scopeId = $null; total = 5; branches = 3; otherBranchFile = 200 },
    @{ user = "admin.user1";    scope = 0; scopeId = $null; total = 5; branches = 3; otherBranchFile = 200 },
    @{ user = "digital.user1";  scope = 0; scopeId = $null; total = 5; branches = 3; otherBranchFile = 200 },
    @{ user = "branch001.user"; scope = 1; scopeId = "001"; total = 2; branches = 1; otherBranchFile = 404 }
)

Check "no session -> 401" ((Send GET $fc "e2e" $null).status -eq 401)

foreach ($c in $cases) {
    $ua = "E2E-Test/$($c.user)"
    Write-Host "--- $($c.user)" -ForegroundColor Cyan
    $token = Login $c.user $ua
    $bearer = try { [int](Invoke-WebRequest -Uri $me -UserAgent $ua -Headers @{ Authorization = "Bearer $($token.sid)" } -UseBasicParsing).StatusCode }
              catch { [int]$_.Exception.Response.StatusCode }
    Check "$($c.user): Bearer header is ignored (session cookie only)" ($bearer -eq 401) "got $bearer"

    $access = (Send GET $me $ua $token).json.data
    $scopeOk = ($access.scopeType -eq $c.scope -or $access.scopeType -eq @("Global", "Branch")[$c.scope])
    Check "$($c.user): AdminPanel scope" ($scopeOk -and $access.scopeId -eq $c.scopeId) "scopeType=$($access.scopeType) scopeId=$($access.scopeId)"
    Check "$($c.user): has facility.contracts keys" (($access.keys -contains "facility.contracts.view") -and ($access.keys -contains "facility.contracts.download"))

    $list = Send GET $fc $ua $token
    Check "$($c.user): list total = $($c.total)" ($list.status -eq 200 -and $list.json.total -eq $c.total) "status=$($list.status) total=$($list.json.total)"

    $other = Send GET "$($fc)?branchCode=110" $ua $token
    $expectedOther = if ($c.scope -eq 0) { 2 } else { 0 }
    Check "$($c.user): filter branch 110 = $expectedOther" ($other.json.total -eq $expectedOther) "total=$($other.json.total)"

    $branches = Send GET "$fc/branches" $ua $token
    Check "$($c.user): branch filter has $($c.branches)" (@($branches.json).Count -eq $c.branches) "count=$(@($branches.json).Count)"

    $own = Send GET "$fc/c-1/file" $ua $token $null (Join-Path $tmp "c-1.pdf")
    Check "$($c.user): download own-branch contract" ($own.status -eq 200)

    $foreign = Send GET "$fc/c-3/file" $ua $token
    Check "$($c.user): contract of branch 110 -> $($c.otherBranchFile)" ($foreign.status -eq $c.otherBranchFile) "status=$($foreign.status)"

    $zipPath = Join-Path $tmp "contracts-$($c.user).zip"
    $zip = Send GET "$fc/archive?nationalCode=0012345678" $ua $token $null $zipPath
    $entries = 0
    if ($zip.status -eq 200) {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $z = [IO.Compression.ZipFile]::OpenRead($zipPath); $entries = $z.Entries.Count; $z.Dispose()
    }
    $expectedZip = if ($c.scope -eq 0) { 3 } else { 2 }
    Check "$($c.user): archive of one person has $expectedZip files" ($entries -eq $expectedZip) "entries=$entries"

    Check "$($c.user): archive without national code -> 400" ((Send GET "$fc/archive" $ua $token).status -eq 400)
}

Write-Host ""
Write-Host "Passed: $script:passed  Failed: $script:failed" -ForegroundColor $(if ($script:failed) { "Red" } else { "Green" })
if ($script:failed) { exit 1 }
