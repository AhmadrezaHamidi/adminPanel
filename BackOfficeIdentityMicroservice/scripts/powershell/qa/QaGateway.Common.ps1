<#
  کمک‌تابع‌های مشترک تست QA از طریق Kong (dot-source شود). PowerShell 5.1 و 7 سازگار.
  همهٔ درخواست‌ها با HttpClient فرستاده می‌شوند: خطای 4xx/5xx استثنا نمی‌شود، کوکی Secure دستی در هدر Cookie
  فرستاده می‌شود (روی http مثل مرورگر روی https)، redirect و proxy خاموش است.

  نتیجهٔ هر سناریو با Check در $script:QaResults جمع می‌شود و Save-QaResults آن را JSON می‌کند (برای گزارش).
  سقف‌های Kong (در هر دقیقه برای هر IP): ورود 60، نوشتن BackOfficeIdentity 60، خواندن 300، دانلود قرارداد 30.
  Wait-QaBudget پیش از رسیدن به سقف تا دقیقهٔ بعد صبر می‌کند تا تست‌های غیر rate-limit با 429 خراب نشوند.
#>

Add-Type -AssemblyName System.Net.Http

$script:QaResults = New-Object System.Collections.ArrayList
$script:QaArea = "general"
$script:QaRetries429 = 0
$script:QaBudget = @{}
$script:QaLimits = @{ login = 45; write = 56; read = 290; download = 27 }

$handler = New-Object System.Net.Http.HttpClientHandler
$handler.UseCookies = $false
$handler.AllowAutoRedirect = $false
$handler.UseProxy = $false
$script:Http = New-Object System.Net.Http.HttpClient($handler)
$script:Http.Timeout = [TimeSpan]::FromSeconds(130)

function Set-QaArea([string]$Area) { $script:QaArea = $Area; Write-Host ""; Write-Host "== $Area" -ForegroundColor Cyan }

function Check([string]$Id, [string]$Name, [bool]$Ok, [string]$Detail = "", [string]$Severity = "") {
    [void]$script:QaResults.Add([pscustomobject]@{ id = $Id; area = $script:QaArea; name = $Name; pass = $Ok; detail = $Detail; severity = $Severity })
    if ($Ok) { Write-Host "PASS  [$Id] $Name" -ForegroundColor Green }
    else { Write-Host "FAIL  [$Id] $Name  $Detail" -ForegroundColor Red }
}

function Note([string]$Id, [string]$Name, [string]$Detail) {
    [void]$script:QaResults.Add([pscustomobject]@{ id = $Id; area = $script:QaArea; name = $Name; pass = $null; detail = $Detail; severity = "info" })
    Write-Host "INFO  [$Id] $Name  $Detail" -ForegroundColor Yellow
}

function Save-QaResults([string]$Path) {
    $script:QaResults | ConvertTo-Json -Depth 4 | Set-Content -Path $Path -Encoding UTF8
    $p = @($script:QaResults | Where-Object { $_.pass -eq $true }).Count
    $f = @($script:QaResults | Where-Object { $_.pass -eq $false }).Count
    Write-Host ""
    Write-Host "429 outside rate-limit tests (waited and repeated): $script:QaRetries429"
    Write-Host "Passed: $p  Failed: $f  (results: $Path)"
    return $f
}

# کلاس مسیر در Kong، برای شمارش سقف همان مسیر
function RouteClass([string]$Method, [string]$Path) {
    if ($Path -match '(?i)^/gateway/adminpanel/api/v1/authentication/(login|login/otp|login/otp/resend|login/change-password|captcha)/?$') { return "login" }
    if ($Path -match '(?i)^/gateway/facility-contracts/api/v1/facility-contracts/([^/]+/file|archive)/?$') { return "download" }
    if ($Path -match '(?i)^/gateway/adminpanel/' -and $Method -notin @("GET", "HEAD")) { return "write" }
    return "read"
}

function Wait-QaBudget([string]$Class, [int]$Need = 1) {
    $minute = [DateTime]::UtcNow.ToString("yyyyMMddHHmm")
    $key = "$Class|$minute"
    $used = [int]$script:QaBudget[$key]
    if ($used + $Need -gt $script:QaLimits[$Class]) {
        $wait = 61 - [DateTime]::UtcNow.Second
        Write-Host "      (pacing: $Class budget used, waiting $wait s for the next Kong window)" -ForegroundColor DarkGray
        Start-Sleep -Seconds $wait
        $minute = [DateTime]::UtcNow.ToString("yyyyMMddHHmm")
        $key = "$Class|$minute"
        $used = [int]$script:QaBudget[$key]
    }
    $script:QaBudget[$key] = $used + $Need
}

