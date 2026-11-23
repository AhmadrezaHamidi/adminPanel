# Runs every pentest and QA test script one after another, checks PASS/FAIL and prints one summary table.
# Works on Windows PowerShell 5.1 and PowerShell 7. Output is English only.
#
# Folder layout (as in the zip):
#   Run-AllTests.ps1
#   pentest-fixes\PentestCommon.ps1, Test-*.ps1, Set-Password.ps1
#   qa-tests\QaCommon.ps1, Test-QA*.ps1
#
# Defaults: admin Admin / Admin@123, test user pentestqa1 / PtUser#2026a (created automatically if missing,
# its password is reset at the start of every password test). Admin's password is never changed.
#
# Usage (Identity must run as Development for -CaptchaBypass; without it you type a captcha for EVERY login, about 40):
#   powershell -ExecutionPolicy Bypass -File .\Run-AllTests.ps1 -CaptchaBypass <Captcha:DevBypass value>
#   .\Run-AllTests.ps1 -CaptchaBypass <value> -IdentityUrl https://<identity> -FacilityUrl https://<facility> -SkipCertificateCheck
#   .\Run-AllTests.ps1 -CaptchaBypass <value> -Only Test-CookieFlags,Test-QA3-LoginMessage
# Options:
#   -IncludeCaptchaTest   also Test-Captcha (needs the REAL captcha, you type it 3 times)
#   -CompanyId <id>       also Test-QA4-CancelContract (dry run unless -RunQaChanges)
#   -RunQaChanges         QA4/QA6/QA8 really send the cancel/reject/approve (-Yes); otherwise they only do a dry run
#   -Password <pwd>       current Admin password (same as -AdminPassword), default Admin@123
#   -SkipRateLimitTests   skip Test-UserRateLimit and Test-LoginRateLimit (they block the user for 1-5 minutes)
#   -PauseSeconds <n>     pause between scripts, default 3
#   -Wait429Seconds <n>   on HTTP 429 wait n seconds and run that test once more; default 0 = stop at the first 429
# Notes:
#   - Test-ConcurrentLogin and the logins log Admin out of other places (Login:MaxSessions = 1), e.g. your browser.
#   - Each test also saves its own CSV; this runner saves Report-AllTests-<date>.csv next to itself.

param(
    [string]$IdentityUrl = "http://localhost:5005",
    [string]$FacilityUrl = "http://localhost:55454",
    [string]$FrontendUrl = "",
    [string]$AdminUser = "Admin",
    [Alias("Password")][string]$AdminPassword = "Admin@123",
    [string]$TestUser = "pentestqa1",
    [Alias("TestPassword")][string]$TestUserPassword = "PtUser#2026a",
    [string]$CaptchaBypass = "",
    [long]$CompanyId = 0,
    [string[]]$Only = @(),
    [switch]$IncludeCaptchaTest,
    [switch]$RunQaChanges,
    [switch]$SkipRateLimitTests,
    [switch]$SkipCertificateCheck,
    [int]$PauseSeconds = 3,
    [int]$Wait429Seconds = 0   # >0: on HTTP 429 wait this long and run the test once more
)

$ErrorActionPreference = "Continue"   # one broken test must never stop the run
$root = $PSScriptRoot
$pentest = Join-Path $root "pentest-fixes"
$qa = Join-Path $root "qa-tests"

if (-not $CaptchaBypass) {
    Write-Host "No -CaptchaBypass: you will type a captcha for every login (about 40). Press Ctrl+C to stop and pass -CaptchaBypass." -ForegroundColor Yellow
}

# ---- Preflight: right files in the right folders, and the admin login works (else stop before locking the user) ----
$preflight = @(
    @{ File = (Join-Path $pentest "PentestCommon.ps1"); Must = "function New-PtClient" },
    @{ File = (Join-Path $qa "QaCommon.ps1");          Must = "function Connect-Qa" }
)
foreach ($c in $preflight) {
    if (-not (Test-Path $c.File)) { Write-Host "STOP: missing $($c.File)" -ForegroundColor Red; exit 2 }
    $text = [System.IO.File]::ReadAllText($c.File)
    if ($text -notmatch [regex]::Escape($c.Must)) {
        Write-Host "STOP: $($c.File) has the wrong content (no '$($c.Must)'). Replace it with the file from the zip/PR, do not copy-paste." -ForegroundColor Red
        exit 2
    }
}

