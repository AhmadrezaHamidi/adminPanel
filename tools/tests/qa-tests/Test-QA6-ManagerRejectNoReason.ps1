# QA bug 6 (company manager approval): reject must work WITHOUT a reason and without a description.
# WARNING: with -Yes this REALLY rejects one request in the company-manager queue.
# Picks -RequestId, or the first request of GET /ManagerApprovals (pending manager).
# The user needs facility.manager-approval.reject (Admin has it).
#
# Usage:
#   .\Test-QA6-ManagerRejectNoReason.ps1 -CaptchaBypass <value>                 (dry run: shows the request)
#   .\Test-QA6-ManagerRejectNoReason.ps1 -CaptchaBypass <value> -Yes            (really reject)
#   .\Test-QA6-ManagerRejectNoReason.ps1 -CaptchaBypass <value> -RequestId 53 -Yes

param(
    [string]$FacilityUrl = "http://localhost:55454",
    [string]$IdentityUrl = "http://localhost:5005",
    [string]$UserName = "Admin",
    [string]$Password = "Admin@123",
    [string]$CaptchaBypass = "",
    [string]$Token = "",
    [long]$RequestId = 0,
    [switch]$Yes,
    [switch]$SkipCertificateCheck
)

. (Join-Path $PSScriptRoot "QaCommon.ps1")
$script:Client = New-QaClient -SkipCertificateCheck:$SkipCertificateCheck
$script:Token = $Token
$facility = $FacilityUrl.TrimEnd('/')

Connect-Qa $IdentityUrl $UserName $Password $CaptchaBypass

if ($RequestId -le 0) {
    $q = Send-Request "GET" "$facility/ManagerApprovals?Page=1&PageSize=20" $null
    if ($q.Status -ne 200) { Write-Host "GET /ManagerApprovals failed: $(Format-Body $q)" -ForegroundColor Red; exit 1 }
    $items = @($q.Json.data.items)
    if ($items.Count -eq 0) { Write-Host "No pending request in the manager queue. Make one (loan allocation) or pass -RequestId." -ForegroundColor Yellow; exit 1 }
    $RequestId = [long]$items[0].id
}
Write-Host "Request $RequestId (manager stage), decision = Reject, no ReasonId, no Description"
if (-not $Yes) { Write-Host "Dry run. Add -Yes to send the reject." -ForegroundColor Yellow; exit 0 }

$form = New-Object System.Net.Http.MultipartFormDataContent
Add-FormText $form "RequestIds" "$RequestId"
Add-FormText $form "Decision" "2"
$res = Send-Request "POST" "$facility/ManagerApprovals/Decisions" $form
Write-Host (Format-Body $res)
$ok = $res.Json -and $res.Json.isSuccess -and [int]$res.Json.data.processed -eq 1
if (-not $ok -and $res.Json.data.skipped) { Write-Host "skipped: $(($res.Json.data.skipped | ForEach-Object { "$($_.requestId): $($_.reason)" }) -join '; ')" }
Write-Result $ok "reject without reason/description accepted (processed = 1)"
if ($ok) { exit 0 } else { exit 1 }