function New-QaRequest([string]$Method, [string]$Path, $Session, $Body, [hashtable]$Headers, [string]$UserAgent, [switch]$NoCsrf, [string]$RawBody, [string]$ContentType) {
    $msg = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::new($Method), "$($script:Gateway)$Path")
    $ua = if ($UserAgent) { $UserAgent } elseif ($Session -and $Session.ua) { $Session.ua } else { $script:DefaultUa }
    [void]$msg.Headers.TryAddWithoutValidation("User-Agent", $ua)
    [void]$msg.Headers.TryAddWithoutValidation("X-Client-User-Agent", $ua)
    if ($Session) {
        [void]$msg.Headers.TryAddWithoutValidation("Cookie", $Session.cookie)
        if (-not $NoCsrf) { [void]$msg.Headers.TryAddWithoutValidation("X-CSRF-Token", $Session.csrf) }
    }
    if ($Headers) { foreach ($k in $Headers.Keys) { [void]$msg.Headers.Remove($k); [void]$msg.Headers.TryAddWithoutValidation($k, [string]$Headers[$k]) } }
    $ct = if ($ContentType) { $ContentType } else { "application/json" }
    if ($RawBody -ne $null -and $RawBody -ne "") {
        $msg.Content = New-Object System.Net.Http.StringContent($RawBody, [Text.Encoding]::UTF8)
        $msg.Content.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse($ct)
    } elseif ($Body -ne $null) {
        $json = $Body | ConvertTo-Json -Depth 8 -Compress
        $msg.Content = New-Object System.Net.Http.StringContent($json, [Text.Encoding]::UTF8)
        $msg.Content.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse($ct)
    }
    return $msg
}

function Read-QaResponse($resp, [double]$Ms) {
    $headers = @{}
    foreach ($h in $resp.Headers) { $headers[$h.Key] = ($h.Value -join "`n") }
    if ($resp.Content) { foreach ($h in $resp.Content.Headers) { $headers[$h.Key] = ($h.Value -join "`n") } }
    $bytes = $resp.Content.ReadAsByteArrayAsync().Result
    $ctype = [string]$headers["Content-Type"]
    $text = $null; $json = $null
    if ($ctype -notmatch 'pdf|zip|octet') {
        $text = [Text.Encoding]::UTF8.GetString($bytes)
        if ($text -and $text.TrimStart().StartsWith("{") -or ($text -and $text.TrimStart().StartsWith("["))) { try { $json = $text | ConvertFrom-Json } catch { } }
    }
    return [pscustomobject]@{ status = [int]$resp.StatusCode; json = $json; text = $text; bytes = $bytes; headers = $headers; ms = [int]$Ms }
}

<#
  Send GET "/gateway/adminpanel/api/v1/roles" -Session $s
  -NoCsrf: بدون X-CSRF-Token؛ -NoPace: بدون صبر برای سقف Kong (تست rate limit)
#>
function Send([string]$Method, [string]$Path, $Session = $null, $Body = $null, [hashtable]$Headers = $null,
              [string]$UserAgent, [switch]$NoCsrf, [switch]$NoPace, [string]$RawBody, [string]$ContentType) {
    if (-not $NoPace) { Wait-QaBudget (RouteClass $Method $Path) }
    $msg = New-QaRequest $Method $Path $Session $Body $Headers $UserAgent -NoCsrf:$NoCsrf -RawBody $RawBody -ContentType $ContentType
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $resp = $script:Http.SendAsync($msg).Result
    $sw.Stop()
    $r = Read-QaResponse $resp $sw.Elapsed.TotalMilliseconds
    # A 429 outside the rate-limit tests comes from a window this run cannot see (an earlier suite, or the service's
    # own fixed window that does not start on the minute): wait once for a new window and repeat, and count it.
    if ($r.status -eq 429 -and -not $NoPace) {
        $script:QaRetries429++
        Write-Host "      (429 from $(if ($r.text -match 'TooManyRequests') { 'BackOfficeIdentity' } else { 'Kong' }) outside a rate-limit test: waiting 61 s and repeating once)" -ForegroundColor DarkGray
        Start-Sleep -Seconds 61
        $msg = New-QaRequest $Method $Path $Session $Body $Headers $UserAgent -NoCsrf:$NoCsrf -RawBody $RawBody -ContentType $ContentType
        $sw = [Diagnostics.Stopwatch]::StartNew()
        $resp = $script:Http.SendAsync($msg).Result
        $sw.Stop()
        $r = Read-QaResponse $resp $sw.Elapsed.TotalMilliseconds
    }
    return $r
}

