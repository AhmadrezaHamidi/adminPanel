<#
  تست End-to-End صفحهٔ «دانلود قرارداد تسهیلات»: ورود واقعی هر کاربر به BackOfficeIdentity (کپچا → رمز → تغییر رمز موقت → پیامک)
  و صدا زدن سرویس قرارداد با همان نشست (کوکی، مثل مرورگر؛ توکنی وجود ندارد). اول
  BackOfficeIdentityMicroservice/scripts/powershell/New-PanelRolesAndUsers.ps1 را اجرا کنید.

    از طریق Kong (/gateway/adminpanel و /gateway/facility-contracts):
      .\Test-FacilityContractsE2E.ps1 -GatewayUrl http://localhost:8000 -CaptchaFromRedis -OtpCode 123456
    مستقیم به سرویس‌ها:
      .\Test-FacilityContractsE2E.ps1 -BackOfficeIdentityUrl http://localhost:7095 -ContractsUrl http://localhost:7200 -CaptchaFromRedis -OtpCode 123456

  بدون -CaptchaFromRedis کپچا و کد پیامک را برای هر کاربر می‌پرسد.
  انتظارها از روی دادهٔ خود سرویس (فهرست کامل کاربر سراسری) حساب می‌شوند، پس با دادهٔ mock یا واقعی کار می‌کند.
#>
param(
    [string]$GatewayUrl,
    [Alias("AdminPanelUrl")]   # old name, still accepted
    [string]$BackOfficeIdentityUrl = "http://localhost:7095",
    [string]$ContractsUrl = "http://localhost:7200",
    [string]$TempPassword = "Temp1234ab",
    [string]$NewPassword = "Strong1234x",
    [string]$OtpCode,
    [switch]$CaptchaFromRedis
)
$ErrorActionPreference = "Stop"
if ($GatewayUrl) {
    $BackOfficeIdentityUrl = $GatewayUrl.TrimEnd('/') + "/gateway/adminpanel"
    $ContractsUrl = $GatewayUrl.TrimEnd('/') + "/gateway/facility-contracts"
}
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
    $api = $BackOfficeIdentityUrl.TrimEnd('/') + "/api/v1/authentication"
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

$me = $BackOfficeIdentityUrl.TrimEnd('/') + "/api/v1/panel-access/me"
$fc = $ContractsUrl.TrimEnd('/') + "/api/v1/facility-contracts"
$tmp = [IO.Path]::GetTempPath()
function List([string]$Query, [string]$UserAgent, $Auth) { Send GET "$($fc)?pageSize=100&$Query" $UserAgent $Auth }

Check "no session -> 401" ((Send GET $fc "e2e" $null).status -eq 401)
Check "bad session -> 401" ((Send GET $fc "e2e" @{ cookie = "__Host-AdminPanel.Sid=not-a-session"; csrf = "x" }).status -eq 401)

# همهٔ داده از دید کاربر سراسری؛ انتظارهای بقیه از همین حساب می‌شود.
$superUa = "E2E-Test/super.panel"
$superAuth = Login "super.panel" $superUa
$all = @((List "" $superUa $superAuth).json.items)
Check "super.panel: sees every contract" ($all.Count -gt 0) "count=$($all.Count)"
$sample = $all[0]
$person = ($all | Group-Object nationalCode | Sort-Object Count -Descending | Select-Object -First 1).Name
$personRows = @($all | Where-Object { $_.nationalCode -eq $person })

# هر فیلتر به‌تنهایی و ترکیبی
foreach ($f in @(
    @{ q = "facilityType=$($sample.facilityTypeCode)"; n = @($all | Where-Object { $_.facilityTypeCode -eq $sample.facilityTypeCode }).Count },
    @{ q = "branchCode=$($sample.branchCode)";         n = @($all | Where-Object { $_.branchCode -eq $sample.branchCode }).Count },
    @{ q = "nationalCode=$person";                     n = $personRows.Count },
    @{ q = "mobile=$($sample.mobile)";                 n = @($all | Where-Object { $_.mobile -eq $sample.mobile }).Count },
    @{ q = "facilityNumber=$($sample.facilityNumber)"; n = 1 },
    @{ q = "nationalCode=$person&facilityType=$($personRows[0].facilityTypeCode)"; n = @($personRows | Where-Object { $_.facilityTypeCode -eq $personRows[0].facilityTypeCode }).Count }
)) {
    $r = List $f.q $superUa $superAuth
    Check "filter $($f.q) = $($f.n)" ($r.json.total -eq $f.n) "total=$($r.json.total)"
}
$row = (List "facilityNumber=$($sample.facilityNumber)" $superUa $superAuth).json.items[0]
Check "row has all page columns" (($row.nationalCode -and $row.mobile -and $row.firstName -and $row.lastName -and $row.facilityNumber -and $row.facilityTypeTitle -and $row.branchName -and $row.branchCode -and $row.amount -and $row.contractNumber) -ne $null)
$p2 = Send GET "$($fc)?page=2&pageSize=5" $superUa $superAuth
Check "paging page=2 pageSize=5" ($p2.json.page -eq 2 -and @($p2.json.items).Count -eq [Math]::Min(5, [Math]::Max(0, $all.Count - 5)))

