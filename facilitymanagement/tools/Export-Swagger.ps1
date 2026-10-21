<#
  Export-Swagger.ps1 - swagger.json of the Facility Management panel (Admin.Api), saved byte-for-byte (UTF-8).

  Why: the frontend received a swagger file whose Persian text was double-encoded (UTF-8 -> cp1257 -> UTF-8, "ŲŖŲ³Ł‡...").
  That happens when the JSON is read as text with the Windows code page and written again (Invoke-RestMethod | ConvertTo-Json |
  Out-File, copy/paste from a console, Notepad "ANSI"). -OutFile writes the response bytes unchanged, so the file stays UTF-8.

  Usage:  powershell -File facilitymanagement\tools\Export-Swagger.ps1 [-Url http://localhost:55454/swagger/v2/swagger.json] [-Out facility-swagger.json]
#>
param(
  [string]$Url = 'http://localhost:55454/swagger/v2/swagger.json',
  [string]$Out = 'facility-swagger.json'
)
$ErrorActionPreference = 'Stop'
Invoke-WebRequest -Uri $Url -OutFile $Out -UseBasicParsing

# Check: the file must be valid UTF-8 JSON and contain Persian letters, not mojibake.
$text = [IO.File]::ReadAllText((Resolve-Path $Out), [Text.UTF8Encoding]::new($false, $true))
$null = $text | ConvertFrom-Json
if ($text -match 'Ų|Ł') { throw "Swagger text looks double-encoded (found Ų/Ł). Do not open/save it with a non-UTF-8 editor." }
if ($text -notmatch '[؀-ۿ]') { Write-Warning 'No Persian text found in the swagger file.' }
"Saved $Out ($((Get-Item $Out).Length) bytes, UTF-8)"