# چند درخواست هم‌زمان (تست همروندی). $Requests: آرایه‌ای از hashtable با Method/Path/Session/Body
function Send-Parallel([object[]]$Requests) {
    $tasks = @()
    foreach ($r in $Requests) {
        if (-not $r.NoPace) { Wait-QaBudget (RouteClass $r.Method $r.Path) }
        $tasks += $script:Http.SendAsync((New-QaRequest $r.Method $r.Path $r.Session $r.Body $null $r.UserAgent))
    }
    [System.Threading.Tasks.Task]::WaitAll([System.Threading.Tasks.Task[]]$tasks)
    return @($tasks | ForEach-Object { Read-QaResponse $_.Result 0 })
}

function Header($r, [string]$Name) {
    foreach ($k in @($r.headers.Keys)) { if ($k -ieq $Name) { return [string]$r.headers[$k] } }
    return $null
}

function ErrCode($r) { if ($r.json -and $r.json.error) { return [string]$r.json.error.code } return "" }
function Brief($r) {
    $t = if ($r.text) { $r.text } else { "<$($r.bytes.Length) bytes>" }
    if ($t.Length -gt 220) { $t = $t.Substring(0, 220) + "..." }
    return "HTTP $($r.status) $t"
}

# ── login ────────────────────────────────────────────────────────────────────
$script:Ap = "/gateway/adminpanel/api/v1"

function Get-CaptchaAnswer([string]$Token) {
    $key = "admin-panel:admin-panel:captcha:" + $Token.Replace("-", "")
    if ($script:RedisContainer) { return (& docker exec $script:RedisContainer redis-cli hget $key data) }
    return (& $script:RedisCli -h $script:RedisHost -p $script:RedisPort hget $key data)
}

function New-Captcha([string]$UserAgent) {
    $cap = Send GET "$($script:Ap)/authentication/captcha" -UserAgent $UserAgent
    if ($cap.status -ne 200) { throw "captcha failed: $(Brief $cap)" }
    return [pscustomobject]@{ token = $cap.json.data.token; value = (Get-CaptchaAnswer $cap.json.data.token); raw = $cap }
}

function Step-Login([string]$UserName, [string]$Password, [string]$UserAgent) {
    $cap = New-Captcha $UserAgent
    return Send POST "$($script:Ap)/authentication/login" -UserAgent $UserAgent -Body @{ userName = $UserName; password = $Password; captchaToken = $cap.token; captchaValue = $cap.value }
}

function SessionFrom($r, [string]$UserAgent) {
    $raw = Header $r "Set-Cookie"
    $sid = [regex]::Match([string]$raw, '__Host-AdminPanel\.Sid=([^;,\s]+)').Groups[1].Value
    $csrf = [regex]::Match([string]$raw, '__Host-AdminPanel\.Csrf=([^;,\s]+)').Groups[1].Value
    if (-not $sid) { return $null }
    return [pscustomobject]@{ cookie = "__Host-AdminPanel.Sid=$sid; __Host-AdminPanel.Csrf=$csrf"; csrf = $csrf; sid = $sid; ua = $UserAgent; setCookie = $raw }
}

<# ورود کامل؛ اگر رمز موقت باشد آن را به NewPassword عوض می‌کند. خروجی: نشست یا throw #>
function Login-Panel([string]$UserName, [string]$Password, [string]$NewPassword, [string]$UserAgent) {
    if (-not $UserAgent) { $UserAgent = "QA-$UserName/1.0" }
    $l = Step-Login $UserName $Password $UserAgent
    if (-not ($l.json -and $l.json.isSuccess)) { throw "login $UserName failed: $(Brief $l)" }
    $tracker = $l.json.data.otpTracker
    if ($l.json.data.mustChangePassword) {
        if (-not $NewPassword) { throw "$UserName must change password; give NewPassword" }
        $c = Send POST "$($script:Ap)/authentication/login/change-password" -UserAgent $UserAgent -Body @{ otpTracker = $tracker; newPassword = $NewPassword }
        if (-not $c.json.isSuccess) { throw "change-password $UserName failed: $(Brief $c)" }
    }
    $o = Send POST "$($script:Ap)/authentication/login/otp" -UserAgent $UserAgent -Body @{ otpTracker = $tracker; code = $script:OtpCode }
    $s = SessionFrom $o $UserAgent
    if (-not $s) { throw "otp $UserName failed: $(Brief $o)" }
    return $s
}

# ── test data ────────────────────────────────────────────────────────────────
function New-NationalCode {
    do {
        $d = @(1..9 | ForEach-Object { Get-Random -Minimum 0 -Maximum 10 })
    } while (($d | Select-Object -Unique).Count -eq 1)
    $sum = 0; for ($i = 0; $i -lt 9; $i++) { $sum += $d[$i] * (10 - $i) }
    $r = $sum % 11; $check = if ($r -lt 2) { $r } else { 11 - $r }
    return (($d -join "") + $check)
}
function New-Mobile { return "0912" + (Get-Random -Minimum 1000000 -Maximum 9999999) }
