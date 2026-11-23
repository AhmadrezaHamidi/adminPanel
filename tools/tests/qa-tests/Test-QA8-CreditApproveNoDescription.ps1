# QA bug 8 (credit approval): approve with an EMPTY description must work (description is optional).
# WARNING: with -Yes this REALLY approves one request in the credit-approval queue.
# Admin still has to attach a file (US-A6), so a small PDF is sent as "attachment"; use -NoAttachment
# to also see that rule (expected: a clear "file required" message for Admin, success for other roles).
#
# Usage:
#   .\Test-QA8-CreditApproveNoDescription.ps1 -CaptchaBypass <value>                 (dry run)
#   .\Test-QA8-CreditApproveNoDescription.ps1 -CaptchaBypass <value> -Yes            (really approve)
#   .\Test-QA8-CreditApproveNoDescription.ps1 -CaptchaBypass <value> -RequestId 53 -Yes

param(
    [string]$FacilityUrl = "http://localhost:55454",
    [string]$IdentityUrl = "http://localhost:5005",
    [string]$UserName = "Admin",
    [string]$Password = "Admin@123",
    [string]$CaptchaBypass = "",
    [string]$Token = "",
    [long]$RequestId = 0,
    [switch]$NoAttachment,
    [switch]$Yes,
    [switch]$SkipCertificateCheck
)

. (Join-Path $PSScriptRoot "QaCommon.ps1")
$script:Client = New-QaClient -SkipCertificateCheck:$SkipCertificateCheck
$script:Token = $Token
$facility = $FacilityUrl.TrimEnd('/')

Connect-Qa $IdentityUrl $UserName $Password $CaptchaBypass

if ($RequestId -le 0) {
    $q = Send-Request "GET" "$facility/CreditApprovals?Page=1&PageSize=20" $null
    if ($q.Status -ne 200) { Write-Host "GET /CreditApprovals failed: $(Format-Body $q)" -ForegroundColor Red; exit 1 }
    $items = @($q.Json.data.items)
    if ($items.Count -eq 0) { Write-Host "No pending request in the credit queue. Approve one at manager stage first or pass -RequestId." -ForegroundColor Yellow; exit 1 }
    $RequestId = [long]$items[0].id
}
Write-Host "Request $RequestId (credit stage), decision = Approve, Description = '' , attachment = $(-not $NoAttachment)"
if (-not $Yes) { Write-Host "Dry run. Add -Yes to send the approval." -ForegroundColor Yellow; exit 0 }

$form = New-Object System.Net.Http.MultipartFormDataContent
Add-FormText $form "RequestIds" "$RequestId"
Add-FormText $form "Decision" "1"
Add-FormText $form "Description" ""
if (-not $NoAttachment) { Add-FormPdf $form "attachment" "decision.pdf" }
$res = Send-Request "POST" "$facility/CreditApprovals/Decisions" $form
Write-Host (Format-Body $res)
$ok = $res.Json -and $res.Json.isSuccess -and [int]$res.Json.data.processed -eq 1
if (-not $ok -and $res.Json.data.skipped) { Write-Host "skipped: $(($res.Json.data.skipped | ForEach-Object { "$($_.requestId): $($_.reason)" }) -join '; ')" }
$descErr = "$($res.Json.message)" -match ([char]0x062A + [char]0x0648 + [char]0x0636 + [char]0x06CC + [char]0x062D)  # word "description" in Persian
Write-Result (-not $descErr) "no 'description required' error"
if (-not $NoAttachment) { Write-Result $ok "approve with empty description accepted (processed = 1)" }
if ($ok -or ($NoAttachment -and -not $descErr)) { exit 0 } else { exit 1 }
