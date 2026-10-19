<#
  Apply.ps1 - put the Identity changes (new and changed files vs Base) on your identityservice project.
  The files in .\identityservice have the same folder structure as the project. Each one is written in place:
    missing in the project -> ADD
    same content           -> SKIP
    different              -> REPLACE (the old file is backed up first)
  Files listed in REMOVED.txt (only from an earlier v2) are deleted, with a backup.
  Duplicate classes: a .cs file of your project at another path that declares a class (same namespace and name)
  that a new file also declares would not build. If every type in that old file is in the new files, it is
  deleted (DUPLICATE, with a backup); if it also has other types, it is listed as DUPLICATE (manual) to fix by hand.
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

# ---------------------------------------------------------------- duplicate classes (same type in another file of your project)
function TypesOf([string]$path) {
  $text = [IO.File]::ReadAllText($path)
  $text = [regex]::Replace($text, '(?s)/\*.*?\*/', '')
  $text = [regex]::Replace($text, '(?m)//.*$', '')
  $m = [regex]::Match($text, '(?m)^\s*namespace\s+([\w.]+)\s*(;)?')
  $ns = if ($m.Success) { $m.Groups[1].Value } else { '' }
  # top-level types only: no indent with "namespace X;", one level with "namespace X { }"
  $indent = if ($m.Success -and -not $m.Groups[2].Success) { '(?: {4}|\t)' } else { '' }
  $rx = '(?m)^' + $indent + '(?:\[[^\]\r\n]*\]\s*)*(?:(?:public|internal|private|protected|static|sealed|abstract|partial|readonly|unsafe|file)\s+)*(?:record\s+(?:class\s+|struct\s+)?|class\s+|interface\s+|enum\s+|struct\s+)(\w+)'
  return @([regex]::Matches($text, $rx) | ForEach-Object { "$ns.$($_.Groups[1].Value)" } | Sort-Object -Unique)
}
$packageRel = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
$newTypes = @{}
foreach ($f in Get-ChildItem $Source -Recurse -File -Filter *.cs) {
  $rel = $f.FullName.Substring($Source.Length + 1)
  [void]$packageRel.Add($rel)
  foreach ($t in TypesOf $f.FullName) { $newTypes[$t] = $rel }
}
$deleting = @($rows | Where-Object Action -eq 'DELETE' | ForEach-Object { $_.File })
foreach ($f in Get-ChildItem $Target -Recurse -File -Filter *.cs) {
  $rel = $f.FullName.Substring($Target.Length + 1)
  if ($rel -match '(^|[\\/])(bin|obj)[\\/]' -or $packageRel.Contains($rel) -or $deleting -contains $rel) { continue }
  $types = @(TypesOf $f.FullName)
  $dups = @($types | Where-Object { $newTypes.ContainsKey($_) })
  if (-not $dups.Count) { continue }
  $with = ($dups | ForEach-Object { "$_ -> $($newTypes[$_])" }) -join '; '
  if ($dups.Count -eq $types.Count) {
    $rows.Add([pscustomobject]@{ Action = 'DUPLICATE'; File = $rel; From = $null; Note = $with })
  } else {
    $rows.Add([pscustomobject]@{ Action = 'DUPLICATE (manual)'; File = $rel; From = $null; Note = "remove these types by hand: $with" })
  }
}

if ($Apply) {
  foreach ($r in $rows | Where-Object { $_.Action -ne 'SKIP' -and $_.Action -ne 'DUPLICATE (manual)' }) {
    $tp = Join-Path $Target $r.File
    if (Test-Path $tp) {
      $bk = Join-Path $backup $r.File
      New-Item -ItemType Directory -Force (Split-Path $bk -Parent) | Out-Null
      Copy-Item $tp $bk -Force
    }
    if ($r.Action -eq 'DELETE' -or $r.Action -eq 'DUPLICATE') { Remove-Item $tp -Force; continue }
    New-Item -ItemType Directory -Force (Split-Path $tp -Parent) | Out-Null
    Copy-Item $r.From $tp -Force
  }
}

$report = New-Object System.Collections.Generic.List[string]
$report.Add("Identity changes -> $Target   $(if ($Apply) { 'APPLIED' } else { 'REPORT ONLY (add -Apply to write)' })")
foreach ($a in 'DUPLICATE (manual)', 'DUPLICATE', 'REPLACE', 'ADD', 'DELETE', 'SKIP') {
  $g = @($rows | Where-Object Action -eq $a)
  if (-not $g.Count) { continue }
  $report.Add(''); $report.Add("== $a ($($g.Count))")
  if ($a -ne 'SKIP') { foreach ($r in $g) { $report.Add("   $($r.File)$(if ($r.PSObject.Properties['Note'] -and $r.Note) { "   <- $($r.Note)" })") } }
}
if ($Apply -and (Test-Path $backup)) { $report.Add(''); $report.Add("Backup of replaced/deleted files: $backup") }
$report | Set-Content (Join-Path $Here "report-$stamp.txt") -Encoding UTF8
foreach ($l in $report) { Write-Host $l -ForegroundColor $(if ($l -like '== DUPLICATE (manual)*') { 'Red' } elseif ($l -like '== SKIP*') { 'DarkGray' } elseif ($l -like '==*') { 'Green' } else { 'Gray' }) }