Add-Type -AssemblyName System.Net.Http
$pfHandler = New-Object System.Net.Http.HttpClientHandler
if ($SkipCertificateCheck) { $pfHandler.ServerCertificateCustomValidationCallback = { $true } }
$pfClient = New-Object System.Net.Http.HttpClient($pfHandler)
$pfClient.Timeout = [TimeSpan]::FromSeconds(30)
function Invoke-PreflightLogin([string]$captchaToken, [string]$captchaValue) {
    $body = @{ username = $AdminUser; password = $AdminPassword; captchaToken = $captchaToken; captchaValue = $captchaValue } | ConvertTo-Json
    $req = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Post, ($IdentityUrl.TrimEnd('/') + "/Authentication/Login"))
    $req.Headers.Add("x-api-version", "2")
    $req.Content = New-Object System.Net.Http.StringContent($body, [System.Text.Encoding]::UTF8, "application/json")
    try {
        $res = $pfClient.SendAsync($req).GetAwaiter().GetResult()
        $txt = $res.Content.ReadAsStringAsync().GetAwaiter().GetResult()
    } catch { return [pscustomobject]@{ Ok = $false; Text = "no connection to ${IdentityUrl}: $($_.Exception.GetBaseException().Message)"; Code = "" } }
    $json = $null; try { $json = $txt | ConvertFrom-Json } catch { }
    $ok = $json -and $json.data -and $json.data.PSObject.Properties["token"] -and $json.data.token
    $code = if ($json) { "$($json.statusCode)" } else { "" }
    $msg = if ($json -and $json.message) { "$($json.message)" } else { $txt }
    $tok = if ($ok) { "$($json.data.token)" } else { "" }
    return [pscustomobject]@{ Ok = [bool]$ok; Text = "HTTP $([int]$res.StatusCode) statusCode=$code $msg"; Code = $code; Http = [int]$res.StatusCode; Token = $tok }
}
function Show-429Help {
    Write-Host ""
    Write-Host "HTTP 429 = Identity's IP rate limit (IpRateLimiting) blocked this PC after too many logins." -ForegroundColor Yellow
    Write-Host "Do one of these, then run again:" -ForegroundColor Yellow
    Write-Host "  1) restart Identity (the counters are in memory), or wait up to 10 minutes (rule post:/Authentication/Login = 20 per 10m)"
    Write-Host '  2) Development only: in Identity appsettings.Development.json, IpRateLimiting -> "IpWhitelist": ["127.0.0.1", "::1"]'
    Write-Host "     (or set Limit of post:/Authentication/Login to 200), restart Identity, and undo it after the tests"
}
Write-Host "Preflight: login as '$AdminUser' ..." -ForegroundColor Cyan
if ($CaptchaBypass) {
    $pf = Invoke-PreflightLogin ([guid]::NewGuid().ToString()) $CaptchaBypass
}
else {
    $gen = New-Object System.Net.Http.HttpRequestMessage([System.Net.Http.HttpMethod]::Get, ($IdentityUrl.TrimEnd('/') + "/Authentication/Generate"))
    $gen.Headers.Add("x-api-version", "2")
    $g = $null
    try { $g = $pfClient.SendAsync($gen).GetAwaiter().GetResult().Content.ReadAsStringAsync().GetAwaiter().GetResult() | ConvertFrom-Json } catch { }
    if (-not $g -or -not $g.data) { Write-Host "STOP: captcha request to $IdentityUrl failed." -ForegroundColor Red; exit 2 }
    $png = Join-Path ([System.IO.Path]::GetTempPath()) "preflight-captcha.png"
    [System.IO.File]::WriteAllBytes($png, [Convert]::FromBase64String($g.data.base64Image))
    try { Start-Process $png } catch { }
    $pf = Invoke-PreflightLogin "$($g.data.token)" (Read-Host "Captcha digits from $png")
}
if (-not $pf.Ok) {
    Write-Host "STOP: preflight login failed: $($pf.Text)" -ForegroundColor Red
    if ($pf.Http -eq 429) { Show-429Help; exit 2 }
    if ($CaptchaBypass) {
        Write-Host "The captcha bypass was not accepted. Identity must run as Development, Captcha:DevBypass must be '$CaptchaBypass',"
        Write-Host "and your LoginHandler must have the DevBypass check. Otherwise run without -CaptchaBypass and type the captchas."
    }
    Write-Host "Wrong password? Pass the current one: -Password <current admin password>"
    exit 2
}
$adminToken = $pf.Token
Write-Host "Preflight OK (this admin token is reused by the tests that accept -Token)." -ForegroundColor Green

