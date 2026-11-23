# QA bug 3 (login): a wrong password AND an unknown user name must both return exactly
#   "<the Persian text: username or password is wrong>"  (no trailing dot), the same for both (no user enumeration).
# Identity only; two failed logins are made (one for -UserName, one for a random name).
# Each failed login counts for the rate limit of that user name (delay starts after 5 failures).
# Without -CaptchaBypass you type two captchas.
#
# Usage:
#   powershell -ExecutionPolicy Bypass -File .\Test-QA3-LoginMessage.ps1 -CaptchaBypass <value>
#   .\Test-QA3-LoginMessage.ps1 -IdentityUrl https://<identity> -UserName <real user> -SkipCertificateCheck

param(
    [string]$IdentityUrl = "http://localhost:5005",
    [string]$UserName = "Admin",
    [string]$CaptchaBypass = "",
    [switch]$SkipCertificateCheck
)

. (Join-Path $PSScriptRoot "QaCommon.ps1")
$script:Client = New-QaClient -SkipCertificateCheck:$SkipCertificateCheck
$identity = $IdentityUrl.TrimEnd('/')
# built from code points so this file stays ASCII (PowerShell 5.1 reads BOM-less files as ANSI)
$expected = -join ([char[]](0x0646, 0x0627, 0x0645, 0x0020, 0x06A9, 0x0627, 0x0631, 0x0628, 0x0631, 0x06CC, 0x0020, 0x06CC, 0x0627, 0x0020, 0x0631, 0x0645, 0x0632, 0x0020, 0x0639, 0x0628, 0x0648, 0x0631, 0x0020, 0x0627, 0x0634, 0x062A, 0x0628, 0x0627, 0x0647, 0x0020, 0x0627, 0x0633, 0x062A))

$wrongPass = Invoke-Login $identity $UserName ("Wrong-" + [guid]::NewGuid().ToString("N").Substring(0, 8)) $CaptchaBypass
$unknownUser = Invoke-Login $identity ("qa" + [guid]::NewGuid().ToString("N").Substring(0, 10)) "Wrong-Pass-1" $CaptchaBypass

Write-Host "wrong password : $(Format-Body $wrongPass)"
Write-Host "unknown user   : $(Format-Body $unknownUser)"
Write-Host "expected       : $expected"
Write-Host ""
$m1 = "$($wrongPass.Json.message)"; $m2 = "$($unknownUser.Json.message)"
$ok1 = $m1 -ceq $expected
$ok2 = $m2 -ceq $expected
$ok3 = ($m1 -ceq $m2) -and ($wrongPass.Status -eq $unknownUser.Status) -and ("$($wrongPass.Json.statusCode)" -eq "$($unknownUser.Json.statusCode)")
Write-Result $ok1 "wrong password returns the expected text"
Write-Result $ok2 "unknown user returns the expected text"
Write-Result $ok3 "both answers are identical (HTTP, statusCode, message)"
if ($ok1 -and $ok2 -and $ok3) { exit 0 } else { exit 1 }
