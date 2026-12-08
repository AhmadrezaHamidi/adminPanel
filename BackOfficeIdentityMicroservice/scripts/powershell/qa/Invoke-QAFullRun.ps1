<#
  اجرای کامل QA از طریق Kong، به ترتیب درست، با یک خلاصه در آخر. PowerShell 5.1 و 7 سازگار.

  پیش‌نیاز (محیط تست محلی، نه Stage/Prod):
    cd BackOfficeIdentityMicroservice
    docker compose -f docker-compose.yml -f docker-compose.two-instances.yml up -d --build
  دیتابیس تازه باشد (panel.owner با رمز اولیه Change1234). کپچا با docker exec از کانتینر Redis خوانده می‌شود.

    .\Invoke-QAFullRun.ps1 -OwnerNewPassword "Owner5678qa" -ResetKong
    .\Invoke-QAFullRun.ps1 -OwnerNewPassword "Owner5678qa" -ResetKong -Destructive     # access review هم (آخر از همه)

  -From 5: از مجموعهٔ پنجم شروع کن (مثلاً وقتی ساخت نقش‌ها و رمز panel.owner قبلاً انجام شده).
  -ResetKong: بین مجموعه‌ها کانتینر Kong را restart می‌کند تا شمارنده‌های rate limit (سقف ساعتی ورود 600) صفر شوند.
  بدون آن، اجرای پشت‌سرهم ممکن است به 429 بخورد.
  idle timeout جدا است (BackOfficeIdentity باید با Login__IdleTimeoutMinutes=1 اجرا شود):
    .\Test-QAGateway.ps1 -OwnerPassword <رمز> -Sections idle -IdleMinutes 1
    ..\Test-IdleTimeout.ps1 -BaseUrl http://localhost:8000/gateway/adminpanel -UserName panel.owner -Password <رمز> -CaptchaFromRedis -OtpCode 123456 -IdleMinutes 1
#>
param(
    [string]$Gateway = "http://localhost:8000",
    [string]$OwnerUser = "panel.owner",
    [string]$OwnerInitialPassword = "Change1234",
    [string]$OwnerNewPassword = "Owner5678qa",
    [string]$OtpCode = "123456",
    [string]$RedisContainer = "omidbank-redis",
    [string]$KongContainer = "omidbank-kong",
    [string]$OutDir = (Join-Path (Get-Location) "qa-run"),
    [int]$From = 1,
    [switch]$ResetKong,
    [switch]$Destructive
)
$ErrorActionPreference = "Stop"
$here = $PSScriptRoot
$ps = Split-Path $here -Parent
$fc = Join-Path (Split-Path (Split-Path (Split-Path $ps -Parent) -Parent) -Parent) "FacilityContractsMicroservice/scripts"
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$exe = if ($PSVersionTable.PSEdition -eq "Core") { "pwsh" } else { "powershell.exe" }
$summary = @()

function Reset-Kong {
    if (-not $ResetKong) { return }
    & docker restart $KongContainer | Out-Null
    for ($i = 0; $i -lt 30; $i++) {
        try { $r = Invoke-WebRequest "$Gateway/gateway/adminpanel/health/live" -UseBasicParsing -TimeoutSec 3; if ($r.StatusCode -eq 200) { return } } catch { }
        Start-Sleep -Seconds 1
    }
}

function Run([string]$Name, [string]$Script, [string[]]$Arguments) {
    if ([int]$Name.Substring(0, 2) -lt $From) { return }
    Reset-Kong
    $log = Join-Path $OutDir "$Name.log"
    Write-Host ""
    Write-Host "#### $Name" -ForegroundColor Cyan
    & $exe -NoProfile -File $Script @Arguments 2>&1 | Tee-Object -FilePath $log | Out-Host
    $text = Get-Content $log -Raw
    $m = [regex]::Matches($text, 'Passed:\s*(\d+)\s+Failed:\s*(\d+)')
    $p = 0; $f = 0
    if ($m.Count) { $p = [int]$m[$m.Count - 1].Groups[1].Value; $f = [int]$m[$m.Count - 1].Groups[2].Value }
    elseif ($LASTEXITCODE -ne 0) { $f = 1 }
    $script:summary += [pscustomobject]@{ suite = $Name; passed = $p; failed = $f; log = $log }
}

$gw = $Gateway.TrimEnd('/')
Run "01-setup-roles-users" (Join-Path $ps "New-PanelRolesAndUsers.ps1") @("-BaseUrl", "$gw/gateway/adminpanel", "-UserName", $OwnerUser, "-Password", $OwnerInitialPassword, "-NewPassword", $OwnerNewPassword, "-OtpCode", $OtpCode, "-CaptchaFromRedis")
Run "02-kong-gateway" (Join-Path $ps "Test-KongGateway.ps1") @("-GatewayUrl", $gw)
Run "03-logout-two-instances" (Join-Path $ps "Test-LogoutTwoInstances.ps1") @("-GatewayUrl", $gw, "-Password", $OwnerNewPassword, "-OtpCode", $OtpCode, "-CaptchaFromRedis", "-RedisContainer", $RedisContainer)
Run "04-facility-contracts-e2e" (Join-Path $fc "Test-FacilityContractsE2E.ps1") @("-BackOfficeIdentityUrl", "$gw/gateway/adminpanel", "-ContractsUrl", "$gw/gateway/facility-contracts", "-CaptchaFromRedis", "-OtpCode", $OtpCode)
$qa = Join-Path $here "Test-QAGateway.ps1"
$common = @("-Gateway", $gw, "-OwnerUser", $OwnerUser, "-OwnerPassword", $OwnerNewPassword, "-OtpCode", $OtpCode, "-RedisContainer", $RedisContainer)
Run "05-qa-functional" $qa ($common + @("-Sections", "edge,auth,authz,permissions,roles,branches,applications,users,escalation,revocation,contracts,sample,paging,events,concurrency,envelope", "-OutFile", (Join-Path $OutDir "qa-functional.json")))
Run "06-qa-rate-limits" $qa ($common + @("-Sections", "ratelimit", "-OutFile", (Join-Path $OutDir "qa-ratelimit.json")))
if ($Destructive) {
    Run "07-qa-access-review" $qa ($common + @("-Sections", "access-review", "-Destructive", "-OutFile", (Join-Path $OutDir "qa-access-review.json")))
}

Write-Host ""
$summary | Format-Table suite, passed, failed -AutoSize | Out-Host
$summary | ConvertTo-Json | Set-Content (Join-Path $OutDir "summary.json") -Encoding UTF8
exit (($summary | Measure-Object failed -Sum).Sum)
