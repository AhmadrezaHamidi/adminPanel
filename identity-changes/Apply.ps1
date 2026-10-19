<#
  Apply.ps1 - put the Identity changes (new and changed files vs Base) on your identityservice project.
  The files in .\identityservice have the same folder structure as the project. Each one is written in place:
    missing in the project -> ADD
    same content           -> SKIP
    different              -> REPLACE (the old file is backed up first)
  Files listed in REMOVED.txt (only from an earlier v2) are deleted, with a backup.
  Default is a report only; add -Apply to write. Backups: .\backup-<time>\

  Usage: double-click Apply.cmd, or
    Apply.cmd -Target "D:\Projects\Identity\identityservice"          (report)
    Apply.cmd -Target "D:\Projects\Identity\identityservice" -Apply   (write)
  -Target may be any folder inside the project; the root is found by IdentityService.sln.
#>
param([string]$Target = 'D:\Projects\Identity\identityservice', [switch]$Apply)
$ErrorActionPreference = 'Stop'
$Here = $PSScriptRoot
$Source = Join-Path $Here 'identityservice'
if (-not (Test-Path $Target)) { throw "Folder '$Target' not found." }
$Target = (Resolve-Path $Target).Path
$given = $Target
while ($Target -and -not (Test-Path (Join-Path $Target 'IdentityService.sln'))) { $Target = Split-Path $Target -Parent }
if (-not $Target) { throw "No IdentityService.sln in '$given' or its parent folders." }

function Norm([string]$path) {
  $t = [IO.File]::ReadAllText($path, (New-Object System.Text.UTF8Encoding($false)))
  return $t.TrimStart([char]0xFEFF).Replace("`r`n", "`n")
}
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$backup = Join-Path $Here "backup-$stamp"
$rows = New-Object System.Collections.Generic.List[object]

foreach ($f in Get-ChildItem $Source -Recurse -File) {
  $rel = $f.FullName.Substring($Source.Length + 1)
  $tp = Join-Path $Target $rel
  if (-not (Test-Path $tp)) { $action = 'ADD' }
  elseif ((Norm $tp) -ceq (Norm $f.FullName)) { $action = 'SKIP' }
  else { $action = 'REPLACE' }
  $rows.Add([pscustomobject]@{ Action = $action; File = $rel; From = $f.FullName })
}
foreach ($line in Get-Content (Join-Path $Here 'REMOVED.txt')) {
  $rel = $line.Trim().Replace('/', [IO.Path]::DirectorySeparatorChar)
  if ($rel -and (Test-Path (Join-Path $Target $rel))) { $rows.Add([pscustomobject]@{ Action = 'DELETE'; File = $rel; From = $null }) }
}

if ($Apply) {
  foreach ($r in $rows | Where-Object Action -ne 'SKIP') {
    $tp = Join-Path $Target $r.File
    if (Test-Path $tp) {
      $bk = Join-Path $backup $r.File
      New-Item -ItemType Directory -Force (Split-Path $bk -Parent) | Out-Null
      Copy-Item $tp $bk -Force
    }
    if ($r.Action -eq 'DELETE') { Remove-Item $tp -Force; continue }
    New-Item -ItemType Directory -Force (Split-Path $tp -Parent) | Out-Null
    Copy-Item $r.From $tp -Force
  }
}

$report = New-Object System.Collections.Generic.List[string]
$report.Add("Identity changes -> $Target   $(if ($Apply) { 'APPLIED' } else { 'REPORT ONLY (add -Apply to write)' })")
foreach ($a in 'REPLACE', 'ADD', 'DELETE', 'SKIP') {
  $g = @($rows | Where-Object Action -eq $a)
  if (-not $g.Count) { continue }
  $report.Add(''); $report.Add("== $a ($($g.Count))")
  if ($a -ne 'SKIP') { foreach ($r in $g) { $report.Add("   $($r.File)") } }
}
if ($Apply -and (Test-Path $backup)) { $report.Add(''); $report.Add("Backup of replaced/deleted files: $backup") }
$report | Set-Content (Join-Path $Here "report-$stamp.txt") -Encoding UTF8
foreach ($l in $report) { Write-Host $l -ForegroundColor $(if ($l -like '== SKIP*') { 'DarkGray' } elseif ($l -like '==*') { 'Green' } else { 'Gray' }) }
