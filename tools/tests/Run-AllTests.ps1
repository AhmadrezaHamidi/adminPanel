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
    [switch]$SkipCertificateCheck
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
    return [pscustomobject]@{ Ok = [bool]$ok; Text = "HTTP $([int]$res.StatusCode) statusCode=$code $msg"; Code = $code }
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
    if ($CaptchaBypass) {
        Write-Host "The captcha bypass was not accepted. Identity must run as Development, Captcha:DevBypass must be '$CaptchaBypass',"
        Write-Host "and your LoginHandler must have the DevBypass check. Otherwise run without -CaptchaBypass and type the captchas."
    }
    Write-Host "Wrong password? Pass the current one: -Password <current admin password>"
    exit 2
}
Write-Host "Preflight OK." -ForegroundColor Green

# Name, folder, item, extra parameters
$tests = New-Object System.Collections.Generic.List[object]
function Add-Test([string]$name, [string]$folder, [string]$item, [hashtable]$extra = @{}, [string]$note = "") {
    $tests.Add([pscustomobject]@{ Name = $name; Folder = $folder; Item = $item; Extra = $extra; Note = $note })
}

Add-Test "Test-SecurityHeaders"      $pentest "CONF-01, FILE-11"
Add-Test "Test-CookieFlags"          $pentest "SESS-04"
Add-Test "Test-PasswordHash"         $pentest "CRYP-03"
Add-Test "Test-DefaultAdminUsername" $pentest "AUTH-08"
Add-Test "Test-ConcurrentLogin"      $pentest "SESS-09"
Add-Test "Test-DeviceBinding"        $pentest "SESS-07"
Add-Test "Test-FileUpload"           $pentest "FILE-01, FILE-04"
Add-Test "Test-UuidFileName"         $pentest "Low: UUID file name"
Add-Test "Test-ChangeLogRestore"     $pentest "LOG-03"
Add-Test "Test-SecurityLogging"      $pentest "CONF-12, LOG-02..05"
Add-Test "Test-AdminResetPassword"   $pentest "AUTH-03 admin reset"
Add-Test "Test-MustChangePassword"   $pentest "AUTH-03 MustChangePassword" @{ FinalPassword = $TestUserPassword }
Add-Test "Test-StrongPassword"       $pentest "AUTH-04"
Add-Test "Test-PasswordChange"       $pentest "AUTH-03 MyPassword, AUTH-05"
if ($IncludeCaptchaTest) { Add-Test "Test-Captcha" $pentest "AUTH-02" }
Add-Test "Test-QA2-DeletedPlans"     $qa "QA 2"
Add-Test "Test-QA3-LoginMessage"     $qa "QA 3"
if ($CompanyId -gt 0) { Add-Test "Test-QA4-CancelContract" $qa "QA 4" @{ CompanyId = $CompanyId } }
Add-Test "Test-QA6-ManagerRejectNoReason"       $qa "QA 6"
Add-Test "Test-QA8-CreditApproveNoDescription"  $qa "QA 8"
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
}