# Name, folder, item, extra parameters
$tests = New-Object System.Collections.Generic.List[object]
function Add-Test([string]$name, [string]$folder, [string]$item, [hashtable]$extra = @{}, [string]$note = "") {
    $tests.Add([pscustomobject]@{ Name = $name; Folder = $folder; Item = $item; Extra = $extra; Note = $note })
}

# First the tests that reuse the preflight token (no new admin login; MaxSessions=1 would revoke it)
Add-Test "Test-SecurityHeaders"      $pentest "CONF-01, FILE-11"
Add-Test "Test-FileUpload"           $pentest "FILE-01, FILE-04"
Add-Test "Test-UuidFileName"         $pentest "Low: UUID file name"
Add-Test "Test-ChangeLogRestore"     $pentest "LOG-03"
Add-Test "Test-QA2-DeletedPlans"     $qa "QA 2"
if ($CompanyId -gt 0) { Add-Test "Test-QA4-CancelContract" $qa "QA 4" @{ CompanyId = $CompanyId } }
Add-Test "Test-QA6-ManagerRejectNoReason"       $qa "QA 6"
Add-Test "Test-QA8-CreditApproveNoDescription"  $qa "QA 8"
Add-Test "Test-DefaultAdminUsername" $pentest "AUTH-08"
# Then the tests that log in themselves
Add-Test "Test-CookieFlags"          $pentest "SESS-04"
Add-Test "Test-PasswordHash"         $pentest "CRYP-03"
Add-Test "Test-ConcurrentLogin"      $pentest "SESS-09"
Add-Test "Test-DeviceBinding"        $pentest "SESS-07"
Add-Test "Test-SecurityLogging"      $pentest "CONF-12, LOG-02..05"
Add-Test "Test-AdminResetPassword"   $pentest "AUTH-03 admin reset"
Add-Test "Test-MustChangePassword"   $pentest "AUTH-03 MustChangePassword" @{ FinalPassword = $TestUserPassword }
Add-Test "Test-StrongPassword"       $pentest "AUTH-04"
Add-Test "Test-PasswordChange"       $pentest "AUTH-03 MyPassword, AUTH-05"
if ($IncludeCaptchaTest) { Add-Test "Test-Captcha" $pentest "AUTH-02" }
Add-Test "Test-QA3-LoginMessage"     $qa "QA 3"
if (-not $SkipRateLimitTests) {
    Add-Test "Test-UserRateLimit"  $pentest "BUSL-03"
    Add-Test "Test-LoginRateLimit" $pentest "AUTH-01"   # last: locks the test user for up to 5 minutes
}

if ($Only.Count -gt 0) { $tests = @($tests | Where-Object { $Only -contains $_.Name }) }

# values a script gets when it has a parameter with that name
$common = @{
    IdentityUrl = $IdentityUrl; FacilityUrl = $FacilityUrl; FrontendUrl = $FrontendUrl
    UserName = $AdminUser; Password = $AdminPassword
    AdminUser = $AdminUser; AdminPassword = $AdminPassword
    TargetUser = $TestUser; TargetPassword = $TestUserPassword
    CaptchaBypass = $CaptchaBypass
    Token = $adminToken
}

