<#
  ساخت نقش‌ها و کاربرهای نمونه در BackOfficeIdentity (v3) برای صفحهٔ «دانلود قرارداد تسهیلات».
  PowerShell 5.1 سازگار. هر مرحله اگر قبلاً ساخته شده باشد، همان را پیدا می‌کند و دوباره نمی‌سازد.

  اجرا (کاربر باید admin.permissions.write، admin.roles.write و admin.users.write داشته باشد):
    .\New-PanelRolesAndUsers.ps1 -BaseUrl http://localhost:7095 -UserName panel.owner -Password "<رمز>"
      → کپچا در یک فایل PNG ذخیره می‌شود و مقدارش را می‌پرسد؛ اگر رمز موقت باشد رمز جدید و بعد کد پیامک را می‌پرسد.
    یا با نشست آماده (مقدار کوکی‌های __Host-AdminPanel.Sid و __Host-AdminPanel.Csrf از DevTools مرورگر، با همان UserAgent
    چون نشست به دستگاه بسته است: SESS-07):
    .\New-PanelRolesAndUsers.ps1 -BaseUrl http://localhost:7095 -SessionId "<Sid>" -Csrf "<Csrf>" -UserAgent "<User-Agent همان مرورگر>"
    روی سیستم توسعه با Redis محلی: -CaptchaFromRedis (کپچا را از redis-cli می‌خواند).

  نقش‌ها:
    سوپرادمین          Scope=Global  همهٔ Permissionهای فعال
    ادمین               Scope=Global  کاربران و نقش‌ها (خواندن/نوشتن) + قرارداد تسهیلات
    کاربر شعبه دیجیتال  Scope=Global  فقط قرارداد تسهیلات (همهٔ افراد)
    کاربر شعبه          Scope=Branch  فقط قرارداد تسهیلات (فقط شعبهٔ خودش؛ کد شعبه در اطلاعات کاربر)
#>
param(
    [string]$BaseUrl = "http://localhost:7095",
    [string]$SessionId,
    [string]$Csrf,
    [string]$UserName,
    [string]$Password,
    [string]$NewPassword,
    [string]$OtpCode,
    [switch]$CaptchaFromRedis,
    [string]$UserAgent = "OmidBank-PanelSetup/1.0",
    [string]$TempPassword = "Temp1234ab"
)

$ErrorActionPreference = "Stop"
$api = $BaseUrl.TrimEnd('/') + "/api/v1"
$headers = @{ "X-Client-User-Agent" = $UserAgent }

function Call([string]$Method, [string]$Path, $Body = $null) {
    $req = @{ Method = $Method; Uri = "$api/$Path"; Headers = $headers; UserAgent = $UserAgent }
    if ($Body -ne $null) {
        # PS 5.1 بدون این، متن فارسی را خراب می‌فرستد.
        $req.Body = [Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 5))
        $req.ContentType = "application/json; charset=utf-8"
    }
    try { return Invoke-RestMethod @req }
    catch {
        $text = $_.ErrorDetails.Message
        if (-not $text -and $_.Exception.Response) {
            $text = (New-Object IO.StreamReader($_.Exception.Response.GetResponseStream())).ReadToEnd()
        }
        return [pscustomobject]@{ isSuccess = $false; error = $text; httpError = $_.Exception.Message }
    }
}

