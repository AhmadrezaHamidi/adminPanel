<#
  Build-LocalPackage.ps1 - packs the LOCAL DEV OmidBank.Common 14.4.4 into %USERPROFILE%\.nuget\local-omidbank
  and clears only that version from the NuGet cache, so the next restore picks the local copy.
  Never publish this package. See README.md.
#>
param([string]$Version = '14.4.4')
$ErrorActionPreference = 'Stop'
$feed  = Join-Path $env:USERPROFILE '.nuget\local-omidbank'
$cache = Join-Path $env:USERPROFILE ('.nuget\packages\omidbank.common\' + $Version)
New-Item -ItemType Directory -Force $feed | Out-Null
dotnet pack (Join-Path $PSScriptRoot 'OmidBank.Common.Local.csproj') -c Release -o $feed -p:Version=$Version -nologo -v q
if ($LASTEXITCODE) { throw 'pack failed' }
if (Test-Path $cache) { Remove-Item $cache -Recurse -Force }
"Packed to $feed"
"Restore Identity with:"
"  dotnet restore identityservice\IdentityService.sln --configfile tools\OmidBank.Common.Local\NuGet.Local.config"
