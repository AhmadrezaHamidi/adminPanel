<#
.SYNOPSIS
    Compares two project folders and lists what changed between them.

.DESCRIPTION
    Takes the path of a source (old / base) project and a target (new) project and reports
    every file that is Added, Removed or Modified in the target relative to the source.
    Files are matched by relative path and compared by SHA256 hash. Build output and
    dependency folders (node_modules, bin, obj, .git, ...) are skipped without being walked.

.PARAMETER SourcePath
    Folder of the base project (the "before" side).

.PARAMETER TargetPath
    Folder of the project to compare against the base (the "after" side).

.PARAMETER ExcludeDir
    Directory names to skip anywhere in the tree. Replaces the default list when given.

.PARAMETER ExcludeFile
    File name wildcards to skip (for example *.user, *.log). Replaces the default list when given.

.PARAMETER ShowDiff
    Also print a line-level diff for every modified text file.

.PARAMETER IncludeSame
    Also list files that are identical in both projects.

.PARAMETER IgnoreWhitespace
    Treat files as equal when they differ only in whitespace / line endings (text files only).

.PARAMETER OutFile
    Optional path of a text report. The console output is also written to this file.

.EXAMPLE
    .\Compare-Projects.ps1 -SourcePath C:\Work\ProjectA -TargetPath C:\Work\ProjectB

.EXAMPLE
    .\Compare-Projects.ps1 C:\Work\ProjectA C:\Work\ProjectB -ShowDiff -OutFile C:\Temp\diff.txt

.NOTES
    If scripts are blocked run once: Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$SourcePath,

    [Parameter(Mandatory = $true, Position = 1)]
    [string]$TargetPath,

    [string[]]$ExcludeDir = @('.git', '.vs', '.idea', '.vscode', 'node_modules', 'bin', 'obj', 'dist', 'build',
        'out', 'coverage', 'packages', '__pycache__', '.venv', 'venv', '.claude', 'TestResults'),

    [string[]]$ExcludeFile = @('*.user', '*.suo', '*.log', '*.pyc', 'Thumbs.db', '.DS_Store'),

    [switch]$ShowDiff,
    [switch]$IncludeSame,
    [switch]$IgnoreWhitespace,
    [string]$OutFile
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$script:TextExtensions = @('.cs', '.csproj', '.sln', '.props', '.targets', '.json', '.xml', '.config', '.yml', '.yaml',
    '.md', '.txt', '.ts', '.tsx', '.js', '.jsx', '.mjs', '.cjs', '.css', '.scss', '.html', '.htm', '.sql', '.py',
    '.ps1', '.psm1', '.sh', '.bat', '.cmd', '.http', '.env', '.ini', '.toml', '.editorconfig', '.gitignore',
    '.gitattributes', '.razor', '.cshtml', '.proto', '.xaml', '.resx', '.svg', '.csv')

