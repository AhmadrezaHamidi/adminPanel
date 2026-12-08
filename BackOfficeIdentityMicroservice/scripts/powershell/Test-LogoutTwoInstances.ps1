<#
  گیت انتشار: «خروج روی همهٔ نمونه‌ها». تست end-to-end از طریق Kong با دو نمونهٔ ResourceSample. PowerShell 5.1 سازگار.

  اجرا:
    docker compose -f docker-compose.yml -f docker-compose.two-instances.yml up -d --build
    .\Test-LogoutTwoInstances.ps1 -Password "Change1234" -NewPassword "<رمز جدید>" -CaptchaFromRedis
      → ورود اول panel.owner تغییر رمز می‌خواهد (-NewPassword)؛ دفعه‌های بعد: -Password "<رمز جدید>"
      → -CaptchaFromRedis مقدار کپچا را با docker exec از کانتینر Redis می‌خواند (فقط محیط محلی)؛
        بدون آن، کپچا در یک فایل PNG ذخیره می‌شود و مقدارش را می‌پرسد.

  مراحل:
    1) ورود واقعی از طریق Kong (/gateway/adminpanel): کپچا → login → (تغییر رمز اگر لازم) → login/otp (TestMode: 123456)
    2) GET api/v1/me روی هر دو نمونه (مستقیم، پورت 5081 و 5082) و چند بار از طریق Kong → 200 (کش هر دو نمونه گرم می‌شود)
    3) POST authentication/logout از طریق Kong با کوکی نشست + X-CSRF-Token → 200
    4) هر دو نمونه برای همان کوکی حداکثر در MaxSeconds ثانیه 401 می‌دهند (پیام لغو Redis Pub/Sub به هر دو رسیده)
    5) از طریق Kong هم 401؛ و بعد از عمر کش L1 هم 401 می‌ماند

  اگر پیام لغو نرسد (مثلاً BackOfficeIdentity بدون Redis = NoSessionRevocationPublisher) نمونه‌ها تا عمر کش (L1 5s / L2 30s)
  هنوز 200 می‌دهند و مرحلهٔ 4 FAIL می‌شود.
  کوکی‌های Secure را دستی در هدر Cookie می‌فرستیم، چون PowerShell آن‌ها را روی http نمی‌فرستد.
#>
param(
    [string]$GatewayUrl = "http://localhost:8000",
    [string[]]$InstanceUrls = @("http://localhost:5081", "http://localhost:5082"),
    [string]$UserName = "panel.owner",
    [string]$Password,
    [string]$NewPassword,
    [string]$OtpCode = "123456",
    [switch]$CaptchaFromRedis,
    [string]$RedisContainer = "omidbank-redis",
    [string]$UserAgent = "OmidBank-LogoutTwoInstancesTest/1.0",
    [double]$MaxSeconds = 1.0,
    [int]$GatewayCalls = 6
)

$ErrorActionPreference = "Stop"
$gateway = $GatewayUrl.TrimEnd('/')
$admin = "$gateway/gateway/adminpanel/api/v1"
$sample = "$gateway/gateway/resource-sample/api/v1"
$headers = @{ "X-Client-User-Agent" = $UserAgent }
$script:pass = 0; $script:fail = 0

function Call([string]$Method, [string]$Url, $Body = $null, [hashtable]$Extra = @{}) {
    $h = @{}; foreach ($k in $headers.Keys) { $h[$k] = $headers[$k] }; foreach ($k in $Extra.Keys) { $h[$k] = $Extra[$k] }
    $req = @{ Method = $Method; Uri = $Url; Headers = $h; UserAgent = $UserAgent; UseBasicParsing = $true; TimeoutSec = 10 }
    if ($Body -ne $null) {
        $req.Body = [Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 5))
        $req.ContentType = "application/json; charset=utf-8"
    }
    try {
        $r = Invoke-WebRequest @req
        $json = $null; if ($r.Content) { try { $json = $r.Content | ConvertFrom-Json } catch { } }
        return [pscustomobject]@{ status = [int]$r.StatusCode; body = $json; cookies = (@($r.Headers["Set-Cookie"]) -join "`n"); error = $null }
    }
    catch {
        $status = 0
        if ($_.Exception.Response) { $status = [int]$_.Exception.Response.StatusCode }
        return [pscustomobject]@{ status = $status; body = $null; cookies = ""; error = "$($_.ErrorDetails.Message) $($_.Exception.Message)".Trim() }
    }
}

function Check([string]$Name, [bool]$Ok, [string]$Detail = "") {
    if ($Ok) { $script:pass++; Write-Host "PASS  $Name" -ForegroundColor Green }
    else { $script:fail++; Write-Host "FAIL  $Name  $Detail" -ForegroundColor Red }
}

function CookieValue([string]$SetCookie, [string]$Name) {
    return [regex]::Match($SetCookie, [regex]::Escape($Name) + '=([^;,\s]+)').Groups[1].Value
}

