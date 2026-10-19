<#
  Apply-IdentityChanges.ps1 - apply the admin-panel changes of identityservice (Base export -> branch v2)
  onto your real identityservice project.

  What counts as "the changes": every file under identityservice\ in v2 that is new or different from the
  Base export (commit ef14208, branch identityservice-base). Nothing else in your project is touched.

  Per file:
    new file, missing in your project      -> copied
    new file, already in your project      -> same content: skipped; different: kept, new one saved as <file>.adminpanel-new
    changed file, yours == Base            -> replaced with the v2 version
    changed file, yours == v2              -> skipped (already applied)
    changed file, you changed it too       -> 3-way merge (git merge-file); conflicts are left as <<<<<<< markers
    you applied an earlier v2 (commit 50fb867 or ee5f463) -> files still equal to that version are replaced, and the
                                       files it added that are no longer used (Permission*, Outbox, 01, 06, FacilityPermissionKeys) are removed
  Line endings and UTF-8 BOM of your files are kept.

  Works from a git clone (uses the git history) or from a ZIP download without .git (uses the Base and earlier-v2
  files shipped in scripts\identity-package; git is then optional and only used for 3-way merges).

  Default is a DRY RUN: nothing is written, you get the report. Add -Apply to write.
  Before writing, every file that will be overwritten is copied to <Repo>\local-run\apply-backup-<time>\.

  Usage (from the repo folder; the script is in scripts\). The .cmd runs the script without changing the PowerShell execution policy
  (fixes "cannot be loaded because running scripts is disabled on this system"):
    .\scripts\Apply-IdentityChanges.cmd -Target "D:\Projects\Identity\identityservice"
    .\scripts\Apply-IdentityChanges.cmd -Target "D:\Projects\Identity\identityservice" -Apply
  or directly:
    powershell -ExecutionPolicy Bypass -File .\scripts\Apply-IdentityChanges.ps1 -Target "D:\Projects\Identity\identityservice" -Apply
  -Target may also be a folder inside the project (e.g. ...\identityservice\src\IdentityService.Infrastructure):
  the project root is found by walking up to IdentityService.sln.

  Parameters:
    -Target         your real identityservice folder (the one with IdentityService.sln), or any folder inside it
                    (default D:\Projects\Identity\identityservice, or ~\Projects\Identity\identityservice without D:)
    -Only           apply only files under this path of identityservice (e.g. src\IdentityService.Infrastructure).
                    Warning: the other projects changed too; applying one project alone usually does not build.
    -Repo           this repo (default: the parent of this script's scripts folder)
    -Apply          write the changes (otherwise dry run)
    -IncludeTools   also copy tools\PanelBuildCheck (mock OmidBank build; not needed in the real project)
    -SkipDocs       do not copy CHANGES-*.md
    -Force          apply even if the target git repo has uncommitted changes
    -BuildPackage   (maintainers, in a git clone) rewrite scripts\identity-package from the git history, then exit
#>
param(
  [string]$Target = '',
  [string]$Repo = '',
  [switch]$Apply,
  [string]$Only = '',
  [switch]$IncludeTools,
  [switch]$SkipDocs,
  [switch]$Force,
  [switch]$BuildPackage
)
$ErrorActionPreference = 'Stop'
$BaseCommit = 'ef14208'            # "Base: identityservice as exported on 2026-10-17"
$BaseBranch = 'identityservice-base'
$PrevCommits = '50fb867', 'ee5f463'   # earlier published v2 (separate Permission tables; first merge); a project that applied one is upgraded too

function Native([scriptblock]$Command) {
  $previous = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
  try { & $Command } finally { $ErrorActionPreference = $previous }
}
function Say($color, $text) { Write-Host $text -ForegroundColor $color }

if (-not $Repo) { $Repo = Split-Path $PSScriptRoot -Parent }   # script lives in <repo>\scripts
if (-not $Target) {
  $projects = if (Test-Path 'D:\') { 'D:\Projects' } else { Join-Path $HOME 'Projects' }
  $Target = Join-Path $projects 'Identity\identityservice'
}
$Repo = (Resolve-Path $Repo).Path
$HasGit = [bool](Get-Command git -ErrorAction SilentlyContinue)
$UseGit = $HasGit -and (Test-Path "$Repo/.git")
$Package = Join-Path $PSScriptRoot 'identity-package'
if (-not (Test-Path (Join-Path $Repo 'identityservice'))) { throw "No identityservice folder in '$Repo'. Pass -Repo with the adminPanel folder." }

# ---------------------------------------------------------------- -BuildPackage: files needed to run without git
if ($BuildPackage) {
  if (-not $UseGit) { throw '-BuildPackage needs a git clone of the repo and git in PATH.' }
  $tmp = Join-Path ([IO.Path]::GetTempPath()) ("identity-package-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
  New-Item -ItemType Directory -Force $tmp | Out-Null
  Native { git -C $Repo archive --format=zip -o "$tmp/base.zip" $BaseCommit }
  if ($LASTEXITCODE -ne 0) { throw "Base commit $BaseCommit not found. Run: git -C `"$Repo`" fetch origin $BaseBranch" }
  Native { git -C $Repo archive --format=zip -o "$tmp/new.zip" HEAD identityservice }
  Expand-Archive "$tmp/base.zip" "$tmp/base" -Force; Expand-Archive "$tmp/new.zip" "$tmp/new" -Force
  $nr = Join-Path $tmp 'new/identityservice'
  if (Test-Path $Package) { Remove-Item $Package -Recurse -Force }
  New-Item -ItemType Directory -Force $Package | Out-Null
  $same = New-Object System.Collections.Generic.List[string]
  foreach ($f in Get-ChildItem $nr -Recurse -File) {
    $rel = $f.FullName.Substring($nr.Length + 1).Replace('\', '/')
    if ($rel -like 'tools/*') { continue }
    $b = Join-Path "$tmp/base" $rel
    if (-not (Test-Path $b)) { continue }
    if ((Get-FileHash $b).Hash -eq (Get-FileHash $f.FullName).Hash) { $same.Add($rel); continue }
    $dst = Join-Path "$Package/base" $rel; New-Item -ItemType Directory -Force (Split-Path $dst -Parent) | Out-Null; Copy-Item $b $dst
  }
  $same | Sort-Object | Set-Content (Join-Path $Package 'unchanged.txt') -Encoding UTF8
  foreach ($prev in $PrevCommits) {
    Native { git -C $Repo archive --format=zip -o "$tmp/prev-$prev.zip" $prev identityservice }
    if ($LASTEXITCODE -ne 0) { continue }
    Expand-Archive "$tmp/prev-$prev.zip" "$tmp/prev-$prev" -Force
    $pr = Join-Path $tmp "prev-$prev/identityservice"
    foreach ($f in Get-ChildItem $pr -Recurse -File) {
      $rel = $f.FullName.Substring($pr.Length + 1).Replace('\', '/')
      if ($rel -like 'tools/*') { continue }   # tools are not applied without -IncludeTools
      $n = Join-Path $nr $rel
      if ((Test-Path $n) -and (Get-FileHash $n).Hash -eq (Get-FileHash $f.FullName).Hash) { continue }   # same as v2: not needed
      $dst = Join-Path "$Package/prev-$prev" $rel; New-Item -ItemType Directory -Force (Split-Path $dst -Parent) | Out-Null; Copy-Item $f.FullName $dst
    }
  }
  "$(git -C $Repo rev-parse --short HEAD)" | Set-Content (Join-Path $Package 'version.txt') -Encoding UTF8
  Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
  Say Green "Package written to $Package"
  return
}
if (-not $UseGit -and -not (Test-Path (Join-Path $Package 'unchanged.txt'))) {
  throw "No .git in '$Repo' and no package in '$Package'. Download the whole repo again (it includes scripts\identity-package) or clone it with git."
}
$Version = if ($UseGit) { "$(git -C $Repo rev-parse --short HEAD)" } else { (Get-Content (Join-Path $Package 'version.txt') -TotalCount 1).Trim() + ' (ZIP copy)' }
if (-not (Test-Path $Target)) { throw "Folder '$Target' not found. Pass -Target with your real identityservice folder." }
$Target = (Resolve-Path $Target).Path
$given = $Target
while ($Target -and -not (Test-Path (Join-Path $Target 'IdentityService.sln'))) { $Target = Split-Path $Target -Parent }
if (-not $Target) { throw "No IdentityService.sln in '$given' or its parent folders. Pass -Target with your real identityservice folder." }
if ($given -ne $Target) { Say Yellow "Project root (IdentityService.sln) found at $Target; all changed files of the project are applied (use -Only to limit)." }
$Only = $Only.Trim().TrimStart('.', '\', '/').Replace('/', '\').TrimEnd('\')
Say Cyan "Repo:   $Repo  (v2 = $Version)"
Say Cyan "Target: $Target"
Say Cyan "Mode:   $(if ($Apply) { 'APPLY (files will be written)' } else { 'DRY RUN (nothing is written; add -Apply)' })"

# ---------------------------------------------------------------- base commit available?
if ($UseGit) { Native { git -C $Repo cat-file -e "$BaseCommit^{commit}" 2>$null } }
if ($UseGit -and $LASTEXITCODE -ne 0) {
  Native { git -C $Repo fetch origin $BaseBranch 2>&1 | Out-Null }
  Native { git -C $Repo cat-file -e "$BaseCommit^{commit}" 2>$null }
  if ($LASTEXITCODE -ne 0) { throw "Base commit $BaseCommit not found. Run: git -C `"$Repo`" fetch origin $BaseBranch" }
}

# ---------------------------------------------------------------- target git state
$targetIsGit = $false
if ($HasGit) { Native { git -C $Target rev-parse --is-inside-work-tree *> $null } }
if ($HasGit -and $LASTEXITCODE -eq 0) {
  $targetIsGit = $true
  $dirty = Native { git -C $Target status --porcelain }
  if ($dirty) {
    Say Yellow "Target has uncommitted changes ($(@($dirty).Count) files)."
    if ($Apply -and -not $Force) { throw 'Commit or stash them first (or pass -Force), so the merge can be reviewed and undone with git.' }
  }
  Say Cyan "Target branch: $(Native { git -C $Target rev-parse --abbrev-ref HEAD })"
}

# ---------------------------------------------------------------- extract Base and v2 (binary safe)
$work = Join-Path ([IO.Path]::GetTempPath()) ("apply-identity-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory -Force "$work/base", "$work/new", "$work/merge" | Out-Null
$unchanged = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
$prevRoots = @()
if (-not $UseGit) {
  # ZIP copy: v2 = this folder; Base and earlier v2 = only the files that differ, shipped in scripts\identity-package
  $baseDir = Join-Path $Package 'base'
  $newRoot = Join-Path $Repo 'identityservice'
  foreach ($l in Get-Content (Join-Path $Package 'unchanged.txt')) { if ($l.Trim()) { [void]$unchanged.Add($l.Trim().Replace('\', '/')) } }
  foreach ($prev in $PrevCommits) { $pd = Join-Path $Package "prev-$prev"; if (Test-Path $pd) { $prevRoots += $pd } }
} else {
$baseDir = "$work/base"
Native { git -C $Repo archive --format=zip -o "$work/base.zip" $BaseCommit }
if ($LASTEXITCODE -ne 0) { throw 'git archive of Base failed.' }
Native { git -C $Repo archive --format=zip -o "$work/new.zip" HEAD identityservice }
if ($LASTEXITCODE -ne 0) { throw 'git archive of v2 failed.' }
Expand-Archive "$work/base.zip" "$work/base" -Force
Expand-Archive "$work/new.zip" "$work/new" -Force
$newRoot = Join-Path $work 'new/identityservice'
foreach ($prev in $PrevCommits) {
  Native { git -C $Repo cat-file -e "$prev^{commit}" 2>$null }
  if ($LASTEXITCODE -ne 0) { Say Yellow "Earlier v2 ($prev) not in this repo: files of that version are not detected."; continue }
  Native { git -C $Repo archive --format=zip -o "$work/prev-$prev.zip" $prev identityservice }
  if ($LASTEXITCODE -eq 0) { Expand-Archive "$work/prev-$prev.zip" "$work/prev-$prev" -Force; $prevRoots += (Join-Path $work "prev-$prev/identityservice") }
}
}

$utf8 = New-Object System.Text.UTF8Encoding($false)
function ReadNorm([string]$path) {
  # text without BOM and with LF line endings, for comparing and merging
  $t = [IO.File]::ReadAllText($path, $utf8)
  if ($t.Length -gt 0 -and $t[0] -eq [char]0xFEFF) { $t = $t.Substring(1) }
  return $t.Replace("`r`n", "`n")
}
function StyleOf([string]$path) {
  $bytes = [IO.File]::ReadAllBytes($path)
  $bom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
  $crlf = [Text.Encoding]::UTF8.GetString($bytes).Contains("`r`n")
  return @{ Bom = $bom; Crlf = $crlf }
}
function WriteStyled([string]$path, [string]$text, $style) {
  if ($style.Crlf) { $text = $text.Replace("`n", "`r`n") }
  New-Item -ItemType Directory -Force (Split-Path $path -Parent) | Out-Null
  [IO.File]::WriteAllText($path, $text, (New-Object System.Text.UTF8Encoding($style.Bom)))
}
$binaryExt = '.png', '.jpg', '.jpeg', '.gif', '.ico', '.pdf', '.zip', '.dll', '.exe', '.xlsx', '.docx', '.woff', '.woff2'
function IsBinary([string]$p) { $binaryExt -contains [IO.Path]::GetExtension($p).ToLowerInvariant() }

# ---------------------------------------------------------------- classify
function SameFile([string]$a, [string]$b) {
  (Test-Path $a) -and (Test-Path $b) -and ((Get-FileHash $a).Hash -eq (Get-FileHash $b).Hash)
}
function SameText([string]$a, [string]$b) {
  (Test-Path $a) -and (Test-Path $b) -and ((ReadNorm $a) -ceq (ReadNorm $b))
}
function MatchesAny([string]$file, [string[]]$candidates, [bool]$isText) {
  foreach ($c in $candidates) { if (($isText -and (SameText $file $c)) -or (SameFile $file $c)) { return $true } }
  return $false
}
$files = @(Get-ChildItem $newRoot -Recurse -File | ForEach-Object { $_.FullName.Substring($newRoot.Length + 1) })
foreach ($root in $prevRoots) {
  $files += @(Get-ChildItem $root -Recurse -File | ForEach-Object { $_.FullName.Substring($root.Length + 1) })
}
$files = @($files | Sort-Object -Unique)
$rows = New-Object System.Collections.Generic.List[object]
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$backup = Join-Path $Repo "local-run/apply-backup-$stamp"

foreach ($rel in $files) {
  if (-not $IncludeTools -and $rel -match '^tools[\\/]') { continue }
  if ($Only -and -not ($rel.Replace('/', '\') + '\').StartsWith($Only + '\', [StringComparison]::OrdinalIgnoreCase)) { continue }
  if ($SkipDocs -and $rel -like 'CHANGES-*.md') { continue }
  $np = Join-Path $newRoot $rel
  $bp = if ($unchanged.Contains($rel.Replace('\', '/'))) { $np } else { Join-Path $baseDir $rel }   # unchanged: Base = v2
  $tp = Join-Path $Target $rel
  $pps = @($prevRoots | ForEach-Object { Join-Path $_ $rel } | Where-Object { Test-Path $_ })
  $inBase = Test-Path $bp
  $isText = -not (IsBinary $rel)

  # file of the earlier v2 that is no longer used
  if (-not (Test-Path $np)) {
    if ($inBase -or -not (Test-Path $tp)) { continue }
    if (MatchesAny $tp $pps $isText) {
      $rows.Add([pscustomobject]@{ Action = 'REMOVE (earlier v2 file)'; File = $rel; Note = ''; Merged = $null; Style = $null })
    } else {
      $rows.Add([pscustomobject]@{ Action = 'REMOVE manually'; File = $rel; Note = 'earlier v2 file, changed by you; no longer used'; Merged = $null; Style = $null })
    }
    continue
  }
  $yoursIsPrev = $pps.Count -and (Test-Path $tp) -and -not (MatchesAny $tp @($np) $isText) -and (MatchesAny $tp $pps $isText)
  if ($inBase -and (SameFile $bp $np) -and -not $yoursIsPrev) { continue }     # unchanged between Base and v2

  $action = ''; $note = ''; $merged = $null; $style = $null
  if ($yoursIsPrev) {
    $action = 'REPLACE'; $note = 'was the earlier v2 version'
    if ($isText) { $merged = ReadNorm $np; $style = StyleOf $tp }
  } elseif (-not (Test-Path $tp)) {
    $action = if ($inBase) { 'COPY (missing in target)' } else { 'ADD' }
  } elseif (IsBinary $rel) {
    if ((Get-FileHash $tp).Hash -eq (Get-FileHash $np).Hash) { $action = 'SKIP (same)' } else { $action = 'KEEP + .adminpanel-new'; $note = 'binary file differs' }
  } else {
    $yoursText = ReadNorm $tp; $newText = ReadNorm $np; $style = StyleOf $tp
    if ($yoursText -ceq $newText) { $action = 'SKIP (already applied)' }
    elseif (-not $inBase) { $action = 'KEEP + .adminpanel-new'; $note = 'file already exists in your project with other content' }
    else {
      $baseText = ReadNorm $bp
      if ($yoursText -ceq $baseText) { $action = 'REPLACE'; $merged = $newText }
      elseif (-not $HasGit) { $action = 'KEEP + .adminpanel-new'; $note = 'you changed this file too; install git for an automatic 3-way merge, or merge by hand' }
      else {
        # git merge-file writes the result into the first file itself (no console re-encoding of Persian text)
        $mo = Join-Path "$work/merge" 'yours'; $mb = Join-Path "$work/merge" 'base'; $mn = Join-Path "$work/merge" 'new'
        [IO.File]::WriteAllText($mo, $yoursText, $utf8); [IO.File]::WriteAllText($mb, $baseText, $utf8); [IO.File]::WriteAllText($mn, $newText, $utf8)
        Native { git merge-file -L yours -L base -L admin-panel $mo $mb $mn 2>$null }
        $conflicts = $LASTEXITCODE
        if ($conflicts -lt 0) { throw "git merge-file failed on $rel" }
        $merged = ReadNorm $mo
        if ($conflicts -eq 0 -and $merged -ceq $yoursText) { $action = 'SKIP (already applied)'; $note = 'your own changes kept' }
        elseif ($conflicts -eq 0) { $action = 'MERGE (clean)'; $note = 'you changed this file after the export; both changes kept' }
        else { $action = 'MERGE (CONFLICT)'; $note = "$conflicts conflict(s): search for <<<<<<< yours" }
      }
    }
  }
  $rows.Add([pscustomobject]@{ Action = $action; File = $rel; Note = $note; Merged = $merged; Style = $style })
}

# ---------------------------------------------------------------- write
if ($Apply) {
  foreach ($r in $rows) {
    $np = Join-Path $newRoot $r.File; $tp = Join-Path $Target $r.File
    if ($r.Action -like 'SKIP*') { continue }
    if (Test-Path $tp) {
      $bk = Join-Path $backup $r.File
      New-Item -ItemType Directory -Force (Split-Path $bk -Parent) | Out-Null
      Copy-Item $tp $bk -Force
    }
    switch -Wildcard ($r.Action) {
      'ADD'            { New-Item -ItemType Directory -Force (Split-Path $tp -Parent) | Out-Null; Copy-Item $np $tp -Force }
      'COPY*'          { New-Item -ItemType Directory -Force (Split-Path $tp -Parent) | Out-Null; Copy-Item $np $tp -Force }
      'KEEP*'          { Copy-Item $np "$tp.adminpanel-new" -Force }
      'REPLACE'        { if ($null -eq $r.Merged) { Copy-Item $np $tp -Force } else { WriteStyled $tp $r.Merged $r.Style } }
      'REMOVE (earlier*' { Remove-Item $tp -Force }
      'MERGE*'         { WriteStyled $tp $r.Merged $r.Style }
    }
  }
}

# ---------------------------------------------------------------- report
$order = 'MERGE (CONFLICT)', 'KEEP + .adminpanel-new', 'REMOVE manually', 'MERGE (clean)', 'REPLACE', 'REMOVE (earlier v2 file)', 'COPY (missing in target)', 'ADD', 'SKIP (already applied)', 'SKIP (same)'
$report = New-Object System.Collections.Generic.List[string]
$report.Add("Apply-IdentityChanges  $(Get-Date -Format s)  $(if ($Apply) { 'APPLIED' } else { 'DRY RUN' })")
$report.Add("Repo $Repo (v2 $Version, Base $BaseCommit)  ->  Target $Target")
$report.Add('')
foreach ($a in $order) {
  $group = @($rows | Where-Object Action -eq $a)
  if (-not $group.Count) { continue }
  $report.Add("== $a  ($($group.Count))")
  foreach ($r in $group) { $report.Add("   $($r.File)$(if ($r.Note) { "   <- $($r.Note)" })") }
  $report.Add('')
}
$conflictCount = @($rows | Where-Object { $_.Action -eq 'MERGE (CONFLICT)' -or $_.Action -like 'KEEP*' -or $_.Action -eq 'REMOVE manually' }).Count
$report.Add('Next steps:')
if (-not $Apply) { $report.Add('  1. Review the list above, then run again with -Apply.') }
else {
  $report.Add("  1. Backup of overwritten files: $backup")
  if ($conflictCount) { $report.Add("  2. Resolve $conflictCount file(s) marked CONFLICT / .adminpanel-new / REMOVE manually above.") }
  $report.Add('  3. dotnet build IdentityService.sln  (OmidBank.Common feed needed)')
  $report.Add('  4. On a DEV database run Database\01b, 02, 03, 04, 05 in order (see Database\ and CHANGES-AdminPanel.md).')
  $report.Add('     They only add; nothing of Base is dropped. 08_test_users.sql and 08b_more_test_data.sql are for DEV only; 09 has ready-made access queries.')
  if ($targetIsGit) { $report.Add("  5. git -C `"$Target`" status   (review the diff; undo with git checkout / git clean)") }
}
New-Item -ItemType Directory -Force (Join-Path $Repo 'local-run') | Out-Null
$reportPath = Join-Path $Repo "local-run/apply-identity-$stamp.txt"
$report | Set-Content $reportPath -Encoding UTF8
foreach ($line in $report) {
  $color = if ($line -match 'CONFLICT|adminpanel-new|REMOVE manually') { 'Red' } elseif ($line -match '^== (MERGE|REPLACE|REMOVE|ADD|COPY)') { 'Green' } elseif ($line -match '^== SKIP') { 'DarkGray' } else { 'Gray' }
  Write-Host $line -ForegroundColor $color
}
Say Cyan "Report: $reportPath"
Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