function Resolve-Folder {
    param([string]$Path, [string]$Label)
    if (-not (Test-Path -LiteralPath $Path -PathType Container)) {
        throw "$Label folder not found: $Path"
    }
    return (Resolve-Path -LiteralPath $Path).ProviderPath.TrimEnd('\', '/')
}

# Walks the tree manually so excluded directories are never entered (node_modules can be huge).
function Get-FileMap {
    param([string]$Root)

    $map = @{}
    $pending = New-Object System.Collections.Generic.Stack[string]
    $pending.Push($Root)

    while ($pending.Count -gt 0) {
        $dir = $pending.Pop()

        foreach ($sub in [System.IO.Directory]::GetDirectories($dir)) {
            $name = [System.IO.Path]::GetFileName($sub)
            if ($ExcludeDir -contains $name) { continue }
            $pending.Push($sub)
        }

        foreach ($file in [System.IO.Directory]::GetFiles($dir)) {
            $name = [System.IO.Path]::GetFileName($file)
            $skip = $false
            foreach ($pattern in $ExcludeFile) {
                if ($name -like $pattern) { $skip = $true; break }
            }
            if ($skip) { continue }

            $relative = $file.Substring($Root.Length).TrimStart('\', '/')
            $map[$relative.ToLowerInvariant()] = [pscustomobject]@{ Relative = $relative; Full = $file }
        }
    }
    return $map
}

function Test-TextFile {
    param([string]$Path)
    $ext = [System.IO.Path]::GetExtension($Path).ToLowerInvariant()
    if ($script:TextExtensions -contains $ext) { return $true }
    if ([System.IO.Path]::GetFileName($Path).StartsWith('.')) { return $true }
    return $false
}

function Get-NormalizedText {
    param([string]$Path)
    $text = [System.IO.File]::ReadAllText($Path)
    return ($text -replace '\s+', ' ').Trim()
}

function Get-Sha256 {
    param([string]$Path)
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
}

function Test-FileChanged {
    param([string]$SourceFile, [string]$TargetFile)

    $sourceInfo = New-Object System.IO.FileInfo $SourceFile
    $targetInfo = New-Object System.IO.FileInfo $TargetFile

    if ($IgnoreWhitespace -and (Test-TextFile $SourceFile)) {
        return ((Get-NormalizedText $SourceFile) -ne (Get-NormalizedText $TargetFile))
    }

    if ($sourceInfo.Length -ne $targetInfo.Length) { return $true }
    return ((Get-Sha256 $SourceFile) -ne (Get-Sha256 $TargetFile))
}

function Get-LineDiff {
    param([string]$SourceFile, [string]$TargetFile)

    $before = [System.IO.File]::ReadAllLines($SourceFile)
    $after = [System.IO.File]::ReadAllLines($TargetFile)
    if ($IgnoreWhitespace) {
        $before = $before | ForEach-Object { $_.Trim() }
        $after = $after | ForEach-Object { $_.Trim() }
    }

    $result = New-Object System.Collections.Generic.List[string]
    $differences = Compare-Object -ReferenceObject $before -DifferenceObject $after
    foreach ($d in $differences) {
        if ($d.SideIndicator -eq '<=') { $result.Add('    - ' + $d.InputObject) }
        else { $result.Add('    + ' + $d.InputObject) }
    }
    return $result
}

$sourceRoot = Resolve-Folder -Path $SourcePath -Label 'Source'
$targetRoot = Resolve-Folder -Path $TargetPath -Label 'Target'

if ($sourceRoot -eq $targetRoot) { throw 'Source and target point to the same folder.' }

$report = New-Object System.Collections.Generic.List[string]
function Write-Report {
    param([string]$Text = '', [string]$Color = '')
    $report.Add($Text)
    if ($Color) { Write-Host $Text -ForegroundColor $Color } else { Write-Host $Text }
}

Write-Report "Source : $sourceRoot"
Write-Report "Target : $targetRoot"
Write-Report ("Skipping dirs: " + ($ExcludeDir -join ', '))
Write-Report ''
Write-Host 'Scanning folders...' -ForegroundColor DarkGray

$sourceMap = Get-FileMap -Root $sourceRoot
$targetMap = Get-FileMap -Root $targetRoot

$added = New-Object System.Collections.Generic.List[object]
$removed = New-Object System.Collections.Generic.List[object]
$modified = New-Object System.Collections.Generic.List[object]
$same = New-Object System.Collections.Generic.List[object]

foreach ($key in $targetMap.Keys) {
    if (-not $sourceMap.ContainsKey($key)) { $added.Add($targetMap[$key]); continue }

    $pair = [pscustomobject]@{
        Relative = $targetMap[$key].Relative
        Source   = $sourceMap[$key].Full
        Target   = $targetMap[$key].Full
    }
    if (Test-FileChanged -SourceFile $pair.Source -TargetFile $pair.Target) { $modified.Add($pair) }
    else { $same.Add($pair) }
}
foreach ($key in $sourceMap.Keys) {
    if (-not $targetMap.ContainsKey($key)) { $removed.Add($sourceMap[$key]) }
}

Write-Report '=== ADDED in target (not in source) ===' 'Green'
foreach ($item in ($added | Sort-Object Relative)) { Write-Report "  + $($item.Relative)" 'Green' }
if ($added.Count -eq 0) { Write-Report '  (none)' }
Write-Report ''

Write-Report '=== REMOVED from target (only in source) ===' 'Red'
foreach ($item in ($removed | Sort-Object Relative)) { Write-Report "  - $($item.Relative)" 'Red' }
if ($removed.Count -eq 0) { Write-Report '  (none)' }
Write-Report ''

Write-Report '=== MODIFIED ===' 'Yellow'
foreach ($item in ($modified | Sort-Object Relative)) {
    Write-Report "  ~ $($item.Relative)" 'Yellow'
    if ($ShowDiff) {
        if (Test-TextFile $item.Target) {
            foreach ($line in (Get-LineDiff -SourceFile $item.Source -TargetFile $item.Target)) {
                $color = if ($line.StartsWith('    -')) { 'Red' } else { 'Green' }
                Write-Report $line $color
            }
        }
        else {
            Write-Report '    (binary or unknown file type - content diff skipped)' 'DarkGray'
        }
    }
}
if ($modified.Count -eq 0) { Write-Report '  (none)' }
Write-Report ''

if ($IncludeSame) {
    Write-Report '=== IDENTICAL ===' 'DarkGray'
    foreach ($item in ($same | Sort-Object Relative)) { Write-Report "  = $($item.Relative)" 'DarkGray' }
    Write-Report ''
}

Write-Report '=== SUMMARY ==='
Write-Report ("  Added    : {0}" -f $added.Count)
Write-Report ("  Removed  : {0}" -f $removed.Count)
Write-Report ("  Modified : {0}" -f $modified.Count)
Write-Report ("  Identical: {0}" -f $same.Count)

if ($OutFile) {
    $report | Set-Content -LiteralPath $OutFile -Encoding UTF8
    Write-Host "Report saved to $OutFile" -ForegroundColor Cyan
}

# Non-zero exit code when the projects differ, so the script can be used in automation.
if (($added.Count + $removed.Count + $modified.Count) -gt 0) { exit 1 } else { exit 0 }
