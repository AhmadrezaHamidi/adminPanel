<#
  Compare-Identity.ps1 - compare two identityservice folders (old = your real project, new = the adminPanel version)
  and pack the differences into one zip you can send for review.

  Nothing in either folder is changed.

  Usage:
    powershell -ExecutionPolicy Bypass -File .\Compare-Identity.ps1 `
      -New "C:\Users\3920747542\Downloads\adminPanel-2\adminPanel-2\identityservice" `
      -Old "D:\Projects\Identity\identityservice"

  Output (next to this script, or -Out):
    identity-diff-<time>.zip
      summary.txt     counts + list of files: only in new / only in old / changed / line-endings-only
      changes.diff    unified diff of every changed and new text file (needs git in PATH)
      new-files\      copies of the files that exist only in the new folder

  Left out on purpose (secrets and build output):
    bin, obj, .git, .vs, .idea, node_modules, packages, TestResults, local-run, *.user,
    appsettings*.json / *.pfx / *.snk / *.key (only their names are listed, never their content)
#>
param(
  [Parameter(Mandatory = $true)][string]$New,
  [Parameter(Mandatory = $true)][string]$Old,
  [string]$Out = ''
)
$ErrorActionPreference = 'Stop'
function Native([scriptblock]$Command) {
  $previous = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
  try { & $Command } finally { $ErrorActionPreference = $previous }
}