function Login() {
    $cap = Call GET "authentication/captcha"
    if (-not $cap.isSuccess) { throw "captcha failed: $($cap.error)" }
    if ($CaptchaFromRedis) {
        $value = & redis-cli hget ("admin-panel:admin-panel:captcha:" + $cap.data.token.Replace("-", "")) data
    } else {
        $png = Join-Path ([IO.Path]::GetTempPath()) "panel-captcha.png"
        [IO.File]::WriteAllBytes($png, [Convert]::FromBase64String($cap.data.image))
        Write-Host "Captcha image: $png"
        $value = Read-Host "Captcha"
    }
    $r = Call POST "authentication/login" @{ userName = $UserName; password = $Password; captchaToken = $cap.data.token; captchaValue = $value }
    if (-not $r.isSuccess) { throw "login failed: $($r.error)" }
    $tracker = $r.data.otpTracker
    if (-not $OtpCode) { $OtpCode = Read-Host "SMS code (TestMode: 123456)" }
    # login/otp فقط کوکی می‌دهد (Session-based، بدون توکن)، پس Set-Cookie را از هدر پاسخ می‌خوانیم.
    $o = Invoke-WebRequest -Method POST -Uri "$api/authentication/login/otp" -Headers $headers -UserAgent $UserAgent -UseBasicParsing `
        -ContentType "application/json; charset=utf-8" -Body ([Text.Encoding]::UTF8.GetBytes((@{ otpTracker = $tracker; code = $OtpCode } | ConvertTo-Json)))
    if (-not ($o.Content | ConvertFrom-Json).isSuccess) { throw "otp failed: $($o.Content)" }
    # رمز موقت: بعد از کد درست، همان otpTracker با رمز جدید به login/change-password می‌رود و نشست همان‌جا باز می‌شود.
    if (($o.Content | ConvertFrom-Json).data.mustChangePassword) {
        if (-not $NewPassword) { $NewPassword = Read-Host "New password" }
        $o = Invoke-WebRequest -Method POST -Uri "$api/authentication/login/change-password" -Headers $headers -UserAgent $UserAgent -UseBasicParsing `
            -ContentType "application/json; charset=utf-8" -Body ([Text.Encoding]::UTF8.GetBytes((@{ otpTracker = $tracker; newPassword = $NewPassword } | ConvertTo-Json)))
        if (-not ($o.Content | ConvertFrom-Json).isSuccess) { throw "change-password failed: $($o.Content)" }
    }
    $raw = @($o.Headers["Set-Cookie"]) -join "`n"
    return @(
        [regex]::Match($raw, '__Host-AdminPanel\.Sid=([^;,\s]+)').Groups[1].Value,
        [regex]::Match($raw, '__Host-AdminPanel\.Csrf=([^;,\s]+)').Groups[1].Value)
}

if (-not $SessionId) {
    if (-not $UserName -or -not $Password) { throw "Give -SessionId and -Csrf, or -UserName and -Password." }
    $SessionId, $Csrf = Login
    if (-not $SessionId) { throw "login/otp did not set the session cookie." }
}
# مثل مرورگر: کوکی‌های Secure را دستی می‌فرستیم (PowerShell آن‌ها را روی http نمی‌فرستد) و X-CSRF-Token برای POST/PUT.
$headers.Cookie = "__Host-AdminPanel.Sid=$SessionId; __Host-AdminPanel.Csrf=$Csrf"
$headers["X-CSRF-Token"] = $Csrf

function AllPermissions() {
    $r = Call GET "permissions?Page=1&PageSize=200"
    if (-not $r.isSuccess) { throw "GET permissions failed: $($r.error)" }
    return @($r.data.items)
}

# 1) Permissionهای قرارداد تسهیلات
$needed = @(
    @{ key = "facility.contracts.view";     title = "مشاهده قرارداد تسهیلات" },
    @{ key = "facility.contracts.download"; title = "دانلود قرارداد تسهیلات" }
)
$perms = AllPermissions
foreach ($p in $needed) {
    if ($perms | Where-Object { $_.key -eq $p.key }) { Write-Host "Permission exists: $($p.key)"; continue }
    $r = Call POST "permissions" @{ key = $p.key; title = $p.title; isInternal = $false; isActive = $true }
    if ($r.isSuccess) { Write-Host "Permission created: $($p.key)" -ForegroundColor Green }
    else { Write-Host "Permission FAILED $($p.key): $($r.error)" -ForegroundColor Red }
}
$perms = AllPermissions
function Ids([string[]]$Keys) { @($perms | Where-Object { $Keys -contains $_.key } | ForEach-Object { $_.id }) }

$contractKeys = @("facility.contracts.view", "facility.contracts.download")
$allActive = @($perms | Where-Object { ($_.status -eq 1 -or $_.status -eq "Active") -and $_.key } | ForEach-Object { $_.id })

