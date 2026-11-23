# QA bug 2 (company management): a plan deleted in basic info must not show for companies.
# Read only: nothing is changed.
# Checks for every company on the first pages of GET /Companies:
#   - GET /Companies/{id} "plans" holds only plans that are active in GET /BasicInfo/{schemeId}/Plans
#   - the list column planCount equals that number
# To see the bug: in basic info remove one plan row that a company uses, save, then run this.
#
# Usage:
#   powershell -ExecutionPolicy Bypass -File .\Test-QA2-DeletedPlans.ps1 -CaptchaBypass <value>
#   .\Test-QA2-DeletedPlans.ps1 -FacilityUrl https://<facility> -IdentityUrl https://<identity> -SkipCertificateCheck

param(
    [string]$FacilityUrl = "http://localhost:55454",
    [string]$IdentityUrl = "http://localhost:5005",
    [string]$UserName = "Admin",
    [string]$Password = "Admin@123",
    [string]$CaptchaBypass = "",
    [string]$Token = "",
    [int]$MaxCompanies = 50,
    [switch]$SkipCertificateCheck
)

. (Join-Path $PSScriptRoot "QaCommon.ps1")
$script:Client = New-QaClient -SkipCertificateCheck:$SkipCertificateCheck
$script:Token = $Token
$facility = $FacilityUrl.TrimEnd('/')

Connect-Qa $IdentityUrl $UserName $Password $CaptchaBypass

$list = Send-Request "GET" "$facility/Companies?Page=1&PageSize=$MaxCompanies" $null
if ($list.Status -ne 200) { Write-Host "GET /Companies failed: $(Format-Body $list)" -ForegroundColor Red; exit 1 }
$items = @($list.Json.data.page.items)
Write-Host "Companies: $($items.Count)"

$activeByScheme = @{}
$fail = 0; $checked = 0
foreach ($row in $items) {
    $d = Send-Request "GET" "$facility/Companies/$($row.id)" $null
    if ($d.Status -ne 200) { Write-Host "  skip company $($row.id): $(Format-Body $d)"; continue }
    $sid = [int]$d.Json.data.schemeId
    if (-not $activeByScheme.ContainsKey($sid)) {
        $p = Send-Request "GET" "$facility/BasicInfo/$sid/Plans" $null
        if ($p.Status -ne 200) { Write-Host "GET /BasicInfo/$sid/Plans failed: $(Format-Body $p)" -ForegroundColor Red; exit 1 }
        $activeByScheme[$sid] = @($p.Json.data.plans | ForEach-Object { [int]$_.id })
    }
    $active = $activeByScheme[$sid]
    $plans = @($d.Json.data.plans)
    $deleted = @($plans | Where-Object { $active -notcontains [int]$_.planId })
    $checked++
    $ok1 = $deleted.Count -eq 0
    $ok2 = [int]$row.planCount -eq $plans.Count
    if (-not $ok1) { $fail++; Write-Result $false "company $($row.id): details show deleted plan id(s) $(($deleted | ForEach-Object { $_.planId }) -join ',')" }
    if (-not $ok2) { $fail++; Write-Result $false "company $($row.id): list planCount=$($row.planCount) but details have $($plans.Count) active plan(s)" }
}
Write-Host ""
if ($fail -eq 0) { Write-Result $true "$checked companies: no deleted plan in details, planCount matches" ; exit 0 }
Write-Host "$fail problem(s) in $checked companies." -ForegroundColor Red; exit 1