foreach ($p in $New, $Old) { if (-not (Test-Path $p)) { throw "Folder not found: $p" } }
$New = (Resolve-Path $New).Path.TrimEnd('\', '/')
$Old = (Resolve-Path $Old).Path.TrimEnd('\', '/')
if (-not $Out) { $Out = if ($PSScriptRoot) { $PSScriptRoot } else { (Get-Location).Path } }
Write-Host "New: $New" -ForegroundColor Cyan
Write-Host "Old: $Old" -ForegroundColor Cyan

$skipDirs = 'bin', 'obj', '.git', '.vs', '.idea', 'node_modules', 'packages', 'TestResults', 'local-run'
$secretPattern = '^(appsettings.*\.json|.*\.pfx|.*\.snk|.*\.key|.*\.p12|secrets\.json)$'
$binaryExt = '.png', '.jpg', '.jpeg', '.gif', '.ico', '.pdf', '.zip', '.dll', '.exe', '.xlsx', '.docx', '.woff', '.woff2', '.nupkg'

function ListFiles([string]$root) {
  $result = @{}
  $stack = New-Object System.Collections.Stack
  $stack.Push($root)
  while ($stack.Count) {
    $dir = $stack.Pop()
    foreach ($item in Get-ChildItem -LiteralPath $dir -Force) {
      if ($item.PSIsContainer) { if ($skipDirs -notcontains $item.Name) { $stack.Push($item.FullName) } }
      elseif ($item.Name -notlike '*.user') { $result[$item.FullName.Substring($root.Length + 1)] = $item.FullName }
    }
  }
  return $result
}
$utf8 = New-Object System.Text.UTF8Encoding($false)
function Norm([string]$path) {
  $t = [IO.File]::ReadAllText($path, $utf8)
  if ($t.Length -gt 0 -and $t[0] -eq [char]0xFEFF) { $t = $t.Substring(1) }
  return $t.Replace("`r`n", "`n")
}

$newFiles = ListFiles $New
$oldFiles = ListFiles $Old
$onlyNew = New-Object System.Collections.Generic.List[string]
$onlyOld = New-Object System.Collections.Generic.List[string]
$changed = New-Object System.Collections.Generic.List[string]
$eolOnly = New-Object System.Collections.Generic.List[string]
$secrets = New-Object System.Collections.Generic.List[string]

foreach ($rel in ($newFiles.Keys | Sort-Object)) {
  $name = Split-Path $rel -Leaf
  if ($name -match $secretPattern) { $secrets.Add("$rel  ($(if ($oldFiles.ContainsKey($rel)) { 'in both' } else { 'only in new' }))"); continue }
  if (-not $oldFiles.ContainsKey($rel)) { $onlyNew.Add($rel); continue }
  $a = $newFiles[$rel]; $b = $oldFiles[$rel]
  if (([IO.FileInfo]$a).Length -eq ([IO.FileInfo]$b).Length -and (Get-FileHash -LiteralPath $a).Hash -eq (Get-FileHash -LiteralPath $b).Hash) { continue }
  if ($binaryExt -contains [IO.Path]::GetExtension($rel).ToLowerInvariant()) { $changed.Add($rel); continue }
  if ((Norm $a) -ceq (Norm $b)) { $eolOnly.Add($rel) } else { $changed.Add($rel) }
}
foreach ($rel in ($oldFiles.Keys | Sort-Object)) {
  if ((Split-Path $rel -Leaf) -match $secretPattern) { if (-not $newFiles.ContainsKey($rel)) { $secrets.Add("$rel  (only in old)") }; continue }
  if (-not $newFiles.ContainsKey($rel)) { $onlyOld.Add($rel) }
}

# ---------------------------------------------------------------- pack
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$work = Join-Path ([IO.Path]::GetTempPath()) "identity-diff-$stamp"
New-Item -ItemType Directory -Force $work | Out-Null

foreach ($rel in $onlyNew) {
  $dest = Join-Path (Join-Path $work 'new-files') $rel
  New-Item -ItemType Directory -Force (Split-Path $dest -Parent) | Out-Null
  Copy-Item -LiteralPath $newFiles[$rel] $dest
}

$diffNote = 'changes.diff: not created (git not found in PATH)'
if (Get-Command git -ErrorAction SilentlyContinue) {
  $diffFile = Join-Path $work 'changes.diff'
  $parts = Join-Path $work 'diff-parts'
  New-Item -ItemType Directory -Force $parts | Out-Null
  $i = 0
  foreach ($rel in $changed) {
    if ($binaryExt -contains [IO.Path]::GetExtension($rel).ToLowerInvariant()) { continue }
    $i++
    $part = Join-Path $parts ("{0:D4}.diff" -f $i)
    # git writes the file itself (--output), so Persian text is not re-encoded by the console
    Native { git -c core.quotepath=false diff --no-index --ignore-cr-at-eol --no-color "--output=$part" -- $oldFiles[$rel] $newFiles[$rel] 2>$null }
  }
  $sb = New-Object System.Text.StringBuilder
  foreach ($f in Get-ChildItem $parts -Filter *.diff | Sort-Object Name) { [void]$sb.Append([IO.File]::ReadAllText($f.FullName, $utf8)) }
  $oldFwd = $Old.Replace('\', '/'); $newFwd = $New.Replace('\', '/')
  $oldTo = if ($oldFwd.StartsWith('/')) { '/old' } else { 'old' }; $newTo = if ($newFwd.StartsWith('/')) { '/new' } else { 'new' }
  $text = $sb.ToString().Replace($oldFwd, $oldTo).Replace($newFwd, $newTo).Replace($Old, 'old').Replace($New, 'new')
  [IO.File]::WriteAllText($diffFile, $text, $utf8)
  Remove-Item $parts -Recurse -Force
  $diffNote = "changes.diff: $i changed text file(s) (old -> new, line endings ignored)"
}

$summary = New-Object System.Collections.Generic.List[string]
$summary.Add("Compare-Identity  $(Get-Date -Format s)")
$summary.Add("new = $New")
$summary.Add("old = $Old")
$summary.Add('')
$summary.Add("only in new (added by the admin panel): $($onlyNew.Count)")
$summary.Add("only in old (your project only):        $($onlyOld.Count)")
$summary.Add("changed:                                $($changed.Count)")
$summary.Add("line endings / BOM only (ignored):      $($eolOnly.Count)")
$summary.Add("secret files (content NOT included):    $($secrets.Count)")
$summary.Add($diffNote)
foreach ($group in @(@('== CHANGED', $changed), @('== ONLY IN NEW', $onlyNew), @('== ONLY IN OLD', $onlyOld), @('== LINE ENDINGS ONLY', $eolOnly), @('== SECRET FILES (names only)', $secrets))) {
  $summary.Add(''); $summary.Add("$($group[0])  ($(@($group[1]).Count))")
  foreach ($f in $group[1]) { $summary.Add("   $f") }
}
$summary | Set-Content (Join-Path $work 'summary.txt') -Encoding UTF8

$zip = Join-Path $Out "identity-diff-$stamp.zip"
Compress-Archive -Path (Join-Path $work '*') -DestinationPath $zip -Force
Remove-Item $work -Recurse -Force

$summary | Select-Object -First 11 | ForEach-Object { Write-Host $_ }
Write-Host ''
Write-Host "Send this file: $zip" -ForegroundColor Green
