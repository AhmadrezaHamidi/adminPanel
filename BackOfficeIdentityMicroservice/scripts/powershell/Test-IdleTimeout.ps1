<#
  تست end-to-end «idle timeout» نشست در BackOfficeIdentity (v3). PowerShell 5.1 سازگار.

  سرویس را با idle timeout کوتاه اجرا کنید تا تست چند دقیقه طول نکشد، مثلاً:
    $env:Login__IdleTimeoutMinutes = "1"; dotnet run --project src/Endpoints/OmidBank.BackOffice.Identity.Endpoints.Host
  بعد:
    .\Test-IdleTimeout.ps1 -BaseUrl http://localhost:7095 -UserName panel.owner -Password "<رمز>" -IdleMinutes 1
      → کپچا در یک فایل PNG ذخیره می‌شود و مقدارش را می‌پرسد؛ روی سیستم توسعه با Redis محلی: -CaptchaFromRedis
    یا با نشست آماده (مقدار کوکی __Host-AdminPanel.Sid از DevTools مرورگر، با همان UserAgent؛ SESS-07):
    .\Test-IdleTimeout.ps1 -SessionId "<Sid>" -UserAgent "<User-Agent همان مرورگر>" -IdleMinutes 1

  مراحل:
    1) ورود و GET panel-access/me → 200
    2) نگه‌داشتن نشست: هر KeepAliveSeconds ثانیه یک درخواست، بیشتر از IdleMinutes → همه 200 (نشست زنده می‌ماند)
    3) بیکاری: IdleMinutes + TouchSlack ثانیه هیچ درخواستی → GET me = 401
    4) درخواست بعدی هم 401 است (نشست برای همیشه بسته شده، با فعالیت دوباره باز نمی‌شود)

  نکته: LastSeenAt حداکثر یک بار در دقیقه ذخیره می‌شود؛ پس بیکاری واقعی تا ۱ دقیقه زودتر از تنظیمات حساب می‌شود.
  نشست با کوکی است (Session-based): کوکی‌های Secure را دستی در هدر Cookie می‌فرستیم، چون PowerShell آن‌ها را روی http نمی‌فرستد.
#>
param(
    [string]$BaseUrl = "http://localhost:7095",
    [string]$SessionId,
    [string]$UserName,
    [string]$Password,
    [string]$NewPassword,
    [string]$OtpCode,
    [switch]$CaptchaFromRedis,
    [string]$UserAgent = "OmidBank-IdleTimeoutTest/1.0",
    [int]$IdleMinutes = 1,
    [int]$KeepAliveSeconds = 30,
    [int]$TouchSlackSeconds = 15
)

$ErrorActionPreference = "Stop"
$api = $BaseUrl.TrimEnd('/') + "/api/v1"
$headers = @{ "X-Client-User-Agent" = $UserAgent }
$script:pass = 0; $script:fail = 0

function Call([string]$Method, [string]$Path, $Body = $null) {
    $req = @{ Method = $Method; Uri = "$api/$Path"; Headers = $headers; UserAgent = $UserAgent; UseBasicParsing = $true }
    if ($Body -ne $null) {
        $req.Body = [Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 5))
        $req.ContentType = "application/json; charset=utf-8"
    }
    try {
        $r = Invoke-WebRequest @req
        return [pscustomobject]@{ status = [int]$r.StatusCode; body = ($r.Content | ConvertFrom-Json); cookies = (@($r.Headers["Set-Cookie"]) -join "`n") }
    }
    catch {
        $status = 0
        if ($_.Exception.Response) { $status = [int]$_.Exception.Response.StatusCode }
        $text = $_.ErrorDetails.Message
        return [pscustomobject]@{ status = $status; body = $null; error = $text }
    }
}

function Check([string]$Name, [bool]$Ok, [string]$Detail = "") {
    if ($Ok) { $script:pass++; Write-Host "PASS  $Name" -ForegroundColor Green }
    else { $script:fail++; Write-Host "FAIL  $Name  $Detail" -ForegroundColor Red }
}