# SHA256 of the text of every script as shipped in AllTests.zip (filled when the zip is built).
# A different hash means an old or hand-edited copy: the summary then says "OLD COPY".
$expectedHash = @{
# BEGIN HASHES
    "pentest-fixes\PentestCommon.ps1" = "8061388F8B4950E070D80E747C44287E9AFF6628CB847B45E25682E9A774D510"
    "pentest-fixes\Set-Password.ps1" = "65EAFBE5D843F0AEAE996075B92AA632E7B49C7FD1FBAC353308A773D835DB42"
    "pentest-fixes\Test-AdminResetPassword.ps1" = "FD60EF59CAC244F276DA36139199767093D76A3312C54EBCCC70B897B87F972E"
    "pentest-fixes\Test-Captcha.ps1" = "CE2E1118CA9FF633401E2F26AC6F297447A6B79E6449E94129FAD106FB7012BB"
    "pentest-fixes\Test-ChangeLogRestore.ps1" = "17D3688DD8234C3B29C8EC2E96248A339377B6CB84947681B5EC52A578FD8B90"
    "pentest-fixes\Test-ConcurrentLogin.ps1" = "A916B9D25E18F803C16FF575BD990F8F3626FD3964EA635A6FB2EC99564B1DCF"
    "pentest-fixes\Test-CookieFlags.ps1" = "1EA1561CE0E85A675F0A8A94ED94008FD5C4B1D478BF9EEFAA7C26DC68FD8015"
    "pentest-fixes\Test-DefaultAdminUsername.ps1" = "A7723BF2AC70C77DAC7626DA2AA7A48137233771A1932439D53C7C6D73B5C3B8"
    "pentest-fixes\Test-DeviceBinding.ps1" = "DEC222110350E624DD365EB4AAFB8ED377D2BA50D5193DEDB8C3906F292B8D3E"
    "pentest-fixes\Test-FileUpload.ps1" = "B0FB14F7C299F83301016B3DC1941F2EC9CB7DA1DBB9E08B1B17BD7B1C018462"
    "pentest-fixes\Test-LoginRateLimit.ps1" = "755323D015537B4E7ABFC0D98E8F4A2A2F604A0423EFF7762B6418063ABE8371"
    "pentest-fixes\Test-MustChangePassword.ps1" = "CE848FC42B665B24C5D42ED4A35E955A04CC3FF3118BE5C671152F71987BCA45"
    "pentest-fixes\Test-PasswordChange.ps1" = "5C906F0E3C4122899EC375339BF6A30E009B96EA90CC2806BD753E24E3AB7CB4"
    "pentest-fixes\Test-PasswordHash.ps1" = "EEE2E061E3A43EA023C5AAF119D809F8799D6C1FFC6B32724C483FCE3E2AD3F6"
    "pentest-fixes\Test-SecurityHeaders.ps1" = "0D673B672F728D33264152732622987C077C42EA41767DA55C184250CE8CEFEB"
    "pentest-fixes\Test-SecurityLogging.ps1" = "A0AD2AB5B8047972CF081E95E22760A1BB3F03B4CD33379618B5F347EE3F8AAC"
    "pentest-fixes\Test-StrongPassword.ps1" = "E1A6101C857B32F4B33F86EB4A5E6758D751062547F84BD10556742AB8120630"
    "pentest-fixes\Test-UserRateLimit.ps1" = "732952CD09738D161AD206B04DAD2B5E7F0D58AD3E5492D75123737F52FA8F30"
    "pentest-fixes\Test-UuidFileName.ps1" = "9B9D914BB899A65E2FBE0259F60CB5FEC7B7DFC0E9EECC8C743791944F7BC20D"
    "qa-tests\QaCommon.ps1" = "8BA2F856FEE1D314BF1E13F25FBC954C2D46CA0D0F524CFF4377ABD1FE2931CF"
    "qa-tests\Test-QA2-DeletedPlans.ps1" = "09FAEC560415C97D91C80D126B725D76DE123856D03D518F802891E9BA5D4245"
    "qa-tests\Test-QA3-LoginMessage.ps1" = "10A4677C5B3863B9BC485BBB40373939B02CE95E05905C620DBCBE42041BFF35"
    "qa-tests\Test-QA4-CancelContract.ps1" = "05BC477DC5EFDE6F90ED1F935A3C2B143302781B4B867D54EE9D25F1E3E2054F"
    "qa-tests\Test-QA6-ManagerRejectNoReason.ps1" = "BA0177861B46A78FFC7CFFF36B6EDA89D51EA9A8ED2CECC00AFA5D1AD529C1BF"
    "qa-tests\Test-QA8-CreditApproveNoDescription.ps1" = "7E07040E78261EEB130561C0167850CCE89D7DB6C87673BCC617E6D672172EB5"
# END HASHES
}
function Get-CopyNote([string]$path) {
    $rel = $path.Substring($root.Length).TrimStart('\', '/') -replace '/', '\'
    if (-not $expectedHash.ContainsKey($rel)) { return "" }
    # hash of the text (no BOM, LF line ends, no trailing blank lines), so a correct paste into Notepad also matches
    $norm = ([System.IO.File]::ReadAllText($path) -replace "`r`n", "`n").TrimEnd()
    $sha = [System.Security.Cryptography.SHA256]::Create()
    $h = [BitConverter]::ToString($sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($norm))) -replace '-', ''
    if ($h -eq $expectedHash[$rel]) { return "" }
    return "OLD COPY (not the file from AllTests.zip, take it from the zip)"
}
foreach ($cf in @("pentest-fixes\PentestCommon.ps1", "qa-tests\QaCommon.ps1")) {
    $n = Get-CopyNote (Join-Path $root $cf)
    if ($n) { Write-Host "WARNING: $cf is an $n" -ForegroundColor Yellow }
}

