# Shared helpers for the QA test scripts in this folder (dot-sourced, do not run it alone).
# Keep this file next to Test-QA*.ps1. Output is English; server messages are printed as they come (UTF-8).
# Windows PowerShell 5.1 and PowerShell 7.

$ErrorActionPreference = "Stop"
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }
Add-Type -AssemblyName System.Net.Http

function New-QaClient([switch]$SkipCertificateCheck) {
    $handler = New-Object System.Net.Http.HttpClientHandler
    $handler.AllowAutoRedirect = $false
    if ($SkipCertificateCheck) { $handler.ServerCertificateCustomValidationCallback = { $true } }
    $c = New-Object System.Net.Http.HttpClient($handler)
    $c.Timeout = [TimeSpan]::FromSeconds(30)
    return $c
}

# Send-Request "GET" $url $null | "POST" $url $jsonString | "POST" $url $multipartContent
function Send-Request([string]$method, [string]$uri, $content, [switch]$NoAuth) {
    $request = New-Object System.Net.Http.HttpRequestMessage((New-Object System.Net.Http.HttpMethod($method)), $uri)
    $request.Headers.Add("x-api-version", "2")
    if (-not $NoAuth -and $script:Token) { $request.Headers.Add("Authorization", "Bearer $script:Token") }
    if ($content -is [string]) { $request.Content = New-Object System.Net.Http.StringContent($content, [System.Text.Encoding]::UTF8, "application/json") }
    elseif ($content) { $request.Content = $content }
    try { $response = $script:Client.SendAsync($request).GetAwaiter().GetResult() }
    catch { return [pscustomobject]@{ Status = 0; Json = $null; Text = $_.Exception.GetBaseException().Message } }
    $bytes = $response.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult()
    $text = [System.Text.Encoding]::UTF8.GetString($bytes)
    $body = $null
    try { $body = $text | ConvertFrom-Json } catch { }
    return [pscustomobject]@{ Status = [int]$response.StatusCode; Json = $body; Text = $text }
}

# Captcha: -CaptchaBypass value (Development only) or the image is opened and you type the digits.
function Get-Captcha([string]$identity, [string]$bypass) {
    if ($bypass) { return @{ token = [guid]::NewGuid().ToString(); value = $bypass } }
    $captcha = Send-Request "GET" "$identity/Authentication/Generate" $null -NoAuth
    if ($captcha.Status -ne 200 -or -not $captcha.Json.data) { throw "Captcha request failed: HTTP $($captcha.Status) from $identity" }
    $png = Join-Path ([System.IO.Path]::GetTempPath()) ("qa-captcha-{0}.png" -f [guid]::NewGuid().ToString("N").Substring(0, 8))
    [System.IO.File]::WriteAllBytes($png, [Convert]::FromBase64String($captcha.Json.data.base64Image))
    Write-Host "Captcha image opened: $png"
    try { Start-Process $png } catch { Write-Host "Open the file above yourself." }
    $v = Read-Host "Type the captcha digits (within 1 minute)"
    return @{ token = "$($captcha.Json.data.token)"; value = $v }
}

function Invoke-Login([string]$identity, [string]$user, [string]$pass, [string]$bypass) {
    # A typed captcha that was wrong or too late (statusCode 20 or a "security code" message) gets 2 more tries.
    for ($try = 1; $try -le 3; $try++) {
        $c = Get-Captcha $identity $bypass
        $body = @{ username = $user; password = $pass; captchaToken = $c.token; captchaValue = $c.value } | ConvertTo-Json
        $r = Send-Request "POST" "$identity/Authentication/Login" $body -NoAuth
        $capErr = $r.Json -and ("$($r.Json.statusCode)" -eq "20" -or "$($r.Json.message)" -match '\u06A9\u062F \u0627\u0645\u0646\u06CC\u062A\u06CC')
        if ($bypass -or $try -eq 3 -or -not $capErr) { return $r }
        Write-Host "   Captcha was wrong or expired. New captcha, try $($try + 1) of 3." -ForegroundColor Yellow
    }
}

# Logs in unless -Token was given; sets $script:Token.
function Connect-Qa([string]$IdentityUrl, [string]$UserName, [string]$Password, [string]$CaptchaBypass) {
    if ($script:Token) { return }
    $login = Invoke-Login $IdentityUrl.TrimEnd('/') $UserName $Password $CaptchaBypass
    $script:Token = if ($login.Json -and $login.Json.data) { "$($login.Json.data.token)" } else { "" }
    if (-not $script:Token) { throw "Login failed for '$UserName': HTTP $($login.Status) $($login.Text)" }
    Write-Host "Logged in as '$UserName'." -ForegroundColor Green
}

# Small real PDF (passes the FileRules magic-byte / %%EOF checks).
function New-TestPdf {
    $ascii = [System.Text.Encoding]::ASCII
    $pdf = New-Object byte[] 2048
    for ($i = 0; $i -lt $pdf.Length; $i++) { $pdf[$i] = 0x20 }
    $head = $ascii.GetBytes("%PDF-1.4`n1 0 obj << /Type /Catalog >> endobj`n"); [Array]::Copy($head, 0, $pdf, 0, $head.Length)
    $tail = $ascii.GetBytes("`n%%EOF`n"); [Array]::Copy($tail, 0, $pdf, $pdf.Length - $tail.Length, $tail.Length)
    return , $pdf
}

function Add-FormText($form, [string]$name, [string]$value) {
    $form.Add((New-Object System.Net.Http.StringContent($value, [System.Text.Encoding]::UTF8)), $name)
}

function Add-FormPdf($form, [string]$name, [string]$fileName) {
    $file = New-Object System.Net.Http.ByteArrayContent(, (New-TestPdf))
    $file.Headers.ContentType = [System.Net.Http.Headers.MediaTypeHeaderValue]::Parse("application/pdf")
    $form.Add($file, $name, $fileName)
}

function Write-Result([bool]$ok, [string]$text) {
    if ($ok) { Write-Host "PASS  $text" -ForegroundColor Green } else { Write-Host "FAIL  $text" -ForegroundColor Red; if (-not $global:PtFirstFail) { $global:PtFirstFail = $text } }
}

# "{"isSuccess":..,"statusCode":..,"message":".."}" as one line
function Format-Body($r) {
    if ($r.Json -and $r.Json.message) { return "HTTP $($r.Status) isSuccess=$($r.Json.isSuccess) statusCode=$($r.Json.statusCode) message=$($r.Json.message)" }
    return "HTTP $($r.Status) $($r.Text)"
}

$script:Token = ""
$script:Client = $null
