<#
  Apply.ps1 - copies files\identityservice\* onto -IdentityRoot and files\facilitymanagement\* onto -FacilityRoot,
  deletes the paths in deleted.txt. Every file it overwrites or deletes is backed up first to
  <root>\.change-backup\<package name>\. Whole files are replaced (no merging), so no duplicate classes.
#>
param(
  [string]$IdentityRoot = 'D:\Projects\Identity\identityservice',
  [string]$FacilityRoot = '',
  [switch]$WhatIf
)
$ErrorActionPreference = 'Stop'
$pkg = $PSScriptRoot
$name = Split-Path $pkg -Leaf
$roots = @{ identityservice = $IdentityRoot; facilitymanagement = $FacilityRoot }

function Resolve-Target([string]$rel) {
  $top, $rest = ($rel -replace '/', '\') -split '\\', 2
  $r = $roots[$top]
  if (-not $r) { $r = Read-Host "Folder of your '$top' project (empty = skip)"; $roots[$top] = $r }
  if (-not $r) { return $null }
  if (-not (Test-Path $r)) { throw "Not found: $r" }
  return @{ Root = $r; Path = Join-Path $r $rest; Rel = $rest }
}
function Backup($t) {
  if (Test-Path $t.Path) {
    $b = Join-Path $t.Root (Join-Path ".change-backup\$name" $t.Rel)
    New-Item -ItemType Directory -Force (Split-Path $b) | Out-Null
    Copy-Item $t.Path $b -Force
  }
}

$files = Join-Path $pkg 'files'
$done = 0
if (Test-Path $files) {
  foreach ($f in Get-ChildItem $files -Recurse -File) {
    $t = Resolve-Target $f.FullName.Substring($files.Length + 1)
    if (-not $t) { continue }
    if ($WhatIf) { "would copy  $($t.Path)"; continue }
    Backup $t
    New-Item -ItemType Directory -Force (Split-Path $t.Path) | Out-Null
    Copy-Item $f.FullName $t.Path -Force
    "copied   $($t.Path)"; $done++
  }
}
foreach ($rel in Get-Content (Join-Path $pkg 'deleted.txt') -EA SilentlyContinue) {
  if (-not $rel) { continue }
  $t = Resolve-Target $rel
  if (-not $t -or -not (Test-Path $t.Path)) { continue }
  if ($WhatIf) { "would delete $($t.Path)"; continue }
  Backup $t
  Remove-Item $t.Path -Force
  "deleted  $($t.Path)"; $done++
}
"Done: $done file(s). Backup: <root>\.change-backup\$name"