# Shows what a test writes (with its colours) and remembers the first red line as the reason of a failure.
function Show-TestOutput($rec) {
    if ($rec -is [System.Management.Automation.InformationRecord]) {
        $m = $rec.MessageData
        if ($m -is [System.Management.Automation.HostInformationMessage]) {
            $hostArgs = @{ Object = $m.Message; NoNewline = [bool]$m.NoNewLine }
            if ($null -ne $m.ForegroundColor) { $hostArgs["ForegroundColor"] = $m.ForegroundColor }
            Write-Host @hostArgs
            if ("$($m.Message)" -match 'HTTP 429|TooManyRequests') { $script:saw429 = $true }
            if ("$($m.ForegroundColor)" -eq "Red" -and -not $script:firstRed -and "$($m.Message)".Trim()) { $script:firstRed = "$($m.Message)".Trim() }
        }
        else { Write-Host "$m" }
        return
    }
    $script:otherOut.Add($rec)   # pipeline output (e.g. Format-Table): printed in one piece after the test
}
function Format-Short([string]$text, [int]$max = 160) {
    $t = ($text -replace '\s+', ' ').Trim()
    if ($t.Length -gt $max) { return $t.Substring(0, $max) + "..." }
    return $t
}

$summary = New-Object System.Collections.Generic.List[object]
$stopped = $false
$started = Get-Date
foreach ($t in $tests) {
    $path = Join-Path $t.Folder ($t.Name + ".ps1")
    Write-Host ""
    Write-Host ("#################### {0} ({1}) ####################" -f $t.Name, $t.Item) -ForegroundColor Magenta
    if (-not (Test-Path $path)) {
        Write-Host "Missing: $path" -ForegroundColor Yellow
        $summary.Add([pscustomobject]@{ Item = $t.Item; Script = $t.Name; Result = "MISSING"; Seconds = 0; Note = "file not found: $path" }); continue
    }

    # Read the script's parameters with the PowerShell parser (works on 5.1 and 7, and shows parse errors)
    $tokens = $null; $parseErrors = $null
    $ast = $null
    try { $ast = [System.Management.Automation.Language.Parser]::ParseFile($path, [ref]$tokens, [ref]$parseErrors) } catch { }
    if ($null -eq $ast -or ($parseErrors -and $parseErrors.Count -gt 0)) {
        $why = if ($parseErrors -and $parseErrors.Count -gt 0) { "line $($parseErrors[0].Extent.StartLineNumber): $($parseErrors[0].Message) [text: $(Format-Short $parseErrors[0].Extent.StartScriptPosition.Line 70)]" } else { "could not read the file" }
        $copy = Get-CopyNote $path
        if ($copy) { $why = "$copy; $why" }
        Write-Host "Parse error: $why" -ForegroundColor Red
        $summary.Add([pscustomobject]@{ Item = $t.Item; Script = $t.Name; Result = "ERROR"; Seconds = 0; Note = "parse error, $why" }); continue
    }
    $paramNames = @()
    if ($ast.ParamBlock) { $paramNames = @($ast.ParamBlock.Parameters | ForEach-Object { $_.Name.VariablePath.UserPath }) }

    $values = @{} + $common
    foreach ($k in $t.Extra.Keys) { $values[$k] = $t.Extra[$k] }
    $splat = @{}
    foreach ($name in $paramNames) {
        if ($values.ContainsKey($name) -and "$($values[$name])" -ne "") { $splat[$name] = $values[$name] }
    }
    if ($SkipCertificateCheck -and ($paramNames -contains "SkipCertificateCheck")) { $splat["SkipCertificateCheck"] = $true }
    $dryRun = ($paramNames -contains "Yes")
    if ($dryRun -and $RunQaChanges) { $splat["Yes"] = $true; $dryRun = $false }

    if ($summary.Count -gt 0 -and $PauseSeconds -gt 0) { Start-Sleep -Seconds $PauseSeconds }
    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    for ($try = 1; $try -le 2; $try++) {
        $global:LASTEXITCODE = 0
        $errorText = ""
        $code = 1
        $global:PtFirstFail = $null
        $script:firstRed = $null
        $script:saw429 = $false
        $script:otherOut = New-Object System.Collections.Generic.List[object]
        # 6>&1 brings Write-Host output through Show-TestOutput, which prints it and keeps the first red line
        try { & $path @splat 6>&1 | ForEach-Object { Show-TestOutput $_ }; $code = $LASTEXITCODE }
        catch { $errorText = "$($_.Exception.Message)"; Write-Host "Error: $errorText" -ForegroundColor Red; $code = 1 }
        if ($script:otherOut.Count -gt 0) { try { Write-Host (($script:otherOut | Out-String -Width 220).TrimEnd()) } catch { } }
        if ($errorText -match '429|TooManyRequests') { $script:saw429 = $true }
        if ($t.Name -like "*RateLimit") { $script:saw429 = $false }   # these tests expect 429 themselves
        if ($code -eq 0 -or -not $script:saw429 -or $try -eq 2 -or $Wait429Seconds -le 0) { break }
        Write-Host "HTTP 429 (rate limit). Waiting $Wait429Seconds s, then running $($t.Name) once more ..." -ForegroundColor Yellow
        for ($w = $Wait429Seconds; $w -gt 0; $w -= 5) { Write-Host "  $w s" -ForegroundColor DarkGray; Start-Sleep -Seconds ([Math]::Min(5, $w)) }
    }
    $watch.Stop()
    if ($null -eq $code) { $code = 0 }

    $result = if ($code -eq 0) { "PASS" } elseif ($errorText) { "ERROR" } else { "FAIL" }
    $note = "exit code $code"
    if ($dryRun) { $note += ", dry run only (use -RunQaChanges to send it)"; if ($code -eq 0) { $result = "DRY-RUN" } }
    if ($errorText) { $note += ", error: " + (Format-Short $errorText 120) }
    elseif ($code -ne 0) {
        $reason = if ($global:PtFirstFail) { "$($global:PtFirstFail)" } else { "$($script:firstRed)" }
        if ($reason) { $note += ", first failure: " + (Format-Short $reason) }
    }
    $copy = Get-CopyNote $path
    if ($copy) { $note = "$copy; $note" }
    if ($code -ne 0 -and $script:saw429) { $note = "HTTP 429 rate limit; $note" }
    $summary.Add([pscustomobject]@{ Item = $t.Item; Script = $t.Name; Result = $result; Seconds = [int]$watch.Elapsed.TotalSeconds; Note = $note })
    if ($code -ne 0 -and $script:saw429) {
        Write-Host "STOP: HTTP 429. The other tests would fail the same way, so they are skipped." -ForegroundColor Red
        Show-429Help
        $stopped = $true
        break
    }
}
if ($stopped) {
    $done = @($summary | ForEach-Object { $_.Script })
    foreach ($r in $tests) { if ($done -notcontains $r.Name) { $summary.Add([pscustomobject]@{ Item = $r.Item; Script = $r.Name; Result = "SKIPPED"; Seconds = 0; Note = "not run: HTTP 429 rate limit" }) } }
}

