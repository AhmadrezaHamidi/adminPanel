# =====================================================================
#  fix-structure.ps1 — مرتب‌سازی ساختار Domainv2 و بررسی پیش‌نیازها
#  اجرا از ریشهٔ Solution:  D:\Projects\Identity\identityservice
#     powershell -ExecutionPolicy Bypass -File .\fix-structure.ps1          (فقط گزارش، بدون تغییر)
#     powershell -ExecutionPolicy Bypass -File .\fix-structure.ps1 -Apply   (اعمال تغییرات)
# =====================================================================
param([switch]$Apply)

$ErrorActionPreference = 'Stop'
$root    = (Get-Location).Path
$domain  = Join-Path $root 'src\IdentityService.Domain'
$v2      = Join-Path $domain 'Domainv2'
$skipDir = '\\(bin|obj|\.git|\.vs|node_modules)\\'

function Say($icon, $msg) { Write-Host "$icon $msg" }
function CsFiles($path) {
    Get-ChildItem $path -Recurse -Filter *.cs -File | Where-Object { $_.FullName -notmatch $skipDir }
}

if (-not (Test-Path $domain)) { throw "پوشهٔ $domain پیدا نشد. اسکریپت را از ریشهٔ Solution اجرا کن." }

Write-Host "`n=== ۰. وضعیت git ===" -ForegroundColor Cyan
if (Get-Command git -ErrorAction SilentlyContinue) {
    $dirty = git status --porcelain
    if ($dirty) { Say '⚠' "تغییرات commit‌نشده داری. قبل از -Apply یک commit یا stash بگیر تا برگشت‌پذیر باشد." }
    else        { Say '✅' 'working tree تمیز است.' }
}

# ---------------------------------------------------------------------
Write-Host "`n=== ۱. پیدا کردن پروژهٔ Persistence ===" -ForegroundColor Cyan
$persistence = Get-ChildItem (Join-Path $root 'src') -Directory |
    Where-Object { $_.Name -match 'Persistence|Infrastructure' -and $_.Name -notmatch 'Test' } |
    Select-Object -First 1
if ($persistence) { Say '✅' "Persistence: $($persistence.Name)" }
else              { Say '❌' 'پروژهٔ Persistence پیدا نشد؛ فایل تنظیمات EF را دستی منتقل کن.' }

# ---------------------------------------------------------------------
Write-Host "`n=== ۲. جابه‌جایی فایل‌ها ===" -ForegroundColor Cyan
$moves = @()
if (Test-Path "$v2\Authorization") {
    CsFiles "$v2\Authorization" | ForEach-Object { $moves += ,@($_.FullName, (Join-Path $domain "Authorization\$($_.Name)")) }
}
if (Test-Path "$v2\Entity") {
    CsFiles "$v2\Entity" | ForEach-Object { $moves += ,@($_.FullName, (Join-Path $domain "Entity\PanelAccess\$($_.Name)")) }
}
$cfg = "$v2\Persistence\AuthorizationEntityConfigurations.cs"
if ((Test-Path $cfg) -and $persistence) {
    $moves += ,@($cfg, (Join-Path $persistence.FullName 'Configurations\AuthorizationEntityConfigurations.cs'))
}

