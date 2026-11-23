# QA bug 4 (cancel contract of company "Tara" shows only a generic error).
# WARNING: on success this REALLY cancels the contract of -CompanyId. Use a test company or the QA one.
# Without -Yes it only checks the company and prints what it would send.
#
# Sends POST {FacilityUrl}/Companies/{id}/Cancel (multipart) with:
#   CancelDate = -CancelDate (default today, yyyy-MM-dd), ReasonId = first active "contract cancel" reason of the
#   company's scheme (or -ReasonId), Description = "QA cancel test", letterFile = small PDF.
# Prints the full answer. A generic error / HTTP 500 means an unhandled exception: copy the time it printed
# and find that request in the Facility log (Elastic / console), then send me the exception and stack trace.
#
# Usage:
#   .\Test-QA4-CancelContract.ps1 -CaptchaBypass <value> -CompanyId 12           (dry run)
#   .\Test-QA4-CancelContract.ps1 -CaptchaBypass <value> -CompanyId 12 -Yes      (really cancel)

param(
    [string]$FacilityUrl = "http://localhost:55454",
    [string]$IdentityUrl = "http://localhost:5005",
    [string]$UserName = "Admin",
    [string]$Password = "Admin@123",
    [string]$CaptchaBypass = "",
    [string]$Token = "",
    [Parameter(Mandatory = $true)][long]$CompanyId,
    [int]$ReasonId = 0,
    [string]$CancelDate = (Get-Date).ToString("yyyy-MM-dd"),
    [switch]$Yes,
    [switch]$SkipCertificateCheck
)

. (Join-Path $PSScriptRoot "QaCommon.ps1")
$script:Client = New-QaClient -SkipCertificateCheck:$SkipCertificateCheck
$script:Token = $Token
$facility = $FacilityUrl.TrimEnd('/')

Connect-Qa $IdentityUrl $UserName $Password $CaptchaBypass

$c = Send-Request "GET" "$facility/Companies/$CompanyId" $null
if ($c.Status -ne 200) { Write-Host "GET /Companies/$CompanyId failed: $(Format-Body $c)" -ForegroundColor Red; exit 1 }
$co = $c.Json.data
Write-Host "Company $CompanyId : $($co.name)  status=$($co.status)  scheme=$($co.schemeId)  cancellation=$([bool]$co.cancellation)"
if ("$($co.status)" -ne "1" -and "$($co.status)" -ne "Active") { Write-Host "Note: the company is not active; the server should answer with a clear message, not a generic error." -ForegroundColor Yellow }

if ($ReasonId -le 0) {
    $r = Send-Request "GET" "$facility/BasicInfo/Schemes/$($co.schemeId)/Reasons?type=1" $null
    $reasons = @($r.Json.data | Where-Object { $_.isActive })
    if ($r.Status -ne 200 -or $reasons.Count -eq 0) { Write-Host "No active contract-cancel reason in scheme $($co.schemeId): $(Format-Body $r). Pass -ReasonId." -ForegroundColor Red; exit 1 }
    $ReasonId = [int]$reasons[0].id
}
Write-Host "Reason $ReasonId, date $CancelDate"
if (-not $Yes) { Write-Host "Dry run. Add -Yes to send the cancel request." -ForegroundColor Yellow; exit 0 }

$form = New-Object System.Net.Http.MultipartFormDataContent
Add-FormText $form "CancelDate" $CancelDate
Add-FormText $form "ReasonId" "$ReasonId"
Add-FormText $form "Description" "QA cancel test"
Add-FormPdf $form "letterFile" "letter.pdf"
$at = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
$res = Send-Request "POST" "$facility/Companies/$CompanyId/Cancel" $form
Write-Host "Sent at $at"
Write-Host (Format-Body $res)
if ($res.Json -and $res.Json.isSuccess) { Write-Result $true "contract cancelled"; exit 0 }
$genericText = -join ([char[]](0x062E, 0x0637, 0x0627, 0x06CC, 0x06CC, 0x0020, 0x0631, 0x062E, 0x0020, 0x062F, 0x0627, 0x062F, 0x0647))   # Persian "an error occurred"
$generic = ($res.Status -ge 500) -or ($res.Status -eq 0) -or -not ("$($res.Json.message)" -or $res.Json.errors) -or "$($res.Json.message)".Contains($genericText)
Write-Host "Raw body: $($res.Text)"
Write-Result (-not $generic) "server answered with a specific message (not a generic error)"
exit 1