Write-Host ""
Write-Host ("==================== SUMMARY ({0:N0} min) ====================" -f ((Get-Date) - $started).TotalMinutes) -ForegroundColor Cyan
Write-Host ("{0,-8} {1,-36} {2,-28} {3}" -f "RESULT", "SCRIPT", "ITEM", "NOTE")
foreach ($s in $summary) {
    $color = switch ($s.Result) { "PASS" { "Green" } "FAIL" { "Red" } "ERROR" { "Red" } default { "Yellow" } }
    Write-Host ("{0,-8} {1,-36} {2,-28} {3}" -f $s.Result, $s.Script, $s.Item, $s.Note) -ForegroundColor $color
}
$pass = @($summary | Where-Object { $_.Result -eq "PASS" }).Count
$fail = @($summary | Where-Object { $_.Result -eq "FAIL" -or $_.Result -eq "ERROR" }).Count
$other = $summary.Count - $pass - $fail
Write-Host ""
Write-Host ("PASS: {0}   FAIL/ERROR: {1}   OTHER (dry run / missing / skipped): {2}" -f $pass, $fail, $other) -ForegroundColor $(if ($fail -eq 0) { "Green" } else { "Red" })

$report = Join-Path $root ("Report-AllTests-{0}.csv" -f (Get-Date -Format "yyyyMMdd-HHmmss"))
$summary | Export-Csv -Path $report -NoTypeInformation -Encoding UTF8
Write-Host "Report saved: $report"
if ($fail -gt 0) { exit 1 }
exit 0