# SHA256 of every script as shipped in AllTests.zip (filled when the zip is built).
# A different hash means an old or hand-edited copy: the summary then says "OLD COPY".
$expectedHash = @{
# BEGIN HASHES
    "pentest-fixes\PentestCommon.ps1" = "DC12DE5F1FAC30EF44B32BAB1F4C3F9136F9F9A574A02C237788F6DAA9C3C092"
    "pentest-fixes\Set-Password.ps1" = "38EDB3FCF35ABABCB7248DEA7CC75BE478A084AD3790E49587C963CC98562157"
    "pentest-fixes\Test-AdminResetPassword.ps1" = "EC93AD6E72FFEE535D09D4278F7EB68ADCD6BA81DC5ABB3E0639054C0559C010"
    "pentest-fixes\Test-Captcha.ps1" = "C04E4339F9C6E24080AD03835D644DB3F0ECC61D089752B1248B21A43DE9316E"
    "pentest-fixes\Test-ChangeLogRestore.ps1" = "E60F5F46C59152F7CCEC21439BA2B814A2A810513A915F3FA70F31167036E498"
    "pentest-fixes\Test-ConcurrentLogin.ps1" = "6D26255E99B65BCAFEB3EB01A50779F4E7F8A8AE4D8FC0AF6007D9F4A1CD80EC"
    "pentest-fixes\Test-CookieFlags.ps1" = "50FC0337454E6C702E331BD08358C913DC04C3D653B3D873E039C4418CC342DC"
    "pentest-fixes\Test-DefaultAdminUsername.ps1" = "31D26AF5F0D06621F4318305A081A45CBCA9425FA5E91EC4F99CA46050E86FE2"
    "pentest-fixes\Test-DeviceBinding.ps1" = "2F0F98CFF0FE3EFC28C1CE739AA611090A5BB82461161A8A10FA6582196A5B1C"
    "pentest-fixes\Test-FileUpload.ps1" = "68E5E40B8F985A3C5437616B2EEACDA5F5E135483AD4BB77A0F7AAE9D312E6CF"
    "pentest-fixes\Test-LoginRateLimit.ps1" = "AEF99C98D46ECD4EFF25476299D2031E3B4C71172634D5F1068A391BB852046E"
    "pentest-fixes\Test-MustChangePassword.ps1" = "AFC9D1930398FAC87EC084610D0948B526BBA94E6E980A0E4078234778483473"
    "pentest-fixes\Test-PasswordChange.ps1" = "35C47AF0403994F7590879F3D015628B34B854BCD38F4FA181588147C2938210"
    "pentest-fixes\Test-PasswordHash.ps1" = "74682595B4D675875049CD5469A12478CC7A3FFC387AF9733F2AA548E2F03D39"
    "pentest-fixes\Test-SecurityHeaders.ps1" = "0219D11EFC45B2009E4B379FBE0E1EBC39958676D779989FAEE8EBD0205AFB78"
    "pentest-fixes\Test-SecurityLogging.ps1" = "37121DF5CCFA99CF071E63474A4D0685E22CB4928A56B6B197CC0FC39C4483A6"
    "pentest-fixes\Test-StrongPassword.ps1" = "C744936B201AF4325C737DD7AD8D919BAC1C768E42121CFB111606AB67EAED1E"
    "pentest-fixes\Test-UserRateLimit.ps1" = "D567822E6D7FA3B4FC37BBA1FF867870F0C0CBA930A892FB71139CABA767B793"
    "pentest-fixes\Test-UuidFileName.ps1" = "65F421344EA211C3EA6049F8E31A6C8B17FDC97880285F3CE68FDD8CFDF378E1"
    "qa-tests\QaCommon.ps1" = "DCFFF23A2033BF0F14BD2893970F356D0A6278B769D7E86FD50399295D5E92A8"
    "qa-tests\Test-QA2-DeletedPlans.ps1" = "48DEFEDE18F1930A6AD5C722C1321E9767805D859AB289F9F08AAA41A111AB19"
    "qa-tests\Test-QA3-LoginMessage.ps1" = "AD0C9467B4AD9B9E6189A81C6FD3C396F0B885C5BA325AD68FAB32756C6BE2C6"
    "qa-tests\Test-QA4-CancelContract.ps1" = "B20D7F9B25264266C526749B55F3FD28A70AB1A5098D094CA92B5B609C3E0D10"
    "qa-tests\Test-QA6-ManagerRejectNoReason.ps1" = "1D99719BB3401805A27C826323753E306BC63A34009F16FFB9DA77FAA1ACE5D5"
    "qa-tests\Test-QA8-CreditApproveNoDescription.ps1" = "BB0B534D0331C8912194235F371581979A4F673663045B5302EE39DB443C3B58"
# END HASHES
}
function Get-CopyNote([string]$path) {
    $rel = $path.Substring($root.Length).TrimStart('\', '/') -replace '/', '\'
    if (-not $expectedHash.ContainsKey($rel)) { return "" }
    $h = (Get-FileHash -Path $path -Algorithm SHA256).Hash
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
            if ("$($m.ForegroundColor)" -eq "Red" -and -not $script:firstRed -and "$($m.Message)".Trim()) { $script:firstRed = "$($m.Message)".Trim() }
        }
        else { Write-Host "$m" }
        return
    }
    Write-Host (($rec | Out-String).TrimEnd())
}
function Format-Short([string]$text, [int]$max = 160) {
    $t = ($text -replace '\s+', ' ').Trim()
    if ($t.Length -gt $max) { return $t.Substring(0, $max) + "..." }
    return $t
}

$summary = New-Object System.Collections.Generic.List[object]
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

    $watch = [System.Diagnostics.Stopwatch]::StartNew()
    $global:LASTEXITCODE = 0
    $errorText = ""
    $code = 1
    $global:PtFirstFail = $null
    $script:firstRed = $null
    # 6>&1 brings Write-Host output through Show-TestOutput, which prints it and keeps the first red line
    try { & $path @splat 6>&1 | ForEach-Object { Show-TestOutput $_ }; $code = $LASTEXITCODE }
    catch { $errorText = "$($_.Exception.Message)"; Write-Host "Error: $errorText" -ForegroundColor Red; $code = 1 }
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
    $summary.Add([pscustomobject]@{ Item = $t.Item; Script = $t.Name; Result = $result; Seconds = [int]$watch.Elapsed.TotalSeconds; Note = $note })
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
Write-Host ("PASS: {0}   FAIL/ERROR: {1}   OTHER (dry run / missing): {2}" -f $pass, $fail, $other) -ForegroundColor $(if ($fail -eq 0) { "Green" } else { "Red" })

$report = Join-Path $root ("Report-AllTests-{0}.csv" -f (Get-Date -Format "yyyyMMdd-HHmmss"))
$summary | Export-Csv -Path $report -NoTypeInformation -Encoding UTF8
Write-Host "Report saved: $report"
if ($fail -gt 0) { exit 1 }
exit 0
