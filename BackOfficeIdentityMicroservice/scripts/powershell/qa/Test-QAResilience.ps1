<#
  تست تاب‌آوری از طریق Kong: وقتی SQL Server یا Redis قطع می‌شود چه می‌شود. فقط محیط تست محلی (docker compose)،
  چون کانتینرها را stop/start می‌کند. PowerShell 5.1 و 7 سازگار؛ docker باید در PATH باشد.

    .\Test-QAResilience.ps1 -OwnerPassword "<رمز panel.owner>"

  مراحل:
    SQL قطع  → health/ready زود 503 بدهد (نه انتظار ۱۵ ثانیه‌ای)، درخواست با نشست خطای JSON بدهد نه hang، بعد از وصل شدن خوب شود
    Redis قطع → خروج هنوز در RS/FC اثر کند؟ RS بعد از restart بدون Redis بالا بیاید؟ بعد از وصل شدن Redis لغو نشست دوباره برسد؟
#>
param(
    [string]$Gateway = "http://localhost:8000",
    [string]$OwnerUser = "panel.owner",
    [string]$OwnerPassword = "Owner5678qa",
    [string]$OtpCode = "123456",
    [string]$SqlContainer = "omidbank-backoffice-identity-sql",
    [string]$RedisContainer = "omidbank-redis",
    [string]$ResourceSampleContainer = "omidbank-resource-sample",
    [string]$OutFile = "qa-resilience.json"
)
$ErrorActionPreference = "Stop"
. (Join-Path $PSScriptRoot "QaGateway.Common.ps1")
$script:Gateway = $Gateway.TrimEnd('/')
$script:OtpCode = $OtpCode
$script:RedisContainer = $RedisContainer
$script:DefaultUa = "QA-Resilience/1.0"
$Ap = $script:Ap
$Rs = "/gateway/resource-sample/api/v1"

function Wait-Healthy([string]$Path, [int]$Seconds = 120) {
    $until = (Get-Date).AddSeconds($Seconds)
    while ((Get-Date) -lt $until) {
        try { $r = Send GET $Path -NoPace; if ($r.status -eq 200) { return $true } } catch { }
        Start-Sleep -Seconds 2
    }
    return $false
}

Set-QaArea "resilience"
$owner = Login-Panel $OwnerUser $OwnerPassword $null "QA-Res-Owner/1.0"

# ── SQL Server down ──────────────────────────────────────────────────────────
& docker stop $SqlContainer | Out-Null
try {
    $r = Send GET "/gateway/adminpanel/health/ready" -NoPace
    Check "RES-01" "SQL down: /health/ready answers 503 within 5 s" ($r.status -eq 503 -and $r.ms -lt 5000) "HTTP $($r.status) in $($r.ms) ms" "medium"
    $r = Send GET "/gateway/adminpanel/health/live" -NoPace
    Check "RES-02" "SQL down: /health/live stays 200 (process alive)" ($r.status -eq 200) "HTTP $($r.status)"
    $r = Send GET "$Ap/panel-access/me" -Session $owner -NoPace
    Check "RES-03" "SQL down: a request with a session gets a JSON error within Kong's 30 s, not a hang" ($r.status -ge 500 -and $r.status -ne 504 -and $r.json) "HTTP $($r.status) in $($r.ms) ms $(Brief $r)" "medium"
    $r = Send GET "$Ap/authentication/captcha" -NoPace
    Note "RES-04" "SQL down: captcha (Redis only)" "HTTP $($r.status) in $($r.ms) ms"
} finally {
    & docker start $SqlContainer | Out-Null
}
$back = Wait-Healthy "/gateway/adminpanel/health/ready" 180
Check "RES-05" "SQL back: BackOfficeIdentity ready again without restart" $back ""
$r = Send GET "$Ap/panel-access/me" -Session $owner -NoPace
Check "RES-06" "SQL back: the same session works again" ($r.status -eq 200) (Brief $r)

# ── Redis down ───────────────────────────────────────────────────────────────
$s = Login-Panel $OwnerUser $OwnerPassword $null "QA-Res-Redis/1.0"
for ($i = 0; $i -lt 4; $i++) { [void](Send GET "$Rs/me" -Session $s -NoPace) }   # warm both RS instances
& docker stop $RedisContainer | Out-Null
try {
    $r = Send GET "$Rs/me" -Session $s -NoPace
    Check "RES-10" "Redis down: RS still serves a valid session" ($r.status -eq 200) (Brief $r)
    $r = Send POST "$Ap/authentication/logout" -Session $s -NoPace
    Check "RES-11" "Redis down: logout in BackOfficeIdentity still succeeds" ($r.status -eq 200) (Brief $r)
    $codes = @(); $t0 = Get-Date
    for ($i = 0; $i -lt 12; $i++) { $codes += (Send GET "$Rs/me" -Session $s -NoPace).status; Start-Sleep -Seconds 3 }
    $firstOk = [array]::IndexOf($codes, 200)
    Check "RES-12" "Redis down: RS refuses the logged-out session at once (no revocation channel)" (-not @($codes | Where-Object { $_ -eq 200 }).Count) ("statuses every 3 s: " + ($codes -join ",")) "medium"
    $r = Send GET "$Ap/authentication/captcha" -NoPace
    Check "RES-13" "Redis down: captcha (and so login) still possible or a clear error" ($r.status -eq 200 -or ($r.status -ge 500 -and $r.json)) "HTTP $($r.status) $(Brief $r)" "medium"
    & docker restart $ResourceSampleContainer | Out-Null
    Start-Sleep -Seconds 20
    $state = (& docker inspect -f "{{.State.Status}} restarts={{.RestartCount}}" $ResourceSampleContainer)
    $direct = $null
    try { $direct = Invoke-WebRequest "http://localhost:5081/health/live" -UseBasicParsing -TimeoutSec 5 } catch { }
    Check "RES-14" "Redis down: a restarted ResourceSample instance comes up (degraded, L1 only)" ($direct -and $direct.StatusCode -eq 200) "container: $state; direct /health/live: $(if ($direct) { $direct.StatusCode } else { 'no answer' })" "medium"
} finally {
    & docker start $RedisContainer | Out-Null
}
Start-Sleep -Seconds 10
& docker start $ResourceSampleContainer | Out-Null
Start-Sleep -Seconds 15
$s = Login-Panel $OwnerUser $OwnerPassword $null "QA-Res-Redis2/1.0"
for ($i = 0; $i -lt 4; $i++) { [void](Send GET "$Rs/me" -Session $s -NoPace) }
[void](Send POST "$Ap/authentication/logout" -Session $s -NoPace)
Start-Sleep -Milliseconds 500
$codes = @(); for ($i = 0; $i -lt 4; $i++) { $codes += (Send GET "$Rs/me" -Session $s -NoPace).status }
Check "RES-15" "Redis back: logout reaches every RS instance again (re-subscribed)" (-not @($codes | Where-Object { $_ -eq 200 }).Count) ($codes -join ",") "high"

[void](Save-QaResults $OutFile)
exit @($script:QaResults | Where-Object { $_.pass -eq $false }).Count
