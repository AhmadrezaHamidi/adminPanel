<#
  تست Kong (gateway/kong/kong.yml) از بیرون: مسیرهای /gateway/<نام-سرویس>/...، هدرهای امنیتی، CORS، سقف حجم و
  محدودیت درخواست مراحل ورود. PowerShell 5.1 و 7 سازگار. به ورود نیاز ندارد.

    .\Test-KongGateway.ps1 -GatewayUrl http://localhost:8000 -AllowedOrigin http://localhost:5173

  -SkipRateLimit: آخرین تست (بیش از ۶۰ درخواست ورود در یک دقیقه) را نزن؛ آن تست IP شما را تا یک دقیقه روی مراحل ورود می‌بندد.
#>
param(
    [string]$GatewayUrl = "http://localhost:8000",
    [string]$AllowedOrigin = "http://localhost:5173",
    [switch]$SkipRateLimit
)
$ErrorActionPreference = "Stop"
$gw = $GatewayUrl.TrimEnd('/')
$script:passed = 0
$script:failed = 0

function Send([string]$Method, [string]$Path, [hashtable]$Headers = @{}, [byte[]]$Body = $null) {
    $req = @{ Method = $Method; Uri = "$gw$Path"; Headers = $Headers; UseBasicParsing = $true }
    if ($Body) { $req.Body = $Body; $req.ContentType = "application/json" }
    try { $r = Invoke-WebRequest @req; return [pscustomobject]@{ status = [int]$r.StatusCode; headers = $r.Headers } }
    catch {
        if (-not $_.Exception.Response) { throw }
        $resp = $_.Exception.Response
        $h = @{}
        foreach ($k in $resp.Headers) { if ($k -is [string]) { $h[$k] = $resp.Headers[$k] } else { $h[$k.Key] = ($k.Value -join ",") } }
        return [pscustomobject]@{ status = [int]$resp.StatusCode; headers = $h }
    }
}

function Header($r, [string]$Name) {
    foreach ($k in @($r.headers.Keys)) { if ($k -ieq $Name) { return (@($r.headers[$k]) -join ",") } }
    return $null
}

function Check([string]$Name, [bool]$Ok, [string]$Detail = "") {
    if ($Ok) { $script:passed++; Write-Host "PASS  $Name" -ForegroundColor Green }
    else { $script:failed++; Write-Host "FAIL  $Name  $Detail" -ForegroundColor Red }
}

# 1) مسیرها: هر سرویس فقط با پیشوند خودش
$r = Send GET "/gateway/adminpanel/api/v1/authentication/captcha"
Check "adminpanel captcha -> 200" ($r.status -eq 200) "got $($r.status)"
$r = Send GET "/gateway/adminpanel/api/v1/roles"
Check "adminpanel roles without login -> 401 (reached the service)" ($r.status -eq 401) "got $($r.status)"
$r = Send GET "/gateway/facility-contracts/api/v1/facility-contracts"
Check "facility-contracts without login -> 401 (reached the service)" ($r.status -eq 401) "got $($r.status)"
$r = Send GET "/gateway/facility-contracts/api/v1/facility-contracts/c-1/file"
Check "facility-contracts file route without login -> 401" ($r.status -eq 401) "got $($r.status)"
$r = Send GET "/gateway/resource-sample/api/v1/me"
Check "resource-sample without login -> 401 (reached the service)" ($r.status -eq 401) "got $($r.status)"
$r = Send GET "/api/v1/roles"
Check "old path without /gateway prefix -> 404" ($r.status -eq 404) "got $($r.status)"
$r = Send GET "/gateway/unknown/api/v1/roles"
Check "unknown microservice -> 404" ($r.status -eq 404) "got $($r.status)"

# 2) هدرهای امنیتی و حذف Server
$r = Send GET "/gateway/adminpanel/api/v1/authentication/captcha"
Check "no Server header" (-not (Header $r "Server")) (Header $r "Server")
Check "no X-Powered-By header" (-not (Header $r "X-Powered-By"))
Check "no Via / X-Kong-* headers" (-not (Header $r "Via") -and -not (@($r.headers.Keys) | Where-Object { $_ -like "X-Kong-*" }))
Check "X-Content-Type-Options: nosniff" ((Header $r "X-Content-Type-Options") -eq "nosniff") (Header $r "X-Content-Type-Options")
Check "X-Frame-Options: DENY" ((Header $r "X-Frame-Options") -eq "DENY")
Check "Strict-Transport-Security" ((Header $r "Strict-Transport-Security") -like "max-age=*")
Check "Content-Security-Policy" ((Header $r "Content-Security-Policy") -like "default-src 'none'*")
Check "Cache-Control: no-store" ((Header $r "Cache-Control") -like "*no-store*") (Header $r "Cache-Control")
Check "X-Correlation-ID returned" ([bool](Header $r "X-Correlation-ID"))
Check "rate-limit counters hidden" (-not (@($r.headers.Keys) | Where-Object { $_ -like "X-RateLimit-*" -or $_ -like "RateLimit-*" }))

# 3) CORS
$pre = @{ Origin = $AllowedOrigin; "Access-Control-Request-Method" = "POST"; "Access-Control-Request-Headers" = "content-type" }
$r = Send OPTIONS "/gateway/adminpanel/api/v1/authentication/login" $pre
Check "CORS preflight from allowed origin" (($r.status -eq 200 -or $r.status -eq 204) -and (Header $r "Access-Control-Allow-Origin") -eq $AllowedOrigin) "got $($r.status) $(Header $r 'Access-Control-Allow-Origin')"
Check "CORS allows credentials" ((Header $r "Access-Control-Allow-Credentials") -eq "true")
$pre["Access-Control-Request-Headers"] = "content-type,x-csrf-token"
$r = Send OPTIONS "/gateway/adminpanel/api/v1/roles" $pre
Check "CORS allows the X-CSRF-Token header (session cookies)" ((Header $r "Access-Control-Allow-Headers") -match "X-CSRF-Token") (Header $r "Access-Control-Allow-Headers")
$pre.Origin = "https://evil.example"
$r = Send OPTIONS "/gateway/adminpanel/api/v1/authentication/login" $pre
Check "CORS preflight from other origin not allowed" ((Header $r "Access-Control-Allow-Origin") -ne "https://evil.example") (Header $r "Access-Control-Allow-Origin")

# 4) سقف حجم درخواست (۱ مگابایت)
$big = [Text.Encoding]::UTF8.GetBytes('{"x":"' + ("a" * (1024 * 1024 + 10)) + '"}')
$r = Send POST "/gateway/adminpanel/api/v1/roles" @{} $big
Check "body over 1 MB -> 413" ($r.status -eq 413) "got $($r.status)"

# 5) محدودیت مراحل ورود برای هر IP (۶۰ در دقیقه)، با حروف بزرگ هم
if (-not $SkipRateLimit) {
    $got429 = $false
    for ($i = 1; $i -le 70; $i++) {
        $path = if ($i % 2) { "/gateway/adminpanel/api/v1/authentication/captcha" } else { "/gateway/AdminPanel/api/v1/Authentication/Captcha" }
        $r = Send GET $path
        if ($r.status -eq 429) { $got429 = $true; break }
    }
    Check "login steps limited per IP (429 before 70 calls, mixed case counted together)" $got429 "429 after $i calls"
    $r = Send GET "/gateway/adminpanel/api/v1/roles"
    Check "other BackOfficeIdentity routes still open while login is limited" ($r.status -eq 401) "got $($r.status)"
}

Write-Host ""
Write-Host "Passed: $script:passed  Failed: $script:failed"
if ($script:failed -gt 0) { exit 1 }