# 2) نقش‌ها  (Kind: 0 = Role، Scope: 0 = Global، 1 = Branch)
$roles = @(
    @{ name = "superadmin"; persianTitle = "سوپرادمین";          title = "Super admin";    scope = 0; permissionIds = $allActive },
    @{ name = "admin";      persianTitle = "ادمین";               title = "Admin";          scope = 0;
       permissionIds = @(Ids(@("admin.users.read", "admin.users.write", "admin.roles.read", "admin.branches.read") + $contractKeys)) },
    @{ name = "digital";    persianTitle = "کاربر شعبه دیجیتال";  title = "Digital branch"; scope = 0; permissionIds = @(Ids($contractKeys)) },
    @{ name = "branch";     persianTitle = "کاربر شعبه";          title = "Branch user";    scope = 1; permissionIds = @(Ids($contractKeys)) }
)
$roleIds = @{}
foreach ($role in $roles) {
    $r = Call POST "roles" @{ kind = 0; persianTitle = $role.persianTitle; title = $role.title; scope = $role.scope;
                              isActive = $true; permissionIds = $role.permissionIds; userNames = @() }
    if ($r.isSuccess) { $roleIds[$role.name] = $r.data.id; Write-Host "Role created: $($role.persianTitle)" -ForegroundColor Green; continue }

    # تکراری: همان نقش موجود را پیدا کن
    $found = Call GET ("roles?Page=1&PageSize=50&Term=" + [uri]::EscapeDataString($role.persianTitle))
    $match = @($found.data.items | Where-Object { $_.persianTitle -eq $role.persianTitle })
    if ($match.Count -gt 0) { $roleIds[$role.name] = $match[0].id; Write-Host "Role exists: $($role.persianTitle)" }
    else { Write-Host "Role FAILED $($role.persianTitle): $($r.error)" -ForegroundColor Red }
}

# 3) شعبهٔ کاربر شعبه باید در فهرست مرجع شعب باشد (api/v1/branches)
$b = Call POST "branches" @{ code = "001"; title = "شعبه مرکزی" }
if ($b.isSuccess) { Write-Host "Branch created: 001 شعبه مرکزی" -ForegroundColor Green }
elseif ($b.error -match "Branch-Duplicate") { Write-Host "Branch exists: 001" }
else { Write-Host "Branch FAILED 001: $($b.error)" -ForegroundColor Red }

# 4) کاربرها (کدملی‌ها معتبر و ساختگی‌اند؛ روی Stage/Prod با شاهکار، کدملی و موبایل واقعی بدهید)
$users = @(
    @{ role = "superadmin"; userName = "super.panel";   fullName = "سوپرادمین نمونه";   nationalCode = "0012345679"; mobile = "09120000101"; branchCode = $null; branchName = $null },
    @{ role = "admin";      userName = "admin.user1";   fullName = "ادمین نمونه";        nationalCode = "0023456787"; mobile = "09120000102"; branchCode = $null; branchName = $null },
    @{ role = "digital";    userName = "digital.user1"; fullName = "کاربر شعبه دیجیتال"; nationalCode = "0034567895"; mobile = "09120000103"; branchCode = $null; branchName = $null },
    @{ role = "branch";     userName = "branch001.user"; fullName = "کاربر شعبه مرکزی";  nationalCode = "0045678911"; mobile = "09120000104"; branchCode = "001"; branchName = "شعبه مرکزی" }
)
foreach ($u in $users) {
    if (-not $roleIds[$u.role]) { Write-Host "Skip $($u.userName): role $($u.role) missing" -ForegroundColor Yellow; continue }
    $r = Call POST "panel-users" @{
        userName = $u.userName; fullName = $u.fullName; nationalCode = $u.nationalCode; mobileNumber = $u.mobile
        branchCode = $u.branchCode; branchName = $u.branchName; roleIds = @($roleIds[$u.role]); password = $TempPassword }
    if ($r.isSuccess) { Write-Host "User created: $($u.userName) ($($u.role)), temp password: $TempPassword" -ForegroundColor Green }
    elseif ($r.error -match "PanelUser-Duplicate|Duplicate") { Write-Host "User exists: $($u.userName)" }
    else { Write-Host "User FAILED $($u.userName): $($r.error)" -ForegroundColor Red }
}
Write-Host "Done. هر کاربر در اولین ورود باید رمزش را عوض کند (MustChangePassword)."