function Login() {
    $cap = Call GET "$admin/authentication/captcha"
    if ($cap.status -ne 200 -or -not $cap.body.isSuccess) { throw "captcha failed: $($cap.status) $($cap.error)" }
    if ($CaptchaFromRedis) {
        $key = "admin-panel:admin-panel:captcha:" + $cap.body.data.token.Replace("-", "")
        $value = (& docker exec $RedisContainer redis-cli hget $key data | Out-String).Trim()
        if (-not $value) { throw "captcha value not found in Redis ($RedisContainer, $key)" }
    } else {
        $png = Join-Path ([IO.Path]::GetTempPath()) "panel-captcha.png"
        [IO.File]::WriteAllBytes($png, [Convert]::FromBase64String($cap.body.data.image))
        Write-Host "Captcha image: $png"
        $value = Read-Host "Captcha"
    }
    $r = Call POST "$admin/authentication/login" @{ userName = $UserName; password = $Password; captchaToken = $cap.body.data.token; captchaValue = $value }
    if ($r.status -ne 200) { throw "login failed: $($r.status) $($r.error)" }
    $tracker = $r.body.data.otpTracker
    if ($r.body.data.mustChangePassword) {
        if (-not $NewPassword) { $NewPassword = Read-Host "New password" }
        $c = Call POST "$admin/authentication/login/change-password" @{ otpTracker = $tracker; newPassword = $NewPassword }
        if ($c.status -ne 200) { throw "change-password failed: $($c.status) $($c.error)" }
        if ($c.body.data.otpTracker) { $tracker = $c.body.data.otpTracker }
    }
    $o = Call POST "$admin/authentication/login/otp" @{ otpTracker = $tracker; code = $OtpCode }
    if ($o.status -ne 200) { throw "otp failed: $($o.status) $($o.error)" }
    return [pscustomobject]@{
        sid  = (CookieValue $o.cookies "__Host-AdminPanel.Sid")
        csrf = (CookieValue $o.cookies "__Host-AdminPanel.Csrf")
    }
}

if (-not $Password) { throw "Give -Password (Development seed: panel.owner / Change1234)." }

# 1) ورود
$session = Login
Check "1) login via Kong sets session + CSRF cookies" ([bool]$session.sid -and [bool]$session.csrf) "sid='$($session.sid)' csrf='$($session.csrf)'"
if (-not $session.sid) { exit 1 }
$headers.Cookie = "__Host-AdminPanel.Sid=$($session.sid)"

# 2) هر دو نمونه و Kong → 200
foreach ($url in $InstanceUrls) {
    $r = Call GET "$($url.TrimEnd('/'))/api/v1/me"
    Check "2) $url me = 200" ($r.status -eq 200 -and $r.body.userName -eq $UserName) "got $($r.status) $($r.error)"
}
$ok = 0; for ($i = 0; $i -lt $GatewayCalls; $i++) { if ((Call GET "$sample/me").status -eq 200) { $ok++ } }
Check "2) Kong /gateway/resource-sample me = 200 ($GatewayCalls calls)" ($ok -eq $GatewayCalls) "$ok of $GatewayCalls"

# 3) خروج واقعی
$logout = Call POST "$admin/authentication/logout" @{} @{
    Cookie = "__Host-AdminPanel.Sid=$($session.sid); __Host-AdminPanel.Csrf=$($session.csrf)"
    "X-CSRF-Token" = $session.csrf
}
$clock = [Diagnostics.Stopwatch]::StartNew()
Check "3) logout via Kong = 200" ($logout.status -eq 200) "got $($logout.status) $($logout.error)"

# 4) هر دو نمونه ظرف MaxSeconds → 401
$pending = [Collections.ArrayList]@($InstanceUrls)
$firstDenied = @{}; $last = @{}
while ($pending.Count -gt 0 -and $clock.Elapsed.TotalSeconds -le $MaxSeconds) {
    foreach ($url in @($pending)) {
        $r = Call GET "$($url.TrimEnd('/'))/api/v1/me"
        $last[$url] = $r.status
        if ($r.status -eq 401) { $firstDenied[$url] = $clock.ElapsedMilliseconds; [void]$pending.Remove($url) }
    }
    if ($pending.Count -gt 0) { Start-Sleep -Milliseconds 50 }
}
foreach ($url in $InstanceUrls) {
    if ($firstDenied.ContainsKey($url)) { Check "4) $url me = 401 after logout ($($firstDenied[$url]) ms)" $true }
    else { Check "4) $url me = 401 within $MaxSeconds s" $false "still $($last[$url]) after $([int]$clock.ElapsedMilliseconds) ms: revocation not delivered to this instance" }
}

# 5) Kong هم 401؛ و بعد از عمر L1 هم بسته می‌ماند
$denied = 0; for ($i = 0; $i -lt $GatewayCalls; $i++) { if ((Call GET "$sample/me").status -eq 401) { $denied++ } }
Check "5) Kong /gateway/resource-sample me = 401 ($GatewayCalls calls)" ($denied -eq $GatewayCalls) "$denied of $GatewayCalls"
Start-Sleep -Seconds 6
foreach ($url in $InstanceUrls) {
    $r = Call GET "$($url.TrimEnd('/'))/api/v1/me"
    Check "5) $url me still 401 after L1 expiry" ($r.status -eq 401) "got $($r.status)"
}

Write-Host ""
Write-Host "Passed: $script:pass  Failed: $script:fail"
if ($script:fail -gt 0) { exit 1 }