foreach ($m in $moves) {
    $from = $m[0].Replace("$root\", ''); $to = $m[1].Replace("$root\", '')
    if (Test-Path $m[1]) { Say '❌' "مقصد از قبل وجود دارد، جابه‌جا نشد: $to"; continue }
    Say '→' "$from  ⇒  $to"
    if ($Apply) {
        New-Item -ItemType Directory -Force -Path (Split-Path $m[1]) | Out-Null
        Move-Item $m[0] $m[1]
    }
}
if ($moves.Count -eq 0) { Say '✅' 'چیزی برای جابه‌جایی نیست.' }

# ---------------------------------------------------------------------
Write-Host "`n=== ۳. اصلاح namespace و using در کل Solution ===" -ForegroundColor Cyan
$map = [ordered]@{
    'IdentityService\.Domain\.Domainv2\.Authorization' = 'IdentityService.Domain.Authorization'
    'IdentityService\.Domain\.Domainv2\.Entity'        = 'IdentityService.Domain.Entity'
}
$changed = 0
foreach ($f in CsFiles $root) {
    $text = Get-Content $f.FullName -Raw -Encoding UTF8
    if ($null -eq $text -or $text -notmatch 'Domainv2') { continue }

    $new = $text
    foreach ($k in $map.Keys) { $new = $new -replace $k, $map[$k] }

    # حذف using های تکراری (بعد از جایگزینی ممکن است دوبار شوند)
    $seen = @{}
    $lines = $new -split "`r?`n" | Where-Object {
        if ($_ -match '^\s*using\s+[\w\.]+\s*;\s*$') {
            $key = $_.Trim(); if ($seen.ContainsKey($key)) { return $false }; $seen[$key] = 1
        }
        $true
    }
    $new = $lines -join "`r`n"

    Say '✎' $f.FullName.Replace("$root\", '')
    $changed++
    if ($Apply) { Set-Content $f.FullName $new -Encoding UTF8 }
}
if ($changed -eq 0) { Say '✅' 'هیچ ارجاعی به Domainv2 نمانده.' }

# ---------------------------------------------------------------------
Write-Host "`n=== ۴. پاک کردن پوشه‌های خالی ===" -ForegroundColor Cyan
foreach ($d in @($v2, (Join-Path $domain 'Entity\Authorization'))) {
    if (-not (Test-Path $d)) { continue }
    $left = Get-ChildItem $d -Recurse -File
    if ($left -and $Apply) { Say '⚠' "$($d.Replace("$root\",'')) هنوز فایل دارد؛ پاک نشد: $($left.Name -join ', ')"; continue }
    Say '🗑' $d.Replace("$root\", '')
    if ($Apply) { Remove-Item $d -Recurse -Force }
}

# ---------------------------------------------------------------------
Write-Host "`n=== ۵. بررسی پیش‌نیازها ===" -ForegroundColor Cyan

# ۵.۱ کلاس تکراری (دو تعریف کامل از یک کلاس partial با property های یکسان)
$classes = foreach ($f in CsFiles $root) {
    Select-String -Path $f.FullName -Pattern '^\s*public\s+(?:sealed\s+|static\s+)?partial\s+class\s+(PanelUserEntity|PanelUserRoleEntity|RoleEntity|PanelMenuEntity|PermissionEntity|RolePermissionEntity|PanelUserPermissionEntity)\b' |
        ForEach-Object { [pscustomobject]@{ Class = $_.Matches[0].Groups[1].Value; File = $f.FullName.Replace("$root\", '') } }
}
$expected = @{ PanelUserEntity = 2; RoleEntity = 2 }   # فایل اصلی + Behavior
$classes | Group-Object Class | ForEach-Object {
    $max = if ($expected.ContainsKey($_.Name)) { $expected[$_.Name] } else { 1 }
    if ($_.Count -gt $max) { Say '❌' "$($_.Name) در $($_.Count) فایل تعریف شده: $($_.Group.File -join ' | ')" }
    else                   { Say '✅' "$($_.Name): $($_.Count) فایل" }
}

# ۵.۲ Domain نباید به EF Core وابسته باشد
$csproj = Get-Content (Join-Path $domain 'IdentityService.Domain.csproj') -Raw
if ($csproj -match 'Microsoft\.EntityFrameworkCore') { Say '⚠' 'Domain.csproj به EF Core وابسته است. اگر فقط برای فایل تنظیمات اضافه شده، بعد از انتقال آن حذفش کن.' }
else                                                   { Say '✅' 'Domain به EF Core وابسته نیست.' }
if ($csproj -match '<Nullable>enable</Nullable>') { Say '✅' 'Nullable فعال است.' }
else { Say 'ℹ' 'Nullable فعال نیست؛ string? فقط هشدار CS8632 می‌دهد (خطا نیست).' }

# ۵.۳ DbContext باید تنظیمات جدید را اعمال کند
if ($persistence) {
    $ctx = CsFiles $persistence.FullName | Select-String -Pattern 'void\s+OnModelCreating' -List
    foreach ($c in $ctx) {
        $body = Get-Content $c.Path -Raw
        $short = $c.Path.Replace("$root\", '')
        if ($body -match 'ApplyConfigurationsFromAssembly|ApplyConfiguration\(\s*new\s+PanelUserConfiguration') {
            Say '✅' "تنظیمات جدید در $short اعمال می‌شود."
        } else {
            Say '❌' "در $short این خط را داخل OnModelCreating اضافه کن (بعد از تنظیمات scaffold):"
            Write-Host '      modelBuilder.ApplyConfigurationsFromAssembly(typeof(PanelUserConfiguration).Assembly);'
        }
        if ($body -match 'PanelUserEntity[\s\S]{0,400}Email[\s\S]{0,80}IsRequired\(\)') {
            Say '⚠' "در $short ستون Email هنوز IsRequired() است؛ حذفش کن یا IsRequired(false) بگذار."
        }
        foreach ($set in 'PermissionEntity','RolePermissionEntity','PanelUserPermissionEntity','PanelSecurityAuditLogEntity','OutboxMessageEntity') {
            if ($body -notmatch "DbSet<$set>") { Say 'ℹ' "DbSet<$set> در $short نیست (با Set<$set>() هم کار می‌کند؛ اختیاری)." }
        }
    }
}

# ۵.۴ فایل‌هایی که خودت دستی تغییر دادی
foreach ($p in 'Entity\ChangePasswordUserManagmentLogEntity.cs','Entity\RolePanelMenuEntity.cs','Entity\Person\PersonEntity.cs') {
    $full = Join-Path $domain $p
    if (Test-Path $full) {
        $t = Get-Content $full -Raw
        if ($p -like '*RolePanelMenu*' -and $t -notmatch 'virtual\s+RoleEntity\s+Role') { Say '⚠' "$p ناوبری Role را ندارد؛ باید دست‌نخورده بماند." }
        if ($p -like '*ChangePassword*' -and $t -notmatch 'LastPassword') { Say 'ℹ' "${p}: LastPassword حذف شده — Handler تغییر رمز مشتری را هم اصلاح کن." }
    }
}

# ---------------------------------------------------------------------
Write-Host "`n=== ۶. پیش‌نیاز اجرا (نه بیلد) ===" -ForegroundColor Cyan
Say '⚠' 'قبل از اجرای برنامه اسکریپت‌های SQL باید روی دیتابیس اجرا شده باشند:'
Write-Host '      02_modifications.sql  ← بدون آن هر کوئری روی PanelUser خطای «Invalid column name FullName» می‌دهد'
Write-Host '      03_new_tables.sql     ← بدون آن هر Include روی RolePermission/Permission خطا می‌دهد'

if ($Apply) {
    Write-Host "`n=== ۷. بیلد ===" -ForegroundColor Cyan
    $sln = Get-ChildItem $root -Filter *.sln | Select-Object -First 1
    dotnet build $sln.FullName -nologo -v q 2>&1 |
        Select-String -Pattern ' error | warning CS0618| warning CS8632' |
        Select-Object -First 40 | ForEach-Object { $_.Line }
} else {
    Write-Host "`nاین فقط گزارش بود. برای اعمال:  .\fix-structure.ps1 -Apply" -ForegroundColor Yellow
}