$cases = @(
    @{ user = "super.panel";    branch = $null },
    @{ user = "admin.user1";    branch = $null },
    @{ user = "digital.user1";  branch = $null },
    @{ user = "branch001.user"; branch = "001" }
)
$foreignRow = $all | Where-Object { $_.branchCode -ne "001" } | Select-Object -First 1
$ownRow = $all | Where-Object { $_.branchCode -eq "001" } | Select-Object -First 1
$branchCount = @($all | Select-Object -ExpandProperty branchCode -Unique).Count

foreach ($c in $cases) {
    $ua = "E2E-Test/$($c.user)"
    Write-Host "--- $($c.user)" -ForegroundColor Cyan
    $auth = if ($c.user -eq "super.panel") { $superAuth } else { Login $c.user $ua }
    $visible = if ($c.branch) { @($all | Where-Object { $_.branchCode -eq $c.branch }) } else { $all }

    $bearer = try { [int](Invoke-WebRequest -Uri $me -UserAgent $ua -Headers @{ Authorization = "Bearer $($auth.sid)" } -UseBasicParsing).StatusCode }
              catch { [int]$_.Exception.Response.StatusCode }
    Check "$($c.user): Bearer header is ignored (session cookie only)" ($bearer -eq 401) "got $bearer"

    $access = (Send GET $me $ua $auth).json.data
    $expectedScope = if ($c.branch) { 1 } else { 0 }
    Check "$($c.user): BackOfficeIdentity scope" (($access.scopeType -eq $expectedScope -or $access.scopeType -eq @("Global", "Branch")[$expectedScope]) -and $access.scopeId -eq $c.branch) "scopeType=$($access.scopeType) scopeId=$($access.scopeId)"

    $list = List "" $ua $auth
    Check "$($c.user): list total = $($visible.Count)" ($list.status -eq 200 -and $list.json.total -eq $visible.Count) "status=$($list.status) total=$($list.json.total)"
    Check "$($c.user): every row in scope" (-not $c.branch -or -not (@($list.json.items) | Where-Object { $_.branchCode -ne $c.branch }))

    $other = List "branchCode=$($foreignRow.branchCode)" $ua $auth
    $expectedOther = if ($c.branch) { 0 } else { @($all | Where-Object { $_.branchCode -eq $foreignRow.branchCode }).Count }
    Check "$($c.user): filter other branch = $expectedOther" ($other.json.total -eq $expectedOther) "total=$($other.json.total)"

    $branches = Send GET "$fc/branches" $ua $auth
    $expectedBranches = if ($c.branch) { 1 } else { $branchCount }
    Check "$($c.user): branch filter has $expectedBranches" (@($branches.json).Count -eq $expectedBranches) "count=$(@($branches.json).Count)"

    $types = Send GET "$fc/facility-types" $ua $auth
    Check "$($c.user): facility types" (@($types.json).Count -gt 0)

    $own = Send GET "$fc/$($ownRow.id)/file" $ua $auth $null (Join-Path $tmp "own.pdf")
    Check "$($c.user): download branch-001 contract" ($own.status -eq 200)

    $foreign = Send GET "$fc/$($foreignRow.id)/file" $ua $auth
    $expectedForeign = if ($c.branch) { 404 } else { 200 }
    Check "$($c.user): contract of branch $($foreignRow.branchCode) -> $expectedForeign" ($foreign.status -eq $expectedForeign) "status=$($foreign.status)"

    $zipPath = Join-Path $tmp "contracts-$($c.user).zip"
    $zip = Send GET "$fc/archive?nationalCode=$person" $ua $auth $null $zipPath
    $expectedZip = @($personRows | Where-Object { -not $c.branch -or $_.branchCode -eq $c.branch }).Count
    $entries = 0
    if ($zip.status -eq 200) {
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $z = [IO.Compression.ZipFile]::OpenRead($zipPath); $entries = $z.Entries.Count; $z.Dispose()
    }
    Check "$($c.user): archive of $person has $expectedZip files" ($entries -eq $expectedZip) "entries=$entries status=$($zip.status)"
    Check "$($c.user): archive without national code -> 400" ((Send GET "$fc/archive" $ua $auth).status -eq 400)
}

Write-Host ""
Write-Host "Passed: $script:passed  Failed: $script:failed" -ForegroundColor $(if ($script:failed) { "Red" } else { "Green" })
if ($script:failed) { exit 1 }