function Login() {
    $cap = (Call GET "authentication/captcha").body
    if (-not $cap.isSuccess) { throw "captcha failed" }
    if ($CaptchaFromRedis) {
        $value = & redis-cli hget ("admin-panel:admin-panel:captcha:" + $cap.data.token.Replace("-", "")) data
    } else {
        $png = Join-Path ([IO.Path]::GetTempPath()) "panel-captcha.png"
        [IO.File]::WriteAllBytes($png, [Convert]::FromBase64String($cap.data.image))
        Write-Host "Captcha image: $png"
        $value = Read-Host "Captcha"
    }
    $r = Call POST "authentication/login" @{ userName = $UserName; password = $Password; captchaToken = $cap.data.token; captchaValue = $value }
    if ($r.status -ne 200) { throw "login failed: $($r.status) $($r.error)" }
    $tracker = $r.body.data.otpTracker
    if (-not $OtpCode) { $OtpCode = Read-Host "SMS code (TestMode: 123456)" }
    $o = Call POST "authentication/login/otp" @{ otpTracker = $tracker; code = $OtpCode }
    if ($o.status -ne 200) { throw "otp failed: $($o.status) $($o.error)" }
    # رمز موقت: بعد از کد درست، همان otpTracker با رمز جدید به login/change-password می‌رود و نشست همان‌جا باز می‌شود.
    if ($o.body.data.mustChangePassword) {
        if (-not $NewPassword) { $NewPassword = Read-Host "New password" }
        $o = Call POST "authentication/login/change-password" @{ otpTracker = $tracker; newPassword = $NewPassword }
        if ($o.status -ne 200) { throw "change-password failed: $($o.status) $($o.error)" }
    }
    # login/otp فقط کوکی می‌دهد (بدون توکن در body)
    return [regex]::Match($o.cookies, '__Host-AdminPanel\.Sid=([^;,\s]+)').Groups[1].Value
}

if (-not $SessionId) {
    if (-not $UserName -or -not $Password) { throw "Give -SessionId, or -UserName and -Password." }
    $SessionId = Login
    if (-not $SessionId) { throw "login/otp did not set the session cookie." }
}
# فقط GET می‌فرستیم، پس X-CSRF-Token لازم نیست.
$headers.Cookie = "__Host-AdminPanel.Sid=$SessionId"

# 1) نشست تازه کار می‌کند
$me = Call GET "panel-access/me"
Check "1) me after login = 200" ($me.status -eq 200) "got $($me.status) $($me.error)"
if ($me.status -ne 200) { Write-Host "Session does not work at all; stopping." -ForegroundColor Red; exit 1 }

# 2) فعالیت منظم نشست را زنده نگه می‌دارد
$keepAliveTotal = $IdleMinutes * 60 + $KeepAliveSeconds * 2
$elapsed = 0; $allOk = $true
while ($elapsed -lt $keepAliveTotal) {
    Start-Sleep -Seconds $KeepAliveSeconds
    $elapsed += $KeepAliveSeconds
    $r = Call GET "panel-access/me"
    Write-Host ("   keep-alive after {0,4}s -> {1}" -f $elapsed, $r.status)
    if ($r.status -ne 200) { $allOk = $false; break }
}
Check "2) active session stays open for $keepAliveTotal s (> idle $IdleMinutes min)" $allOk

# 3) بیکاری → 401
$idleSeconds = $IdleMinutes * 60 + $TouchSlackSeconds
Write-Host "   idle for $idleSeconds s ..."
Start-Sleep -Seconds $idleSeconds
$r = Call GET "panel-access/me"
Check "3) me after $idleSeconds s idle = 401" ($r.status -eq 401) "got $($r.status)"
Check "3b) error code is Session-Invalid" ("$($r.error)" -match "Session-Invalid") "$($r.error)"

# 4) دوباره باز نمی‌شود
$r = Call GET "panel-access/me"
Check "4) next request is still 401" ($r.status -eq 401) "got $($r.status)"

Write-Host ""
Write-Host "Passed: $script:pass  Failed: $script:fail"
Write-Host "SecurityEvent: type SessionRevoked, Reason 'IdleTimeout: 1 session(s)' باید در GET api/v1/security-events دیده شود."
if ($script:fail -gt 0) { exit 1 }
