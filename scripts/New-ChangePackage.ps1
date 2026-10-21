<#
  New-ChangePackage.ps1 - after a push, make changes\<date>_<time>_<sha>\ with the backend files of one commit
  and an Apply script that copies them onto your own project (full files, backup first).

  Usage (repo root):  powershell -ExecutionPolicy Bypass -File scripts\New-ChangePackage.ps1 [-Commit HEAD]
  Output folder:      changes\yyyy-MM-dd_HHmm_<sha>\  files\..., deleted.txt, Apply.ps1, Apply.cmd, README.txt
#>
param(
  [string]$Commit = 'HEAD',
  [string[]]$Paths = @('identityservice', 'facilitymanagement')
)
$ErrorActionPreference = 'Stop'
$root = (git rev-parse --show-toplevel).Trim()
Set-Location $root
$sha = (git rev-parse --short $Commit).Trim()
$date = [DateTimeOffset]::Parse((git show -s --format=%cI $Commit).Trim()).LocalDateTime
$subject = (git show -s --format=%s $Commit).Trim()

$changed = @(); $deleted = @()
foreach ($line in (git show --name-status --format= --no-renames $Commit -- $Paths)) {
  if (-not $line) { continue }
  $status, $file = $line -split "`t", 2
  if ($status -eq 'D') { $deleted += $file } else { $changed += $file }
}
if (-not ($changed + $deleted)) { "No backend change in $sha ($($Paths -join ', '))"; return }

$pkg = Join-Path $root ("changes\{0:yyyy-MM-dd_HHmm}_{1}" -f $date, $sha)
$files = Join-Path $pkg 'files'
New-Item -ItemType Directory -Force $files | Out-Null

if ($changed) {
  # exact bytes of the commit's version, written by git (no PowerShell encoding involved)
  $env:GIT_INDEX_FILE = Join-Path $pkg '.index'
  try { git --work-tree="$files" checkout $Commit -- $changed } finally { Remove-Item $env:GIT_INDEX_FILE -Force -EA SilentlyContinue; Remove-Item Env:GIT_INDEX_FILE }
}
Set-Content (Join-Path $pkg 'deleted.txt') $deleted -Encoding UTF8
Set-Content (Join-Path $pkg 'README.txt') @(
  "Commit $sha  $($date.ToString('yyyy-MM-dd HH:mm'))", $subject, '',
  "Changed ($($changed.Count)):"; $changed | ForEach-Object { "  $_" }
  "Deleted ($($deleted.Count)):"; $deleted | ForEach-Object { "  $_" }
  '', 'Run Apply.cmd (double-click) or: powershell -ExecutionPolicy Bypass -File Apply.ps1 -IdentityRoot <path> -FacilityRoot <path>'
) -Encoding UTF8

Copy-Item (Join-Path $PSScriptRoot 'change-package\Apply.ps1') $pkg -Force
Copy-Item (Join-Path $PSScriptRoot 'change-package\Apply.cmd') $pkg -Force
"Package: $pkg  ($($changed.Count) changed, $($deleted.Count) deleted)"
