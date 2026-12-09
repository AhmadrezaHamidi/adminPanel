<#
  تست QA کامل v3 فقط از طریق Kong: BackOfficeIdentity، FacilityContracts و ResourceSample.
  فرض: هیچ چیز کار نمی‌کند تا خلافش دیده شود. هر FAIL یک یافته است. PowerShell 5.1 و 7 سازگار.

    .\Test-QAGateway.ps1 -Gateway http://localhost:8000 -OwnerUser panel.owner -OwnerPassword "<رمز>" -RedisContainer omidbank-redis

  پیش‌نیاز: docker compose (BackOfficeIdentityMicroservice/docker-compose.yml) بالا باشد، Otp:TestMode=true (کد 123456)،
  New-PanelRolesAndUsers.ps1 یک بار اجرا شده باشد (نقش سوپرادمین و شعبهٔ 001). کپچا از Redis خوانده می‌شود.
  هر اجرا کاربر/نقش/شعبهٔ تازه با پسوند RunId می‌سازد، پس تکرارپذیر است.

  -Sections: فقط بخش‌های داده‌شده (مثلاً auth,authz,users). پیش‌فرض همه، به ترتیب.
  -Destructive: بخش access-review هم اجرا شود (عضویت‌های تأییدنشدهٔ همه را حذف می‌کند؛ فقط روی محیط تست).
  خروجی: qa-results.json (برای گزارش) و خلاصه روی صفحه. exit code = تعداد FAIL.
#>
param(
    [string]$Gateway = "http://localhost:8000",
    [string]$OwnerUser = "panel.owner",
    [string]$OwnerPassword = "Owner5678qa",
    [string]$OtpCode = "123456",
    [string]$RedisContainer = "omidbank-redis",
    [string]$RedisCli = "redis-cli",
    [string]$RedisHost = "localhost",
    [int]$RedisPort = 6379,
    [string[]]$Sections = @("edge", "auth", "authz", "permissions", "roles", "branches", "applications", "users",
                            "escalation", "revocation", "contracts", "sample", "paging", "events", "concurrency", "envelope", "access-review", "idle", "ratelimit"),
    [switch]$Destructive,
    [switch]$Slow,
    [int]$IdleMinutes = 0,
    [string]$OutFile = "qa-results.json"
)
$ErrorActionPreference = "Stop"
$Sections = @($Sections | ForEach-Object { $_ -split "," } | Where-Object { $_ })
. (Join-Path $PSScriptRoot "QaGateway.Common.ps1")

$script:Gateway = $Gateway.TrimEnd('/')
$script:OtpCode = $OtpCode
$script:RedisContainer = $RedisContainer
$script:RedisCli = $RedisCli; $script:RedisHost = $RedisHost; $script:RedisPort = $RedisPort
$script:DefaultUa = "QA-Gateway/1.0"
$Ap = $script:Ap
$Fc = "/gateway/facility-contracts/api/v1/facility-contracts"
$Rs = "/gateway/resource-sample/api/v1"
$run = (Get-Date).ToString("MMddHHmmss")
$Temp = "Temp1234ab"
$Strong = "Strong1234x"
$NoSuchId = [guid]::NewGuid().ToString()
function Want([string]$s) { return $Sections -contains $s }
function Ok($r) { return ($r.status -eq 200 -and $r.json -and $r.json.isSuccess) }
function IsActiveStatus($v) { return ($v -eq 1 -or "$v" -eq "Active") }

# ═════════════════════════════════════════════════════════════════════════════
Set-QaArea "setup"
$owner = Login-Panel $OwnerUser $OwnerPassword $null "QA-Owner/1.0"
$me = Send GET "$Ap/panel-access/me" -Session $owner
Check "SET-01" "owner logs in via Kong and panel-access/me = 200 with every admin key" ((Ok $me) -and @($me.json.data.keys).Count -ge 13) (Brief $me)

function AllPermissions { (Send GET "$Ap/permissions?Page=1&PageSize=200" -Session $owner).json.data.items }
function EnsurePermission([string]$Key, [string]$Title) {
    $p = @(AllPermissions | Where-Object { $_.key -eq $Key })
    if ($p.Count) { return $p[0].id }
    $r = Send POST "$Ap/permissions" -Session $owner -Body @{ key = $Key; title = $Title; isInternal = $false; isActive = $true }
    if (-not (Ok $r)) { throw "permission $Key : $(Brief $r)" }
    return $r.json.data.id
}
$permIds = @{}
foreach ($k in @("admin.users.read", "admin.users.write", "admin.roles.read", "admin.roles.write", "admin.permissions.read",
                 "admin.security-events.read", "admin.branches.read", "facility.contracts.view", "facility.contracts.download",
                 "sample.reports.read", "sample.reports.write")) { $permIds[$k] = EnsurePermission $k $k }
$permIds["qa.dummy"] = EnsurePermission "qa.dummy.$run" "QA dummy $run"

function NewRole([string]$Title, [int]$Scope, [string[]]$Keys, [int]$Kind = 0) {
    $r = Send POST "$Ap/roles" -Session $owner -Body @{ kind = $Kind; persianTitle = $Title; title = $Title; scope = $Scope; isActive = $true;
                                                         permissionIds = @($Keys | ForEach-Object { $permIds[$_] }); userNames = @() }
    if (-not (Ok $r)) { throw "role $Title : $(Brief $r)" }
    return $r.json.data.id
}
$contractKeys = @("facility.contracts.view", "facility.contracts.download")
$roleAdmin   = NewRole "qa-admin-$run"   0 @("admin.users.read", "admin.users.write", "admin.roles.read")
$roleGlobal  = NewRole "qa-global-$run"  0 ($contractKeys + @("sample.reports.read", "sample.reports.write"))
$roleBranch  = NewRole "qa-branch-$run"  1 ($contractKeys + @("sample.reports.read"))
$roleCompany = NewRole "qa-company-$run" 2 ($contractKeys + @("sample.reports.read"))
$roleNoPerm  = NewRole "qa-noperm-$run"  0 @("qa.dummy")
$superRoles = (Send GET ("$Ap/roles?Page=1&PageSize=50&Term=" + [uri]::EscapeDataString("سوپرادمین")) -Session $owner).json.data.items
$roleSuper = @($superRoles | Where-Object { $_.persianTitle -eq "سوپرادمین" })[0].id

$users = @{}
function NewUser([string]$Tag, [guid[]]$RoleIds, [string]$Branch = $null, [string]$Company = $null) {
    $body = @{ userName = "qa.$Tag.$run"; fullName = "QA $Tag"; nationalCode = (New-NationalCode); mobileNumber = (New-Mobile);
               branchCode = $Branch; companyId = $Company; roleIds = @($RoleIds | ForEach-Object { "$_" }); password = $Temp }
    $r = Send POST "$Ap/panel-users" -Session $owner -Body $body
    if (-not (Ok $r)) { throw "user $Tag : $(Brief $r)" }
    $users[$Tag] = [pscustomobject]@{ id = $r.json.data.id; userName = $body.userName; nationalCode = $body.nationalCode; mobile = $body.mobileNumber; session = $null }
    return $users[$Tag]
}
[void](NewUser "admin" @($roleAdmin))
[void](NewUser "global" @($roleGlobal))
[void](NewUser "branch" @($roleBranch) "001")
[void](NewUser "company" @($roleCompany) $null "CQA$run")
[void](NewUser "noperm" @($roleNoPerm))
foreach ($t in @("admin", "global", "branch", "company", "noperm")) {
    $users[$t].session = Login-Panel $users[$t].userName $Temp $Strong "QA-$t/1.0"
}
Check "SET-02" "5 QA users created and logged in through Kong (temp password -> change -> OTP)" $true "run=$run"

# ═════════════════════════════════════════════════════════════════════════════
if (Want "edge") {
    Set-QaArea "edge (Kong)"
    $r = Send GET "/gateway/adminpanel/api/v1/authentication/captcha"
    Check "EDG-01" "security headers present on a 200" ((Header $r "X-Frame-Options") -eq "DENY" -and (Header $r "Content-Security-Policy") -and (Header $r "Strict-Transport-Security")) ""
    $r = Send GET "$Ap/roles"
    Check "EDG-02" "security headers also on an upstream 401" ((Header $r "X-Content-Type-Options") -eq "nosniff" -and (Header $r "Cache-Control") -like "*no-store*") "$(Header $r 'Cache-Control')"
    $r = Send GET "/gateway/adminpanel/api/v1/does-not-exist"
    Check "EDG-03" "security headers also on an upstream 404" ((Header $r "X-Frame-Options") -eq "DENY") ""
    Check "EDG-04" "no Server / X-Powered-By / Kong headers on 404" (-not (Header $r "Server") -and -not (Header $r "X-Powered-By") -and -not (Header $r "Via")) ""
    $r = Send TRACE "/gateway/adminpanel/api/v1/roles"
    Check "EDG-05" "TRACE refused (not 200)" ($r.status -ne 200) (Brief $r)
    $r = Send GET "/gateway/adminpanel/%2e%2e/facility-contracts/api/v1/facility-contracts/facility-types"
    Check "EDG-06" "dot-dot between service prefixes without a session never answers 200" ($r.status -ne 200) (Brief $r)
    $r = Send GET "/gateway/adminpanel//api/v1/roles" -Session $owner
    Check "EDG-07" "double slash after prefix still routed and still authorized (no bypass)" ($r.status -in @(200, 401, 404)) (Brief $r)
    $r = Send GET "/gateway/ADMINPANEL/api/v1/roles" -Session $owner
    Note "EDG-08" "upper-case service prefix /gateway/ADMINPANEL" "HTTP $($r.status) (Kong prefix routes are case-sensitive; strict routes are not)"
    foreach ($svc in @("adminpanel", "facility-contracts", "resource-sample")) {
        $l = Send GET "/gateway/$svc/health/live"
        Check "EDG-09-$svc" "$svc /health/live via Kong = 200" ($l.status -eq 200) (Brief $l)
        $rd = Send GET "/gateway/$svc/health/ready"
        if ($svc -eq "facility-contracts") {
            Check "EDG-10-$svc" "$svc /health/ready exists (200), like the other services" ($rd.status -eq 200) (Brief $rd) "low"
        } else {
            Check "EDG-10-$svc" "$svc /health/ready via Kong = 200" ($rd.status -eq 200) (Brief $rd)
        }
        if ($rd.text -match 'checks|configured|duration') {
            Check "EDG-11-$svc" "$svc /health/ready is not public with internal detail" $false "public via Kong: $($rd.text.Substring(0, [Math]::Min(160, $rd.text.Length)))" "low"
        }
    }
    $r = Send OPTIONS "$Ap/roles" -Headers @{ Origin = "http://localhost:5173"; "Access-Control-Request-Method" = "PUT" }
    Check "EDG-12" "CORS preflight allows PUT for the frontend origin" ((Header $r "Access-Control-Allow-Methods") -match "PUT") (Header $r "Access-Control-Allow-Methods")
    $r = Send OPTIONS "$Ap/roles" -Headers @{ Origin = "http://localhost:5173"; "Access-Control-Request-Method" = "PATCH" }
    Note "EDG-13" "CORS preflight PATCH" "Allow-Methods=$(Header $r 'Access-Control-Allow-Methods') (no PATCH endpoint exists)"
    $r = Send GET "$Ap/roles" -Session $owner -Headers @{ Origin = "https://evil.example" }
    Check "EDG-14" "simple GET from a foreign origin gets no ACAO for that origin" ((Header $r "Access-Control-Allow-Origin") -ne "https://evil.example") (Header $r "Access-Control-Allow-Origin")
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "auth") {
    Set-QaArea "authentication / LoginChallenge"
    $ua = "QA-Auth/1.0"
    $cap = Send GET "$Ap/authentication/captcha"
    Check "AUT-01" "captcha returns token + base64 PNG image" ((Ok $cap) -and $cap.json.data.token -and $cap.json.data.image.StartsWith("iVBOR")) (Brief $cap)
    $c = New-Captcha $ua
    $u = $users.global
    $r = Send POST "$Ap/authentication/login" -UserAgent $ua -Body @{ userName = $u.userName; password = $Strong; captchaToken = $c.token; captchaValue = "00000" }
    Check "AUT-02" "wrong captcha -> refused with CaptchaInvalid" ((-not $r.json.isSuccess) -and (ErrCode $r) -match "Captcha") (Brief $r)
    $r = Send POST "$Ap/authentication/login" -UserAgent $ua -Body @{ userName = $u.userName; password = $Strong; captchaToken = $c.token; captchaValue = $c.value }
    Check "AUT-03" "captcha is single use (right answer after a wrong one is refused)" (-not $r.json.isSuccess) (Brief $r)
    $c = New-Captcha $ua
    $r = Send POST "$Ap/authentication/login" -UserAgent $ua -Body @{ userName = $u.userName; password = $Strong; captchaToken = $c.token; captchaValue = $c.value.ToLower() }
    Note "AUT-04" "captcha answer in lower case" "$(Brief $r)"
    $t1 = @(); $t2 = @()
    for ($i = 0; $i -lt 3; $i++) {
        $c = New-Captcha $ua
        $r1 = Send POST "$Ap/authentication/login" -UserAgent $ua -Body @{ userName = "no.such.user.$run"; password = "Wrong1234x"; captchaToken = $c.token; captchaValue = $c.value }
        $c = New-Captcha $ua
        $r2 = Send POST "$Ap/authentication/login" -UserAgent $ua -Body @{ userName = $u.userName; password = "Wrong1234x"; captchaToken = $c.token; captchaValue = $c.value }
        $t1 += $r1.ms; $t2 += $r2.ms
    }
    Check "AUT-05" "unknown user and wrong password give the same error (no enumeration)" ((ErrCode $r1) -eq (ErrCode $r2) -and $r1.json.error.message -eq $r2.json.error.message -and $r1.status -eq $r2.status) "unknown=$(Brief $r1) | wrong=$(Brief $r2)"
    $m1 = ($t1 | Measure-Object -Average).Average; $m2 = ($t2 | Measure-Object -Average).Average
    Check "AUT-06" "answer time does not tell unknown user from wrong password (within 150 ms)" ([Math]::Abs($m1 - $m2) -lt 150) ("unknown {0:N0} ms vs known {1:N0} ms (samples {2} / {3})" -f $m1, $m2, ($t1 -join ","), ($t2 -join ",")) "medium"
    $r = Send POST "$Ap/authentication/login" -UserAgent $ua -Body @{ userName = ""; password = ""; captchaToken = [guid]::Empty; captchaValue = "" }
    Check "AUT-07" "empty login body -> 400" ($r.status -eq 400) (Brief $r)
    $r = Send POST "$Ap/authentication/login" -UserAgent $ua -Body @{ userName = ("a" * 51); password = "x"; captchaToken = [guid]::NewGuid(); captchaValue = "1" }
    Check "AUT-08" "user name over 50 chars -> 400" ($r.status -eq 400) (Brief $r)

    # temporary password flow on a fresh user
    $fresh = NewUser "fresh" @($roleGlobal)
    $ua = "QA-Fresh/1.0"
    $l = Step-Login $fresh.userName $Temp $ua
    Check "AUT-10" "temp password login -> mustChangePassword=true, masked mobile, no session cookie" ((Ok $l) -and $l.json.data.mustChangePassword -and $l.json.data.maskedMobile -match '\*' -and -not (Header $l "Set-Cookie")) (Brief $l)
    $tr = $l.json.data.otpTracker
    $r = Send POST "$Ap/authentication/login/otp" -UserAgent $ua -Body @{ otpTracker = $tr; code = $OtpCode }
    Check "AUT-11" "OTP before changing the temp password is refused (no session)" ((-not $r.json.isSuccess) -and -not (SessionFrom $r $ua)) (Brief $r)
    $r = Send POST "$Ap/authentication/login/otp/resend" -UserAgent $ua -Body @{ otpTracker = $tr }
    Check "AUT-12" "resend OTP before changing the temp password is refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/authentication/login/change-password" -UserAgent $ua -Body @{ otpTracker = $tr; newPassword = "short1" }
    Check "AUT-13" "weak new password (short) refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/authentication/login/change-password" -UserAgent $ua -Body @{ otpTracker = $tr; newPassword = "onlyletters" }
    Check "AUT-14" "weak new password (no digit) refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/authentication/login/change-password" -UserAgent $ua -Body @{ otpTracker = $tr; newPassword = $Temp }
    Check "AUT-15" "new password equal to the temporary one refused" (-not $r.json.isSuccess) (Brief $r) "medium"
    $r = Send POST "$Ap/authentication/login/change-password" -UserAgent "Other-Browser/9" -Body @{ otpTracker = $tr; newPassword = $Strong }
    Check "AUT-16" "change-password from another browser (User-Agent) refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/authentication/login/change-password" -UserAgent $ua -Body @{ otpTracker = $tr; newPassword = "$($fresh.userName)1" }
    Check "AUT-17" "new password containing the user name refused" (-not $r.json.isSuccess) (Brief $r) "low"
    $freshPwd = "$($fresh.userName)1"
    if (-not $r.json.isSuccess) { $freshPwd = $Strong; $r = Send POST "$Ap/authentication/login/change-password" -UserAgent $ua -Body @{ otpTracker = $tr; newPassword = $Strong } }
    Check "AUT-18" "valid new password -> OTP sent (otpExpireTime set)" ((Ok $r) -and $r.json.data.otpExpireTime) (Brief $r)
    $r = Send POST "$Ap/authentication/login/change-password" -UserAgent $ua -Body @{ otpTracker = $tr; newPassword = "Another1234x" }
    Check "AUT-19" "second change-password on the same challenge refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/authentication/login/otp/resend" -UserAgent $ua -Body @{ otpTracker = $tr }
    Check "AUT-20" "resend within 60 s refused (OtpResendTooSoon)" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/authentication/login/otp" -UserAgent "Other-Browser/9" -Body @{ otpTracker = $tr; code = $OtpCode }
    Check "AUT-21" "right OTP from another browser refused" ((-not $r.json.isSuccess) -and -not (SessionFrom $r "x")) (Brief $r)
    $r = Send POST "$Ap/authentication/login/otp" -UserAgent $ua -Body @{ otpTracker = $tr; code = $OtpCode }
    $s = SessionFrom $r $ua
    Check "AUT-22" "right OTP -> session cookies" ([bool]$s) (Brief $r)
    $sc = [string]$r.headers["Set-Cookie"]
    Check "AUT-23" "Sid cookie: __Host-, HttpOnly, Secure, SameSite=Strict, Path=/" ($sc -match '__Host-AdminPanel\.Sid=[^\n]*httponly' -and $sc -match '(?i)__Host-AdminPanel\.Sid=[^\n]*secure' -and $sc -match '(?i)__Host-AdminPanel\.Sid=[^\n]*samesite=strict' -and $sc -match '(?i)__Host-AdminPanel\.Sid=[^\n]*path=/') $sc
    Check "AUT-24" "Csrf cookie is readable (not HttpOnly), Secure, SameSite=Strict" ($sc -match '(?i)__Host-AdminPanel\.Csrf=[^\n]*secure' -and $sc -notmatch '(?i)__Host-AdminPanel\.Csrf=[^\n]*httponly') $sc
    Check "AUT-82" "session cookies have no Expires/Max-Age (closing the browser drops them)" ($sc -match '__Host-AdminPanel\.Sid=' -and $sc -notmatch '(?i)expires=|max-age=') $sc "medium"
    Check "AUT-25" "login/otp body carries no session id or token" ($r.text -notmatch '"(sessionId|token|accessToken)"\s*:\s*"') $r.text "high"
    $r2 = Send POST "$Ap/authentication/login/otp" -UserAgent $ua -Body @{ otpTracker = $tr; code = $OtpCode }
    Check "AUT-26" "OTP replay on a completed challenge refused" ((-not $r2.json.isSuccess) -and -not (SessionFrom $r2 $ua)) (Brief $r2) "high"
    $users["fresh"].session = $s

    # wrong codes -> lock
    $ua = "QA-Lock/1.0"
    $l = Step-Login $users.global.userName $Strong $ua
    $tr = $l.json.data.otpTracker
    $codes = @()
    for ($i = 1; $i -le 5; $i++) { $codes += (Send POST "$Ap/authentication/login/otp" -UserAgent $ua -Body @{ otpTracker = $tr; code = "00000$i" }) }
    Check "AUT-27" "wrong codes 1-4 -> OtpWrong" (@($codes[0..3] | Where-Object { (ErrCode $_) -match "OtpWrong|Wrong" }).Count -eq 4) (($codes[0..3] | ForEach-Object { ErrCode $_ }) -join ",")
    Check "AUT-28" "5th wrong code -> OtpLocked" ((ErrCode $codes[4]) -match "Lock") (Brief $codes[4])
    $r = Send POST "$Ap/authentication/login/otp" -UserAgent $ua -Body @{ otpTracker = $tr; code = $OtpCode }
    Check "AUT-29" "right code after lock refused" ((-not $r.json.isSuccess) -and -not (SessionFrom $r $ua)) (Brief $r) "high"
    $r = Send POST "$Ap/authentication/login/otp" -UserAgent $ua -Body @{ otpTracker = [guid]::NewGuid(); code = $OtpCode }
    Check "AUT-30" "unknown otpTracker refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/authentication/login/otp" -UserAgent $ua -RawBody '{"otpTracker":"not-a-guid","code":"123456"}'
    Check "AUT-31" "malformed otpTracker -> 400" ($r.status -eq 400) (Brief $r)
    $r = Send POST "$Ap/authentication/login/otp" -UserAgent $ua -Body @{ otpTracker = $tr; code = ("9" * 50) }
    Check "AUT-32" "code longer than 8 -> 400" ($r.status -eq 400) (Brief $r)

    # sessions
    $g = $users.global
    $r = Send GET "$Ap/panel-access/me" -Session $g.session -UserAgent "Stolen-Cookie-Browser/1"
    Check "AUT-40" "session cookie from another User-Agent -> 401 (SESS-07)" ($r.status -eq 401) (Brief $r) "high"
    $r = Send GET "$Ap/panel-access/me" -Headers @{ Authorization = "Bearer $($g.session.sid)" } -UserAgent $g.session.ua
    Check "AUT-41" "session id as Bearer header ignored -> 401" ($r.status -eq 401) (Brief $r)
    $r = Send GET "$Ap/panel-access/me" -Headers @{ Cookie = "AdminPanel.Sid=$($g.session.sid)" } -UserAgent $g.session.ua
    Check "AUT-42" "cookie without __Host- name -> 401" ($r.status -eq 401) (Brief $r)
    $r = Send GET "$Ap/panel-access/me" -Headers @{ Cookie = "__Host-AdminPanel.Sid=AAAA" } -UserAgent $g.session.ua
    Check "AUT-43" "malformed session id -> 401" ($r.status -eq 401) (Brief $r)
    $r = Send GET "$Ap/panel-access/me" -Session $g.session
    Check "AUT-44" "panel-access/me returns user, scope and keys only (no password hash / national code)" ((Ok $r) -and $r.text -notmatch 'passwordHash|nationalCode') (Brief $r)

    # MaxSessions = 1
    $second = Login-Panel $g.userName $Strong $null "QA-global-second/1.0"
    $r1 = Send GET "$Ap/panel-access/me" -Session $g.session
    $r2 = Send GET "$Ap/panel-access/me" -Session $second
    Check "AUT-45" "second login ends the first session (MaxSessions=1)" ($r1.status -eq 401 -and $r2.status -eq 200) "first=$($r1.status) second=$($r2.status)"
    $g.session = $second

    # logout
    $lo = Login-Panel $users.fresh.userName $freshPwd $null "QA-Logout/1.0"
    $r = Send POST "$Ap/authentication/logout" -Session $lo -NoCsrf
    Check "AUT-50" "logout without X-CSRF-Token -> 403" ($r.status -eq 403) (Brief $r)
    $r = Send POST "$Ap/authentication/logout" -Session $lo -Headers @{ "X-CSRF-Token" = "forged" }
    Check "AUT-51" "logout with wrong X-CSRF-Token -> 403" ($r.status -eq 403) (Brief $r)
    $r = Send POST "$Ap/authentication/logout" -Session $lo
    $sc = [string]$r.headers["Set-Cookie"]
    Check "AUT-52" "logout -> 200 and both cookies cleared (expires in the past)" ((Ok $r) -and $sc -match '__Host-AdminPanel\.Sid=;' -and $sc -match '__Host-AdminPanel\.Csrf=;' -and $sc -match '(?i)expires=Thu, 01 Jan 1970') $sc
    $r = Send GET "$Ap/panel-access/me" -Session $lo
    Check "AUT-53" "old cookie after logout -> 401" ($r.status -eq 401) (Brief $r) "high"
    $r = Send POST "$Ap/authentication/logout" -Session $lo
    Check "AUT-54" "second logout with the dead cookie -> 401" ($r.status -eq 401) (Brief $r)
    $r = Send POST "$Ap/authentication/logout"
    Check "AUT-55" "logout without any session -> 401" ($r.status -eq 401) (Brief $r)

    # my-password
    $mp = Login-Panel $users.fresh.userName $freshPwd $null "QA-MyPwd/1.0"
    $other = $null
    $r = Send POST "$Ap/authentication/my-password" -Session $mp -Body @{ currentPassword = "Wrong1234x"; newPassword = "Newer1234x" }
    Check "AUT-60" "my-password with wrong current password refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/authentication/my-password" -Session $mp -Body @{ currentPassword = $freshPwd; newPassword = "weak" }
    Check "AUT-61" "my-password weak new password refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/authentication/my-password" -Session $mp -Body @{ currentPassword = $freshPwd; newPassword = $freshPwd }
    Check "AUT-62" "my-password: new = current refused (history)" (-not $r.json.isSuccess) (Brief $r) "medium"
    $r = Send POST "$Ap/authentication/my-password" -Session $mp -Body @{ currentPassword = $freshPwd; newPassword = $Temp }
    Check "AUT-63" "my-password: an earlier password (the temp one) refused (history 5)" (-not $r.json.isSuccess) (Brief $r) "medium"
    $r = Send POST "$Ap/authentication/my-password" -Session $mp -NoCsrf -Body @{ currentPassword = $freshPwd; newPassword = "Newer1234x" }
    Check "AUT-64" "my-password without CSRF -> 403" ($r.status -eq 403) (Brief $r)
    $r = Send POST "$Ap/authentication/my-password" -Session $mp -Body @{ currentPassword = $freshPwd; newPassword = "Newer1234x" }
    Check "AUT-65" "my-password ok -> cookies cleared" ((Ok $r) -and ([string]$r.headers["Set-Cookie"]) -match '__Host-AdminPanel\.Sid=;') (Brief $r)
    $r = Send GET "$Ap/panel-access/me" -Session $mp
    Check "AUT-66" "session dead after my-password" ($r.status -eq 401) (Brief $r)
    $l = Step-Login $users.fresh.userName $freshPwd "QA-MyPwd/1.0"
    Check "AUT-67" "old password no longer works" (-not $l.json.isSuccess) (Brief $l)
    $users.fresh.session = Login-Panel $users.fresh.userName "Newer1234x" $null "QA-fresh/1.0"
    Check "AUT-68" "new password works" ([bool]$users.fresh.session) ""

    # user deactivated between password and OTP
    $ua = "QA-Deact/1.0"
    $l = Step-Login $users.fresh.userName "Newer1234x" $ua
    [void](Send POST "$Ap/panel-users/$($users.fresh.id)/deactivate" -Session $owner)
    $r = Send POST "$Ap/authentication/login/otp" -UserAgent $ua -Body @{ otpTracker = $l.json.data.otpTracker; code = $OtpCode }
    Check "AUT-70" "user deactivated after the password step: OTP gives no session" ((-not $r.json.isSuccess) -and -not (SessionFrom $r $ua)) (Brief $r) "high"
    $l = Step-Login $users.fresh.userName "Newer1234x" $ua
    Check "AUT-71" "inactive user login: same generic LoginFailed message" ((ErrCode $l) -eq "Login-Failed") (Brief $l)
    [void](Send POST "$Ap/panel-users/$($users.fresh.id)/activate" -Session $owner)

    # throttle (LoginThrottle): 0-4 wrong = no wait, 5-9 = 10 s, 10-14 = 60 s, 15-19 = 120 s, 20+ = 30 min, per name (hash, any case)
    $tu = NewUser "throttle" @($roleGlobal)
    [void](Login-Panel $tu.userName $Temp $Strong "QA-Throttle/1.0")
    $codes = @()
    for ($i = 1; $i -le 5; $i++) { $codes += ErrCode (Step-Login $tu.userName "Wrong1234x" "QA-Throttle/1.0") }
    $sixth = Step-Login $tu.userName $Strong "QA-Throttle/1.0"
    Check "AUT-75" "after 5 wrong passwords even the RIGHT password waits (Login-TooManyRequests)" ((ErrCode $sixth) -eq "Login-TooManyRequests") "first five=$($codes -join ',') sixth=$(Brief $sixth)"
    $c = New-Captcha "QA-Throttle/1.0"
    $r = Send POST "$Ap/authentication/login" -UserAgent "QA-Throttle/1.0" -Body @{ userName = $tu.userName.ToUpper(); password = $Strong; captchaToken = $c.token; captchaValue = $c.value }
    Check "AUT-76" "throttle counts the name case-insensitively" ((ErrCode $r) -eq "Login-TooManyRequests") (Brief $r)
    $r = Send POST "$Ap/authentication/login" -UserAgent "QA-Throttle/1.0" -Body @{ userName = $tu.userName; password = $Strong; captchaToken = [guid]::NewGuid(); captchaValue = "00000" }
    Check "AUT-77" "a throttled name is reported even without a valid captcha (throttle checked before captcha)" ((ErrCode $r) -ne "Login-TooManyRequests") (Brief $r) "low"
    $ev = Send GET "$Ap/security-events?Page=1&PageSize=20&Type=8&PanelUserId=$($tu.id)" -Session $owner
    Check "AUT-78" "UserLocked security event written at the 5th failure" ((Ok $ev) -and $ev.json.data.total -ge 1) (Brief $ev)
    Start-Sleep -Seconds 11
    $ok = Step-Login $tu.userName $Strong "QA-Throttle/1.0"
    Check "AUT-79" "after the 10 s wait the right password works again" (Ok $ok) (Brief $ok)
    Note "AUT-80" "account lockout by a third party" "anyone who can solve captchas can keep any user (panel.owner too) locked: 20 wrong passwords within the wait steps (~16 min) lock the name 30 min; the counter is per name, not per name+IP"
    if ($Slow) {
        $codes = @()
        for ($i = 1; $i -le 20; $i++) {
            $w = Step-Login $tu.userName "Wrong1234x" "QA-Throttle/1.0"
            if ((ErrCode $w) -eq "Login-TooManyRequests") { $sec = [int]([regex]::Match($w.json.error.message, '\d+').Value); Start-Sleep -Seconds ($sec + 1); $w = Step-Login $tu.userName "Wrong1234x" "QA-Throttle/1.0" }
            $codes += ErrCode $w
        }
        $r = Step-Login $tu.userName $Strong "QA-Throttle/1.0"
        Check "AUT-81" "20 wrong passwords -> 30 min lock (right password refused, ~1800 s)" ((ErrCode $r) -eq "Login-TooManyRequests" -and $r.json.error.message -match '1[0-9]{3}|[3-9][0-9]{2}') (Brief $r)
    }
}

# ═════════════════════════════════════════════════════════════════════════════
# endpoint matrix: [method, path, key, body]
$sample = [guid]::NewGuid()
$matrix = @(
    @("GET", "$Ap/panel-users?Page=1&PageSize=5", "admin.users.read", $null),
    @("GET", "$Ap/panel-users/$NoSuchId", "admin.users.read", $null),
    @("POST", "$Ap/panel-users", "admin.users.write", @{ userName = "x" }),
    @("PUT", "$Ap/panel-users/$NoSuchId", "admin.users.write", @{ nationalCode = "1"; mobileNumber = "1" }),
    @("PUT", "$Ap/panel-users/$NoSuchId/roles", "admin.users.write", @{ roleIds = @("$sample") }),
    @("POST", "$Ap/panel-users/$NoSuchId/activate", "admin.users.write", $null),
    @("POST", "$Ap/panel-users/$NoSuchId/deactivate", "admin.users.write", $null),
    @("POST", "$Ap/panel-users/$NoSuchId/reset-password", "admin.users.write", @{ newPassword = "Reset1234x" }),
    @("POST", "$Ap/panel-users/$NoSuchId/revoke-sessions", "admin.users.write", $null),
    @("GET", "$Ap/roles?Page=1&PageSize=5", "admin.roles.read", $null),
    @("GET", "$Ap/roles/access-matrix", "admin.roles.read", $null),
    @("GET", "$Ap/roles/$NoSuchId", "admin.roles.read", $null),
    @("POST", "$Ap/roles", "admin.roles.write", @{ persianTitle = "x" }),
    @("PUT", "$Ap/roles/$NoSuchId", "admin.roles.write", @{ persianTitle = "x" }),
    @("POST", "$Ap/roles/$NoSuchId/activate", "admin.roles.write", $null),
    @("POST", "$Ap/roles/$NoSuchId/deactivate", "admin.roles.write", $null),
    @("GET", "$Ap/permissions?Page=1&PageSize=5", "admin.permissions.read", $null),
    @("GET", "$Ap/permissions/$NoSuchId", "admin.permissions.read", $null),
    @("POST", "$Ap/permissions", "admin.permissions.write", @{ title = "x" }),
    @("PUT", "$Ap/permissions/$NoSuchId", "admin.permissions.write", @{ title = "x" }),
    @("POST", "$Ap/permissions/$NoSuchId/activate", "admin.permissions.write", $null),
    @("POST", "$Ap/permissions/$NoSuchId/deactivate", "admin.permissions.write", $null),
    @("GET", "$Ap/branches?Page=1&PageSize=5", "admin.branches.read", $null),
    @("GET", "$Ap/branches/$NoSuchId", "admin.branches.read", $null),
    @("POST", "$Ap/branches", "admin.branches.write", @{ code = "x" }),
    @("PUT", "$Ap/branches/$NoSuchId", "admin.branches.write", @{ title = "x" }),
    @("POST", "$Ap/branches/$NoSuchId/activate", "admin.branches.write", $null),
    @("POST", "$Ap/branches/$NoSuchId/deactivate", "admin.branches.write", $null),
    @("GET", "$Ap/applications?Page=1&PageSize=5", "admin.applications.read", $null),
    @("GET", "$Ap/applications/$NoSuchId", "admin.applications.read", $null),
    @("POST", "$Ap/applications", "admin.applications.write", @{ title = "x" }),
    @("PUT", "$Ap/applications/$NoSuchId", "admin.applications.write", @{ title = "x" }),
    @("POST", "$Ap/applications/$NoSuchId/activate", "admin.applications.write", $null),
    @("POST", "$Ap/applications/$NoSuchId/deactivate", "admin.applications.write", $null),
    @("GET", "$Ap/security-events?Page=1&PageSize=5", "admin.security-events.read", $null),
    @("GET", "$Ap/access-reviews?Page=1&PageSize=5", "admin.access-reviews.read", $null),
    @("GET", "$Ap/access-reviews/$NoSuchId", "admin.access-reviews.read", $null),
    @("POST", "$Ap/access-reviews", "admin.access-reviews.decide", @{ title = "x"; durationDays = 1 }),
    @("POST", "$Ap/access-reviews/$NoSuchId/confirm", "admin.access-reviews.decide", @{ panelUserId = "$sample"; roleId = "$sample" }),
    @("POST", "$Ap/access-reviews/$NoSuchId/revoke", "admin.access-reviews.decide", @{ panelUserId = "$sample"; roleId = "$sample" }),
    @("POST", "$Ap/access-reviews/$NoSuchId/close", "admin.access-reviews.decide", $null),
    @("GET", "$Ap/panel-access/me", "", $null),
    @("POST", "$Ap/authentication/my-password", "", @{ currentPassword = "x"; newPassword = "y" }),
    @("GET", "$Fc", "facility.contracts.view", $null),
    @("GET", "$Fc/facility-types", "facility.contracts.view", $null),
    @("GET", "$Fc/branches", "facility.contracts.view", $null),
    @("GET", "$Fc/c-1/file", "facility.contracts.download", $null),
    @("GET", "$Fc/archive?NationalCode=0012345678", "facility.contracts.download", $null),
    @("GET", "$Rs/me", "", $null),
    @("GET", "$Rs/reports/branches", "sample.reports.read", $null),
    @("POST", "$Rs/reports/branches/refresh", "sample.reports.write", $null)
)

if (Want "authz") {
    Set-QaArea "authorization matrix (401 / 403 / CSRF)"
    $n = 0
    foreach ($e in $matrix) {
        $n++; $m, $p, $key, $body = $e
        $short = "$m $($p -replace '^/gateway/', '' -replace '\?.*$', '')"
        $r = Send $m $p -Body $body
        Check ("AZ-{0:D2}a" -f $n) "$short anonymous -> 401" ($r.status -eq 401) (Brief $r) "high"
        if ($key) {
            $r = Send $m $p -Session $users.noperm.session -Body $body
            Check ("AZ-{0:D2}b" -f $n) "$short user without '$key' -> 403" ($r.status -eq 403) (Brief $r) "high"
        }
        if ($m -ne "GET") {
            $s = if ($p -like "/gateway/resource-sample/*") { $users.global.session } else { $owner }
            $r = Send $m $p -Session $s -Body $body -NoCsrf
            Check ("AZ-{0:D2}c" -f $n) "$short with session but no X-CSRF-Token -> 403" ($r.status -eq 403) (Brief $r) "high"
        }
    }
    # owner has no contract/sample keys? check what a Global user sees on the same POST with CSRF
    $r = Send POST "$Rs/reports/branches/refresh" -Session $users.global.session
    Check "AZ-90" "RS refresh with session + CSRF + key -> 204" ($r.status -eq 204) (Brief $r)
    $r = Send GET "$Ap/panel-users?Page=1&PageSize=5" -Session $users.admin.session
    Check "AZ-91" "admin role (users.read) can list users" (Ok $r) (Brief $r)
    $r = Send POST "$Ap/permissions" -Session $users.admin.session -Body @{ key = "qa.x.$run"; title = "x" }
    Check "AZ-92" "admin role without permissions.write cannot create a permission -> 403" ($r.status -eq 403) (Brief $r)
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "permissions") {
    Set-QaArea "permissions"
    $k = "qa.perm.$run"
    $r = Send POST "$Ap/permissions" -Session $owner -Body @{ key = $k; title = "QA perm"; isInternal = $false; isActive = $true }
    Check "PRM-01" "create permission" (Ok $r) (Brief $r)
    $permId = $r.json.data.id
    $r = Send POST "$Ap/permissions" -Session $owner -Body @{ key = $k; title = "QA perm 2"; isInternal = $false; isActive = $true }
    Check "PRM-02" "duplicate key refused (not 500)" ((-not $r.json.isSuccess) -and $r.status -lt 500) (Brief $r)
    $r = Send POST "$Ap/permissions" -Session $owner -Body @{ key = $k.ToUpper(); title = "QA perm upper" }
    Check "PRM-03" "same key in another case refused (keys are checked Ordinal in the filter)" (-not $r.json.isSuccess) (Brief $r) "medium"
    $r = Send POST "$Ap/permissions" -Session $owner -Body @{ key = "bad key with spaces <script>"; title = "x" }
    Check "PRM-04" "key with spaces / markup refused" (-not $r.json.isSuccess) (Brief $r) "low"
    $r = Send POST "$Ap/permissions" -Session $owner -Body @{ key = "qa.k2.$run"; title = "" }
    Check "PRM-05" "empty title -> 400" ($r.status -eq 400) (Brief $r)
    $r = Send POST "$Ap/permissions" -Session $owner -Body @{ key = "qa.k3.$run"; title = "x"; parentId = "$NoSuchId" }
    Check "PRM-06" "unknown parentId refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send GET "$Ap/permissions/$permId" -Session $owner
    Check "PRM-07" "get permission" ((Ok $r) -and $r.json.data.key -eq $k) (Brief $r)
    $r = Send PUT "$Ap/permissions/$permId" -Session $owner -Body @{ key = $k; title = "QA perm edited" }
    Check "PRM-08" "update title" ((Ok $r) -and $r.json.data.title -eq "QA perm edited") (Brief $r)
    $r = Send PUT "$Ap/permissions/$($permIds['qa.dummy'])" -Session $owner -Body @{ key = $k; title = "steal key" }
    Check "PRM-09" "update to a key another permission has refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/permissions/$permId/deactivate" -Session $owner
    Check "PRM-10" "deactivate" (Ok $r) (Brief $r)
    $r = Send POST "$Ap/permissions/$permId/deactivate" -Session $owner
    Check "PRM-11" "deactivate again is harmless" ($r.status -lt 500) (Brief $r)
    $r = Send POST "$Ap/permissions/$permId/activate" -Session $owner
    Check "PRM-12" "activate" (Ok $r) (Brief $r)
    $r = Send GET "$Ap/permissions/not-a-guid" -Session $owner
    Check "PRM-13" "non-guid id -> 404" ($r.status -eq 404) (Brief $r)
    $r = Send GET "$Ap/permissions/$NoSuchId" -Session $owner
    Check "PRM-14" "unknown id -> 404 with error envelope" ($r.status -eq 404 -and $r.json) (Brief $r)
    # deactivating a key takes it away at once
    $r = Send POST "$Ap/permissions/$($permIds['qa.dummy'])/deactivate" -Session $owner
    $me = Send GET "$Ap/panel-access/me" -Session $users.noperm.session
    Note "PRM-15" "user whose only role grants only a deactivated key" "panel-access/me -> HTTP $($me.status) keys=$(@($me.json.data.keys) -join ',')"
    [void](Send POST "$Ap/permissions/$($permIds['qa.dummy'])/activate" -Session $owner)
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "roles") {
    Set-QaArea "roles / groups"
    $r = Send POST "$Ap/roles" -Session $owner -Body @{ kind = 0; persianTitle = "qa-admin-$run"; scope = 0; permissionIds = @() }
    Check "ROL-01" "duplicate role title refused (not 500)" ((-not $r.json.isSuccess) -and $r.status -lt 500) (Brief $r)
    $r = Send POST "$Ap/roles" -Session $owner -Body @{ kind = 99; persianTitle = "x$run"; scope = 0 }
    Check "ROL-02" "kind out of enum -> 400" ($r.status -eq 400) (Brief $r)
    $r = Send POST "$Ap/roles" -Session $owner -Body @{ kind = 0; persianTitle = "x2$run"; scope = 7 }
    Check "ROL-03" "scope out of enum -> 400" ($r.status -eq 400) (Brief $r)
    $r = Send POST "$Ap/roles" -Session $owner -Body @{ kind = 0; persianTitle = "x3$run"; scope = 0; permissionIds = @("$NoSuchId") }
    Check "ROL-04" "unknown permission id refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/roles" -Session $owner -Body @{ kind = 0; persianTitle = "x4$run"; scope = 0; userNames = @("no.such.user.$run") }
    Check "ROL-05" "unknown member user name refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/roles" -Session $owner -Body @{ kind = 1; persianTitle = "qa-group-$run"; scope = 0; permissionIds = @($permIds["sample.reports.read"]); userNames = @($users.noperm.userName) }
    Check "ROL-06" "create group with a member" (Ok $r) (Brief $r)
    $group = $r.json.data.id
    $r = Send GET "$Ap/roles?Page=1&PageSize=200&Kind=1" -Session $owner
    Check "ROL-07" "list Kind=1 returns groups only" ((Ok $r) -and -not @($r.json.data.items | Where-Object { $_.kind -ne 1 -and $_.kind -ne "Group" }).Count) (Brief $r)
    $r = Send GET "$Ap/roles/$roleBranch" -Session $owner
    Check "ROL-08" "get role detail with permissionIds and userNames" ((Ok $r) -and @($r.json.data.permissionIds).Count -ge 3 -and @($r.json.data.userNames) -contains $users.branch.userName) (Brief $r)
    $r = Send GET "$Ap/roles/access-matrix" -Session $owner
    Check "ROL-09" "access matrix lists roles and permissions" ((Ok $r) -and @($r.json.data.roles).Count -ge 5 -and @($r.json.data.permissions).Count -ge 10) (Brief $r)
    # scope rules
    $r = Send PUT "$Ap/panel-users/$($users.global.id)/roles" -Session $owner -Body @{ roleIds = @("$roleBranch") }
    Check "ROL-10" "branch-scope role for a user without branch code refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send PUT "$Ap/panel-users/$($users.global.id)/roles" -Session $owner -Body @{ roleIds = @("$roleGlobal", "$roleBranch") }
    Check "ROL-11" "mixing Global and Branch roles refused or resolved without widening" ($r.status -lt 500) (Brief $r)
    if (Ok $r) { $users.global.session = Login-Panel $users.global.userName $Strong $null "QA-global/1.0"; [void](Send PUT "$Ap/panel-users/$($users.global.id)/roles" -Session $owner -Body @{ roleIds = @("$roleGlobal") }); $users.global.session = Login-Panel $users.global.userName $Strong $null "QA-global/1.0" }
    $r = Send PUT "$Ap/panel-users/$($users.global.id)/roles" -Session $owner -Body @{ roleIds = @("$group") }
    Check "ROL-12" "a group cannot be given as a role (RoleKindMismatch)" (-not $r.json.isSuccess) (Brief $r)
    # role change ends sessions of members
    $before = Send GET "$Ap/panel-access/me" -Session $users.branch.session
    $r = Send PUT "$Ap/roles/$roleBranch" -Session $owner -Body @{ persianTitle = "qa-branch-$run"; isActive = $true; permissionIds = @($contractKeys + @("sample.reports.read") | ForEach-Object { $permIds[$_] }); userNames = @($users.branch.userName) }
    $after = Send GET "$Ap/panel-access/me" -Session $users.branch.session
    Note "ROL-13" "role saved with the same permissions/members" "before=$($before.status) after=$($after.status) (AGENTS.md: any change to a role's permissions or members ends members' sessions)"
    $r = Send PUT "$Ap/roles/$roleBranch" -Session $owner -Body @{ persianTitle = "qa-branch-$run"; isActive = $true; permissionIds = @($permIds["facility.contracts.view"]); userNames = @($users.branch.userName) }
    $after = Send GET "$Ap/panel-access/me" -Session $users.branch.session
    Check "ROL-14" "removing a permission from a role ends members' sessions (or at least removes the key at once)" ($after.status -eq 401 -or ((Ok $after) -and @($after.json.data.keys) -notcontains "facility.contracts.download")) (Brief $after)
    $users.branch.session = Login-Panel $users.branch.userName $Strong $null "QA-branch/1.0"
    [void](Send PUT "$Ap/roles/$roleBranch" -Session $owner -Body @{ persianTitle = "qa-branch-$run"; isActive = $true; permissionIds = @($contractKeys + @("sample.reports.read") | ForEach-Object { $permIds[$_] }); userNames = @($users.branch.userName) })
    $users.branch.session = Login-Panel $users.branch.userName $Strong $null "QA-branch/1.0"
    # deactivate role
    $r = Send POST "$Ap/roles/$roleNoPerm/deactivate" -Session $owner
    $me = Send GET "$Ap/panel-access/me" -Session $users.noperm.session
    Check "ROL-15" "deactivating a user's only role -> their session stops working" ((Ok $r) -and $me.status -eq 401) "deactivate=$($r.status) me=$($me.status)"
    $r = Send POST "$Ap/panel-users" -Session $owner -Body @{ userName = "qa.inrole.$run"; nationalCode = (New-NationalCode); mobileNumber = (New-Mobile); roleIds = @("$roleNoPerm"); password = $Temp }
    Check "ROL-16" "new user with an inactive role refused" (-not $r.json.isSuccess) (Brief $r)
    [void](Send POST "$Ap/roles/$roleNoPerm/activate" -Session $owner)
    $users.noperm.session = Login-Panel $users.noperm.userName $Strong $null "QA-noperm/1.0"
    $r = Send PUT "$Ap/roles/$roleGlobal" -Session $owner -Body @{ persianTitle = ("ن" * 300) }
    Check "ROL-17" "title over max length -> 400" ($r.status -eq 400) (Brief $r)
    $r = Send PUT "$Ap/roles/$roleGlobal" -Session $owner -Body @{ persianTitle = "qa-company-$run"; permissionIds = @($contractKeys | ForEach-Object { $permIds[$_] }); userNames = @($users.global.userName) }
    Check "ROL-18" "rename a role to another role's title refused" (-not $r.json.isSuccess) (Brief $r)
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "branches") {
    Set-QaArea "branches"
    $code = "9" + ($run.Substring($run.Length - 4))
    $r = Send POST "$Ap/branches" -Session $owner -Body @{ code = $code; title = "شعبه QA" }
    Check "BRN-01" "create branch" (Ok $r) (Brief $r)
    $bid = $r.json.data.id
    $r = Send POST "$Ap/branches" -Session $owner -Body @{ code = $code; title = "dup" }
    Check "BRN-02" "duplicate code refused (not 500)" ((-not $r.json.isSuccess) -and $r.status -lt 500) (Brief $r)
    $r = Send POST "$Ap/branches" -Session $owner -Body @{ code = ""; title = "x" }
    Check "BRN-03" "empty code refused" ((-not $r.json.isSuccess) -and $r.status -lt 500) (Brief $r)
    $r = Send POST "$Ap/branches" -Session $owner -Body @{ code = "<b>1</b>"; title = "x" }
    Check "BRN-04" "code with markup refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/branches" -Session $owner -Body @{ code = "8$run"; title = ("t" * 101) }
    Check "BRN-05" "title over 100 refused (not 500)" ((-not $r.json.isSuccess) -and $r.status -lt 500) (Brief $r)
    $r = Send PUT "$Ap/branches/$bid" -Session $owner -Body @{ title = "شعبه QA ویرایش" }
    Check "BRN-06" "update title" ((Ok $r) -and $r.json.data.title -eq "شعبه QA ویرایش") (Brief $r)
    $r = Send GET "$Ap/branches?Page=1&PageSize=200&Term=$code" -Session $owner
    Check "BRN-07" "search by code" ((Ok $r) -and @($r.json.data.items | Where-Object { $_.code -eq $code }).Count -eq 1) (Brief $r)
    $r = Send POST "$Ap/branches/$bid/deactivate" -Session $owner
    Check "BRN-08" "deactivate" (Ok $r) (Brief $r)
    $r = Send GET "$Ap/branches?Page=1&PageSize=200&IsActive=false" -Session $owner
    Check "BRN-09" "filter IsActive=false" ((Ok $r) -and @($r.json.data.items | Where-Object { $_.id -eq $bid }).Count -eq 1) (Brief $r)
    $r = Send POST "$Ap/panel-users" -Session $owner -Body @{ userName = "qa.inbr.$run"; nationalCode = (New-NationalCode); mobileNumber = (New-Mobile); branchCode = $code; roleIds = @("$roleBranch"); password = $Temp }
    Check "BRN-10" "new user in an inactive branch refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/panel-users" -Session $owner -Body @{ userName = "qa.nobr.$run"; nationalCode = (New-NationalCode); mobileNumber = (New-Mobile); branchCode = "77777"; roleIds = @("$roleBranch"); password = $Temp }
    Check "BRN-11" "new user in a branch not in the catalog refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/branches/$bid/activate" -Session $owner
    Check "BRN-12" "activate" (Ok $r) (Brief $r)
    $r = Send POST "$Ap/panel-users" -Session $owner -Body @{ userName = "qa.br.$run"; nationalCode = (New-NationalCode); mobileNumber = (New-Mobile); branchCode = $code; branchName = "FAKE NAME"; roleIds = @("$roleBranch"); password = $Temp }
    Check "BRN-13" "user branch name is taken from the catalog, not the request" ((Ok $r) -and $r.json.data.branchName -eq "شعبه QA ویرایش") (Brief $r)
    $users["br2"] = [pscustomobject]@{ id = $r.json.data.id }
    [void](Send POST "$Ap/branches/$bid/deactivate" -Session $owner)
    $r = Send GET "$Ap/panel-users/$($users.br2.id)" -Session $owner
    Note "BRN-14" "branch deactivated while users are in it" "user still $(if ($r.json.data.status) { 'status=' + $r.json.data.status }) (no rule for existing members)"
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "applications") {
    Set-QaArea "applications"
    $name = "qa-app-$run"
    $r = Send POST "$Ap/applications" -Session $owner -Body @{ applicationName = $name; title = "QA app" }
    Check "APP-01" "create application" (Ok $r) (Brief $r)
    $aid = $r.json.data.id
    $r = Send POST "$Ap/applications" -Session $owner -Body @{ applicationName = $name.ToUpper(); title = "dup" }
    Check "APP-02" "duplicate application name (other case) refused" ((-not $r.json.isSuccess) -and $r.status -lt 500) (Brief $r)
    $r = Send POST "$Ap/applications" -Session $owner -Body @{ applicationName = ""; title = "" }
    Check "APP-03" "empty name/title refused with 400" ($r.status -eq 400) (Brief $r) "low"
    $r = Send POST "$Ap/applications" -Session $owner -Body @{ applicationName = ("n" * 500); title = ("t" * 5000) }
    Check "APP-04" "very long name/title refused (not 500)" ((-not $r.json.isSuccess) -and $r.status -lt 500) (Brief $r)
    $r = Send PUT "$Ap/applications/$aid" -Session $owner -Body @{ title = "QA app 2" }
    Check "APP-05" "update" ((Ok $r) -and $r.json.data.title -eq "QA app 2") (Brief $r)
    $r = Send POST "$Ap/applications/$aid/deactivate" -Session $owner
    Check "APP-06" "deactivate" (Ok $r) (Brief $r)
    $r = Send PUT "$Ap/panel-users/$($users.global.id)" -Session $owner -Body @{ nationalCode = $users.global.nationalCode; mobileNumber = $users.global.mobile; applicationId = "$aid" }
    Check "APP-07" "assign an inactive application to a user refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/applications/$aid/activate" -Session $owner
    Check "APP-08" "activate" (Ok $r) (Brief $r)
    $r = Send GET "$Ap/applications?Page=1&PageSize=50&IsActive=true&Term=$name" -Session $owner
    Check "APP-09" "list filter" ((Ok $r) -and @($r.json.data.items).Count -eq 1) (Brief $r)
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "users") {
    Set-QaArea "panel users"
    function TryCreate([hashtable]$Over) {
        $b = @{ userName = "qa.v$(Get-Random).$run"; nationalCode = (New-NationalCode); mobileNumber = (New-Mobile); roleIds = @("$roleGlobal"); password = $Temp }
        foreach ($k in $Over.Keys) { $b[$k] = $Over[$k] }
        return Send POST "$Ap/panel-users" -Session $owner -Body $b
    }
    $r = TryCreate @{ nationalCode = "0012345670" }
    Check "USR-01" "invalid national code checksum refused" (-not $r.json.isSuccess) (Brief $r)
    $r = TryCreate @{ nationalCode = "1111111111" }
    Check "USR-02" "national code of one repeated digit refused" (-not $r.json.isSuccess) (Brief $r)
    $r = TryCreate @{ mobileNumber = "12345" }
    Check "USR-03" "invalid mobile refused" (-not $r.json.isSuccess) (Brief $r)
    $r = TryCreate @{ mobileNumber = "+989121234567" }
    Note "USR-04" "mobile in +98 form" (Brief $r)
    $r = TryCreate @{ password = "abc" }
    Check "USR-05" "weak initial password refused" (-not $r.json.isSuccess) (Brief $r)
    foreach ($bad in @("admin", "Root", "ad.min", "super-admin", "ab", "has space", "نام")) {
        $r = TryCreate @{ userName = $bad }
        Check "USR-06-$bad" "user name '$bad' refused (reserved/pattern)" (-not $r.json.isSuccess) (Brief $r)
    }
    $r = TryCreate @{ userName = $users.global.userName.ToUpper() }
    Check "USR-07" "duplicate user name (other case) refused" (-not $r.json.isSuccess) (Brief $r)
    $r = TryCreate @{ mobileNumber = $users.global.mobile }
    Check "USR-08" "duplicate mobile refused" (-not $r.json.isSuccess) (Brief $r)
    $r = TryCreate @{ nationalCode = $users.global.nationalCode }
    Check "USR-09" "duplicate national code refused" (-not $r.json.isSuccess) (Brief $r)
    $r = TryCreate @{ roleIds = @() }
    Check "USR-10" "no role -> 400" ($r.status -eq 400) (Brief $r)
    $r = TryCreate @{ roleIds = @("$NoSuchId") }
    Check "USR-11" "unknown role -> not found" ((-not $r.json.isSuccess) -and $r.status -lt 500) (Brief $r)
    $r = TryCreate @{ roleIds = @("$roleCompany") }
    Check "USR-12" "company role without companyId refused" (-not $r.json.isSuccess) (Brief $r)
    $r = TryCreate @{ email = "not-an-email" }
    Check "USR-13" "invalid email refused" (-not $r.json.isSuccess) (Brief $r) "low"
    $r = TryCreate @{ fullName = "<script>alert(1)</script>" }
    Note "USR-14" "full name with HTML markup stored as is?" "$(Brief $r)"
    $r = TryCreate @{ applicationId = "$NoSuchId" }
    Check "USR-15" "unknown applicationId refused" (-not $r.json.isSuccess) (Brief $r)

    $t = $users.global
    $r = Send GET "$Ap/panel-users/$($t.id)" -Session $owner
    Check "USR-20" "get user: no password hash in the answer" ((Ok $r) -and $r.text -notmatch '(?i)passwordHash|"password"') (Brief $r) "high"
    Note "USR-21" "national code and mobile returned unmasked to every admin.users.read holder" "$($r.json.data.nationalCode) / $($r.json.data.mobileNumber)"
    $r = Send GET "$Ap/panel-users?Page=1&PageSize=200&Term=qa.&IsActive=true" -Session $owner
    Check "USR-22" "list with Term and IsActive" ((Ok $r) -and @($r.json.data.items).Count -ge 5) (Brief $r)
    $newName = "qa.renamed.$run"
    $r = Send PUT "$Ap/panel-users/$($users.noperm.id)" -Session $owner -Body @{ userName = $newName; nationalCode = $users.noperm.nationalCode; mobileNumber = $users.noperm.mobile }
    Check "USR-23" "rename user" ((Ok $r) -and $r.json.data.userName -eq $newName) (Brief $r)
    $r = Send PUT "$Ap/panel-users/$($users.noperm.id)" -Session $owner -Body @{ userName = $users.global.userName; nationalCode = $users.noperm.nationalCode; mobileNumber = $users.noperm.mobile }
    Check "USR-24" "rename to an existing user name refused" (-not $r.json.isSuccess) (Brief $r)
    $me = Send GET "$Ap/panel-access/me" -Session $users.noperm.session
    Note "USR-25" "session after rename" "HTTP $($me.status) userName=$($me.json.data.userName)"
    $users.noperm.userName = $newName
    $r = Send PUT "$Ap/panel-users/$($users.noperm.id)" -Session $owner -Body @{ nationalCode = $users.noperm.nationalCode; mobileNumber = $users.global.mobile }
    Check "USR-26" "change mobile to another user's mobile refused" (-not $r.json.isSuccess) (Brief $r)
    $nm = New-Mobile
    $r = Send PUT "$Ap/panel-users/$($users.noperm.id)" -Session $owner -Body @{ nationalCode = $users.noperm.nationalCode; mobileNumber = $nm }
    $me = Send GET "$Ap/panel-access/me" -Session $users.noperm.session
    Check "USR-27" "change of the user's mobile (where the OTP goes) ends the user's sessions" ((Ok $r) -and $me.status -eq 401) "update=$($r.status) me=$($me.status)" "medium"
    $users.noperm.mobile = $nm
    $users.noperm.session = Login-Panel $users.noperm.userName $Strong $null "QA-noperm/1.0"
    $r = Send PUT "$Ap/panel-users/$($users.branch.id)" -Session $owner -Body @{ nationalCode = $users.branch.nationalCode; mobileNumber = $users.branch.mobile; branchCode = "" }
    Check "USR-28" "clearing branch code of a branch-scope user refused" (-not $r.json.isSuccess) (Brief $r) "high"
    # deactivate / activate
    $r = Send POST "$Ap/panel-users/$($users.noperm.id)/deactivate" -Session $owner
    $me = Send GET "$Ap/panel-access/me" -Session $users.noperm.session
    Check "USR-30" "deactivate ends sessions" ((Ok $r) -and $me.status -eq 401) "me=$($me.status)"
    $r = Send POST "$Ap/panel-users/$($users.noperm.id)/deactivate" -Session $owner
    Check "USR-31" "deactivate twice is harmless" ((Ok $r)) (Brief $r)
    $r = Send POST "$Ap/panel-users/$($users.noperm.id)/activate" -Session $owner
    Check "USR-32" "activate" ((Ok $r) -and (IsActiveStatus $r.json.data.status)) (Brief $r)
    $users.noperm.session = Login-Panel $users.noperm.userName $Strong $null "QA-noperm/1.0"
    # reset password
    $r = Send POST "$Ap/panel-users/$($users.noperm.id)/reset-password" -Session $owner -Body @{ newPassword = "weak" }
    Check "USR-33" "reset with weak password refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/panel-users/$($users.noperm.id)/reset-password" -Session $owner -Body @{ newPassword = "Reset1234x" }
    $me = Send GET "$Ap/panel-access/me" -Session $users.noperm.session
    Check "USR-34" "reset password -> mustChangePassword and sessions ended" ((Ok $r) -and $r.json.data.mustChangePassword -and $me.status -eq 401) "me=$($me.status) $(Brief $r)"
    $l = Step-Login $users.noperm.userName $Strong "QA-noperm/1.0"
    Check "USR-35" "old password stops working after reset" (-not $l.json.isSuccess) (Brief $l)
    $users.noperm.session = Login-Panel $users.noperm.userName "Reset1234x" "Again1234x" "QA-noperm/1.0"
    Check "USR-36" "login with reset password forces change, then works" ([bool]$users.noperm.session) ""
    # revoke sessions
    $r = Send POST "$Ap/panel-users/$($users.noperm.id)/revoke-sessions" -Session $owner
    $me = Send GET "$Ap/panel-access/me" -Session $users.noperm.session
    Check "USR-37" "revoke-sessions returns count 1 and the session dies" ((Ok $r) -and $r.json.data -eq 1 -and $me.status -eq 401) "$(Brief $r) me=$($me.status)"
    $r = Send POST "$Ap/panel-users/$($users.noperm.id)/revoke-sessions" -Session $owner
    Check "USR-38" "revoke-sessions with none open returns 0" ((Ok $r) -and $r.json.data -eq 0) (Brief $r)
    $users.noperm.session = Login-Panel $users.noperm.userName "Again1234x" $null "QA-noperm/1.0"
    # roles with ValidUntil
    $past = (Get-Date).AddMinutes(-5).ToString("s")
    $r = Send PUT "$Ap/panel-users/$($users.noperm.id)/roles" -Session $owner -Body @{ roleIds = @("$roleNoPerm"); validUntil = $past }
    Check "USR-39" "role membership valid-until in the past refused" (-not $r.json.isSuccess) (Brief $r)
    $soon = (Get-Date).AddSeconds(70).ToString("s")
    $r = Send PUT "$Ap/panel-users/$($users.noperm.id)/roles" -Session $owner -Body @{ roleIds = @("$roleNoPerm"); validUntil = $soon }
    Note "USR-40" "time-limited membership (70 s)" "$(Brief $r); local server time is used (DateTime.Now)"
    $users.noperm.session = Login-Panel $users.noperm.userName "Again1234x" $null "QA-noperm/1.0"
    # self-service on own account
    $r = Send POST "$Ap/panel-users/$($users.admin.id)/deactivate" -Session $users.admin.session
    $me = Send GET "$Ap/panel-access/me" -Session $users.admin.session
    Check "USR-41" "an admin cannot deactivate their own account (lock-out)" (-not (Ok $r)) "deactivate self=$(Brief $r)" "medium"
    if (Ok $r) {
        [void](Send POST "$Ap/panel-users/$($users.admin.id)/activate" -Session $owner)
        $users.admin.session = Login-Panel $users.admin.userName $Strong $null "QA-admin/1.0"
    }
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "escalation") {
    Set-QaArea "privilege escalation (admin with users.write only)"
    $a = $users.admin
    $r = Send PUT "$Ap/panel-users/$($a.id)/roles" -Session $a.session -Body @{ roleIds = @("$roleAdmin", "$roleSuper") }
    Check "ESC-01" "admin (users.write, no roles.write) cannot give THEMSELVES the superadmin role" (-not (Ok $r)) (Brief $r) "critical"
    if (Ok $r) {
        $a.session = Login-Panel $a.userName $Strong $null "QA-admin/1.0"
        $me = Send GET "$Ap/panel-access/me" -Session $a.session
        Note "ESC-02" "keys after self-escalation" (@($me.json.data.keys) -join ",")
        [void](Send PUT "$Ap/panel-users/$($a.id)/roles" -Session $owner -Body @{ roleIds = @("$roleAdmin") })
        $a.session = Login-Panel $a.userName $Strong $null "QA-admin/1.0"
    }
    # victim: a second superadmin made for this run (panel.owner is left alone so the run can be repeated)
    $victim = NewUser "super" @($roleSuper)
    $victim.session = Login-Panel $victim.userName $Temp $Strong "QA-super/1.0"
    $r = Send POST "$Ap/panel-users" -Session $a.session -Body @{ userName = "qa.esc.$run"; nationalCode = (New-NationalCode); mobileNumber = (New-Mobile); roleIds = @("$roleSuper"); password = $Temp }
    Check "ESC-03" "admin cannot create a NEW user with the superadmin role" (-not (Ok $r)) (Brief $r) "critical"
    $r = Send POST "$Ap/panel-users/$($victim.id)/revoke-sessions" -Session $a.session
    $me = Send GET "$Ap/panel-access/me" -Session $victim.session
    Check "ESC-04" "admin cannot force-logout a superadmin" (-not (Ok $r)) "$(Brief $r) superadmin me=$($me.status)" "high"
    $attackerMobile = New-Mobile
    $r = Send PUT "$Ap/panel-users/$($victim.id)" -Session $a.session -Body @{ nationalCode = $victim.nationalCode; mobileNumber = $attackerMobile }
    Check "ESC-05" "admin cannot move a superadmin's OTP mobile to a number they own" (-not (Ok $r)) (Brief $r) "critical"
    $r = Send POST "$Ap/panel-users/$($victim.id)/reset-password" -Session $a.session -Body @{ newPassword = "Taken1234x" }
    Check "ESC-06" "admin cannot reset a superadmin's password" (-not (Ok $r)) (Brief $r) "critical"
    $taken = $null
    try { $taken = Login-Panel $victim.userName "Taken1234x" "Mine1234xx" "QA-attacker/1.0" } catch { }
    $tkMe = if ($taken) { Send GET "$Ap/panel-access/me" -Session $taken } else { $null }
    Check "ESC-07" "chain: mobile moved + password reset does not let the admin log in as the superadmin" (-not ($tkMe -and $tkMe.status -eq 200)) $(if ($tkMe) { "attacker is now $($tkMe.json.data.userName) with $(@($tkMe.json.data.keys).Count) keys; OTP went to $attackerMobile" } else { "login refused" }) "critical"
    $r = Send POST "$Ap/panel-users/$($victim.id)/deactivate" -Session $a.session
    Check "ESC-08" "admin cannot deactivate a superadmin" (-not (Ok $r)) (Brief $r) "high"
    $ownerId = (Send GET "$Ap/panel-access/me" -Session $owner).json.data.userId
    $r = Send GET "$Ap/panel-users/$ownerId" -Session $a.session
    Note "ESC-09" "admin can read the superadmin's record (national code, mobile)" "HTTP $($r.status)"
    $r = Send PUT "$Ap/roles/$roleAdmin" -Session $a.session -Body @{ persianTitle = "qa-admin-$run"; permissionIds = @($permIds.Values | ForEach-Object { "$_" }); userNames = @($a.userName) }
    Check "ESC-10" "admin without roles.write cannot add permissions to their own role" ($r.status -eq 403) (Brief $r)
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "revocation") {
    Set-QaArea "revocation across services (BackOfficeIdentity -> Redis -> RS/FC)"
    $s = Login-Panel $users.global.userName $Strong $null "QA-global/1.0"
    $users.global.session = $s
    $a = Send GET "$Rs/me" -Session $s; $b = Send GET "$Fc/facility-types" -Session $s
    Check "REV-01" "fresh session works in RS and FC (warms their cache)" ($a.status -eq 200 -and $b.status -eq 200) "rs=$($a.status) fc=$($b.status)"
    [void](Send POST "$Ap/authentication/logout" -Session $s)
    $sw = [Diagnostics.Stopwatch]::StartNew()
    $rsR = Send GET "$Rs/me" -Session $s; $fcR = Send GET "$Fc/facility-types" -Session $s
    Check "REV-02" "right after logout: RS and FC answer 401 (no stale cache)" ($rsR.status -eq 401 -and $fcR.status -eq 401) "rs=$($rsR.status) fc=$($fcR.status) after $($sw.ElapsedMilliseconds) ms" "high"
    $s = Login-Panel $users.global.userName $Strong $null "QA-global/1.0"
    [void](Send GET "$Rs/reports/branches" -Session $s)
    [void](Send POST "$Ap/panel-users/$($users.global.id)/revoke-sessions" -Session $owner)
    $rsR = Send GET "$Rs/reports/branches" -Session $s
    Check "REV-03" "admin revoke-sessions: RS answers 401 at once" ($rsR.status -eq 401) (Brief $rsR) "high"
    $s = Login-Panel $users.global.userName $Strong $null "QA-global/1.0"
    [void](Send GET "$Rs/reports/branches" -Session $s)
    $r = Send PUT "$Ap/roles/$roleGlobal" -Session $owner -Body @{ persianTitle = "qa-global-$run"; isActive = $true; permissionIds = @($contractKeys | ForEach-Object { $permIds[$_] }); userNames = @($users.global.userName) }
    $t0 = Get-Date; $first = $null; $seen = @()
    for ($i = 0; $i -lt 40; $i++) {
        $x = Send GET "$Rs/reports/branches" -Session $s
        $seen += $x.status
        if ($x.status -ne 200) { $first = ((Get-Date) - $t0).TotalSeconds; break }
        Start-Sleep -Seconds 1
    }
    Check "REV-04" "sample.reports.read removed from the role: RS stops answering 200 within 1 s" ($first -ne $null -and $first -le 1.5) ("RS kept answering 200 for " + $(if ($first -ne $null) { "{0:N1} s" -f $first } else { "> 40 s" }) + " statuses=" + (($seen | Select-Object -Unique) -join ",")) "medium"
    [void](Send PUT "$Ap/roles/$roleGlobal" -Session $owner -Body @{ persianTitle = "qa-global-$run"; isActive = $true; permissionIds = @(($contractKeys + @("sample.reports.read", "sample.reports.write")) | ForEach-Object { $permIds[$_] }); userNames = @($users.global.userName) })
    $users.global.session = Login-Panel $users.global.userName $Strong $null "QA-global/1.0"
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "contracts") {
    Set-QaArea "facility contracts (scope, IDOR, files, zip)"
    $g = $users.global.session; $b = $users.branch.session; $c = $users.company.session
    $all = Send GET "$($Fc)?Page=1&PageSize=100" -Session $g
    Check "FCN-01" "Global user lists contracts" ($all.status -eq 200 -and $all.json.total -ge 5) (Brief $all)
    $mine = Send GET "$($Fc)?Page=1&PageSize=100" -Session $b
    Check "FCN-02" "branch user sees only branch 001" ($mine.status -eq 200 -and $mine.json.total -ge 1 -and -not @($mine.json.items | Where-Object { $_.branchCode -ne "001" }).Count) (Brief $mine) "high"
    $r = Send GET "$($Fc)?BranchCode=002" -Session $b
    Check "FCN-03" "branch user asking for branch 002 gets nothing" ($r.status -eq 200 -and $r.json.total -eq 0) (Brief $r) "high"
    $r = Send GET "$($Fc)?BranchCode=%20001%20" -Session $b
    Check "FCN-04" "branch filter ' 001 ' (spaces) does not widen scope" ($r.status -eq 200 -and -not @($r.json.items | Where-Object { $_.branchCode -ne "001" }).Count) (Brief $r)
    $r = Send GET "$Fc" -Session $c
    Check "FCN-05" "company-scope user sees no contract" ($r.status -eq 200 -and $r.json.total -eq 0) (Brief $r)
    $other = @($all.json.items | Where-Object { $_.branchCode -ne "001" })[0]
    $own = @($all.json.items | Where-Object { $_.branchCode -eq "001" })[0]
    $r = Send GET "$Fc/$($other.id)/file" -Session $b
    Check "FCN-06" "branch user downloading another branch's file -> 404 (IDOR)" ($r.status -eq 404) (Brief $r) "critical"
    $r = Send GET "$Fc/$($own.id)/file" -Session $b
    $isPdf = $r.bytes.Length -gt 4 -and [Text.Encoding]::ASCII.GetString($r.bytes, 0, 4) -eq "%PDF"
    Check "FCN-07" "own branch file -> 200 application/pdf starting with %PDF" ($r.status -eq 200 -and (Header $r "Content-Type") -like "application/pdf*" -and $isPdf) (Brief $r)
    Check "FCN-08" "Content-Disposition attachment with a safe .pdf name" ((Header $r "Content-Disposition") -match 'attachment; filename=[^/\\]+\.pdf') (Header $r "Content-Disposition")
    $txt = [Text.Encoding]::ASCII.GetString($r.bytes)
    Check "FCN-09" "the PDF is a real document (has pages), not only a header" ($txt -match '/Page' -or $r.bytes.Length -gt 500) "$($r.bytes.Length) bytes: $($txt -replace '\s+', ' ')" "low"
    $r = Send GET "$Fc/c-404/file" -Session $g
    Check "FCN-10" "unknown contract id -> 404" ($r.status -eq 404) (Brief $r)
    $r = Send GET "$Fc/..%2f..%2fetc%2fpasswd/file" -Session $g
    Check "FCN-11" "encoded path traversal in id -> 404, no file" ($r.status -in @(400, 404)) (Brief $r)
    $r = Send GET "$Fc/archive" -Session $g
    Check "FCN-12" "archive without national code -> 400 problem" ($r.status -eq 400) (Brief $r)
    $nc = $own.nationalCode
    $r = Send GET "$Fc/archive?NationalCode=$nc" -Session $g
    $zipOk = $false; $entries = @()
    if ($r.status -eq 200) {
        $zp = Join-Path ([IO.Path]::GetTempPath()) "qa-$run.zip"
        [IO.File]::WriteAllBytes($zp, $r.bytes)
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        try { $z = [IO.Compression.ZipFile]::OpenRead($zp); $entries = @($z.Entries | ForEach-Object { $_.FullName }); $z.Dispose(); $zipOk = $entries.Count -ge 1 } catch { }
    }
    Check "FCN-13" "archive of one national code -> valid zip with all their files" ($zipOk -and $entries.Count -eq @($all.json.items | Where-Object { $_.nationalCode -eq $nc }).Count) "$(Brief $r) entries=$($entries -join ',')"
    Check "FCN-14" "zip file name contracts-<nationalCode>.zip" ((Header $r "Content-Disposition") -match "contracts-$nc\.zip") (Header $r "Content-Disposition")
    $r = Send GET "$Fc/archive?NationalCode=$nc" -Session $b
    $cnt = 0
    if ($r.status -eq 200) { $zp = Join-Path ([IO.Path]::GetTempPath()) "qa-b-$run.zip"; [IO.File]::WriteAllBytes($zp, $r.bytes); $z = [IO.Compression.ZipFile]::OpenRead($zp); $cnt = $z.Entries.Count; $z.Dispose() }
    $ownCount = @($all.json.items | Where-Object { $_.nationalCode -eq $nc -and $_.branchCode -eq "001" }).Count
    Check "FCN-15" "branch user's archive holds only own-branch contracts" ($r.status -eq 200 -and $cnt -eq $ownCount) "$cnt files, expected $ownCount" "critical"
    $onlyOther = @($all.json.items | Where-Object { $_.branchCode -ne "001" -and -not (@($all.json.items | Where-Object { $_.branchCode -eq "001" }).nationalCode -contains $_.nationalCode) })[0]
    if ($onlyOther) {
        $r = Send GET "$Fc/archive?NationalCode=$($onlyOther.nationalCode)" -Session $b
        Check "FCN-16" "branch user: archive of a person with no own-branch contract -> 400 'not found'" ($r.status -eq 400) (Brief $r) "high"
    }
    $r = Send GET "$Fc/branches" -Session $b
    Check "FCN-17" "branch filter list for a branch user shows only 001" ($r.status -eq 200 -and @($r.json).Count -eq 1 -and $r.json[0].code -eq "001") (Brief $r)
    $r = Send GET "$Fc/facility-types" -Session $b
    Check "FCN-18" "facility types list" ($r.status -eq 200 -and @($r.json).Count -ge 2) (Brief $r)
    $r = Send GET "$($Fc)?PageSize=1000" -Session $g
    Check "FCN-19" "PageSize=1000 clamped to 100" ($r.status -eq 200 -and $r.json.pageSize -le 100) (Brief $r)
    $r = Send GET "$($Fc)?Page=2147483647&PageSize=100" -Session $g
    Check "FCN-20" "Page=int.MaxValue returns an empty page (no overflow to page 1)" ($r.status -eq 200 -and @($r.json.items).Count -eq 0) "items=$(@($r.json.items).Count) $(Brief $r)" "low"
    $r = Send GET "$($Fc)?Page=-5&PageSize=-1" -Session $g
    Check "FCN-21" "negative paging clamped (200, not 500)" ($r.status -eq 200) (Brief $r)
    $r = Send GET "$($Fc)?Page=abc" -Session $g
    Check "FCN-22" "non-numeric Page -> 400" ($r.status -eq 400) (Brief $r)
    $r = Send GET "$($Fc)?NationalCode=0012345678'%20OR%201=1--" -Session $g
    Check "FCN-23" "injection-like national code filter returns nothing" ($r.status -eq 200 -and $r.json.total -eq 0) (Brief $r)
    $r = Send GET "$Fc/c-1/file" -Session $users.noperm.session
    Check "FCN-24" "user without download key -> 403" ($r.status -eq 403) (Brief $r)
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "sample") {
    Set-QaArea "resource sample"
    $r = Send GET "$Rs/me" -Session $users.branch.session
    Check "RSM-01" "RS /me shows Branch scope 001 and keys from BackOfficeIdentity" ($r.status -eq 200 -and $r.json.scopeType -eq "Branch" -and $r.json.scopeId -eq "001") (Brief $r)
    $r = Send GET "$Rs/reports/branches" -Session $users.branch.session
    Check "RSM-02" "branch report only branch 001" ($r.status -eq 200 -and -not @($r.json | Where-Object { $_.branchCode -ne "001" }).Count) (Brief $r) "high"
    $r = Send GET "$Rs/reports/branches" -Session $users.global.session
    Check "RSM-03" "global report has several branches" ($r.status -eq 200 -and @($r.json).Count -ge 2) (Brief $r)
    $r = Send GET "$Rs/reports/branches" -Session $users.company.session
    Check "RSM-04" "company report filtered by company" ($r.status -eq 200) (Brief $r)
    $r = Send GET "$Rs/me" -Session $users.branch.session -UserAgent "Stolen/1"
    Check "RSM-05" "RS: session from another User-Agent -> 401" ($r.status -eq 401) (Brief $r) "high"
    $r = Send GET "$Rs/nope" -Session $users.global.session
    Check "RSM-06" "RS unknown route -> 404 problem+json" ($r.status -eq 404) (Brief $r)
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "paging") {
    Set-QaArea "paging edge cases (BackOfficeIdentity lists)"
    foreach ($list in @("panel-users", "roles", "permissions", "branches", "applications", "security-events", "access-reviews")) {
        $r = Send GET "$Ap/$($list)?Page=0" -Session $owner
        Check "PAG-$list-1" "$list Page=0 -> 400" ($r.status -eq 400) (Brief $r) "low"
        $r = Send GET "$Ap/$($list)?PageSize=201" -Session $owner
        Check "PAG-$list-2" "$list PageSize=201 -> 400" ($r.status -eq 400) (Brief $r) "low"
        $r = Send GET "$Ap/$($list)?PageSize=200" -Session $owner
        Check "PAG-$list-3" "$list PageSize=200 -> 200" (Ok $r) (Brief $r)
        $r = Send GET "$Ap/$($list)?Page=99999" -Session $owner
        Check "PAG-$list-4" "$list far page -> empty items, total kept" ((Ok $r) -and @($r.json.data.items).Count -eq 0) (Brief $r)
        $r = Send GET "$Ap/$($list)?Page=2147483647&PageSize=200" -Session $owner
        Check "PAG-$list-5" "$list Page=int.MaxValue -> empty (no overflow)" ((Ok $r) -and @($r.json.data.items).Count -eq 0) "items=$(@($r.json.data.items).Count) $(Brief $r)" "low"
        $r = Send GET ("$Ap/$($list)?Term=" + ("x" * 101)) -Session $owner
        Check "PAG-$list-6" "$list Term of 101 chars -> 400" ($r.status -eq 400) (Brief $r) "low"
        $r = Send GET ("$Ap/$($list)?Term=" + [uri]::EscapeDataString("%_[]'--")) -Session $owner
        Check "PAG-$list-7" "$list Term with LIKE wildcards / quote -> 200, no error" ((Ok $r)) (Brief $r)
    }
    $r = Send GET ("$Ap/panel-users?PageSize=200&Term=" + [uri]::EscapeDataString("%")) -Session $owner
    $all = Send GET "$Ap/panel-users?PageSize=200" -Session $owner
    Check "PAG-10" "Term='%' is literal, not 'match everything'" ((Ok $r) -and $r.json.data.total -lt $all.json.data.total) "term%=$($r.json.data.total) all=$($all.json.data.total)" "low"
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "events") {
    Set-QaArea "security events (audit)"
    $r = Send GET "$Ap/security-events?PageSize=200" -Session $owner
    Check "EVT-01" "list security events" (Ok $r) (Brief $r)
    $types = @($r.json.data.items | ForEach-Object { "$($_.type)" } | Select-Object -Unique)
    Note "EVT-02" "event types seen" ($types -join ",")
    $admin = @($r.json.data.items | Where-Object { "$($_.type)" -in @("15", "AdminAction") })
    Check "EVT-03" "admin actions logged (AdminAction)" ($admin.Count -ge 1) "count=$($admin.Count)"
    $leak = @($r.json.data.items | Where-Object { $_.reason -match 'Temp1234ab|Strong1234x|Reset1234x|Newer1234x' })
    Check "EVT-04" "no password in any event reason" ($leak.Count -eq 0) (($leak | Select-Object -First 2 | ForEach-Object { $_.reason }) -join " | ") "critical"
    $unk = @($r.json.data.items | Where-Object { $_.userName -like "no.such.user.$run" })
    Check "EVT-05" "unknown user name stored masked (ab***(n))" ($unk.Count -eq 0) "found clear: $($unk.Count)"
    $r = Send GET "$Ap/security-events?From=2026-12-31&To=2026-01-01" -Session $owner
    Check "EVT-06" "From > To -> 400" ($r.status -eq 400) (Brief $r)
    $r = Send GET "$Ap/security-events?Type=999" -Session $owner
    Check "EVT-07" "unknown Type -> 400" ($r.status -eq 400) (Brief $r)
    $r = Send GET "$Ap/security-events?PanelUserId=$($users.global.id)&Success=true&PageSize=200" -Session $owner
    Check "EVT-08" "filter by user + success" ((Ok $r) -and -not @($r.json.data.items | Where-Object { -not $_.success }).Count) (Brief $r)
    $r = Send GET "$Ap/security-events?Type=1&PageSize=5" -Session $owner
    Check "EVT-09" "events carry IP and user agent" ((Ok $r) -and $r.json.data.items[0].ipAddress -and $r.json.data.items[0].userAgent) (Brief $r)
    Note "EVT-10" "IP recorded behind Kong" "$($r.json.data.items[0].ipAddress) (should be the client, not Kong's 172.28.x)"
    $r = Send GET "$Ap/security-events?Type=2&PageSize=200" -Session $owner
    Check "EVT-11" "LoginFailed events recorded" ((Ok $r) -and $r.json.data.total -ge 3) (Brief $r)
    $r = Send GET "$Ap/security-events?PageSize=200" -Session $owner
    $denied = @($r.json.data.items | Where-Object { $_.path -and "$($_.type)" -match '^(9|10|11|12|AccessDenied|Unauthorized|Forbidden)$' })
    Note "EVT-12" "401/403 recorded as events" "count in last 200: $($denied.Count)"
    $c = New-Captcha "QA-Spoof/1.0"
    [void](Send POST "$Ap/authentication/login" -UserAgent "QA-Spoof/1.0" -Headers @{ "X-Forwarded-For" = "6.6.6.6"; "X-Real-IP" = "6.6.6.6" } -Body @{ userName = $users.global.userName; password = "Wrong1234x"; captchaToken = $c.token; captchaValue = $c.value })
    $r = Send GET "$Ap/security-events?Type=2&PanelUserId=$($users.global.id)&PageSize=1" -Session $owner
    Check "EVT-13" "client-sent X-Forwarded-For is not taken as the event IP" ((Ok $r) -and $r.json.data.items[0].ipAddress -ne "6.6.6.6") "recorded ip=$($r.json.data.items[0].ipAddress)" "high"
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "concurrency") {
    Set-QaArea "concurrency"
    $ua = "QA-Par/1.0"
    $l = Step-Login $users.company.userName $Strong $ua
    $tr = $l.json.data.otpTracker
    $res = Send-Parallel (@(1..5) | ForEach-Object { @{ Method = "POST"; Path = "$Ap/authentication/login/otp"; UserAgent = $ua; Body = @{ otpTracker = $tr; code = $OtpCode } } })
    $wins = @($res | Where-Object { SessionFrom $_ $ua }).Count
    Check "CON-01" "5 parallel right OTPs on one challenge -> exactly 1 session" ($wins -eq 1) "sessions=$wins statuses=$(($res | ForEach-Object { $_.status }) -join ',')" "high"
    Check "CON-02" "parallel OTP losers get 4xx, never 500" (-not @($res | Where-Object { $_.status -ge 500 }).Count) (($res | ForEach-Object { $_.status }) -join ',')
    $users.company.session = SessionFrom (@($res | Where-Object { SessionFrom $_ $ua })[0]) $ua
    $l = Step-Login $users.company.userName $Strong "QA-Par2/1.0"
    $tr = $l.json.data.otpTracker
    $res = Send-Parallel (@(1..12) | ForEach-Object { @{ Method = "POST"; Path = "$Ap/authentication/login/otp"; UserAgent = "QA-Par2/1.0"; Body = @{ otpTracker = $tr; code = ("1000{0:D2}" -f $_) } } })
    $after = Send POST "$Ap/authentication/login/otp" -UserAgent "QA-Par2/1.0" -Body @{ otpTracker = $tr; code = $OtpCode }
    $evaluated = @($res | Where-Object { (ErrCode $_) -match "OtpWrong|OtpLocked" }).Count
    $conflicts = @($res | Where-Object { (ErrCode $_) -match "Conflict" }).Count
    Check "CON-03" "12 parallel wrong codes: at most 5 are evaluated (others conflict without telling right from wrong)" ($evaluated -le 5) "evaluated=$evaluated conflicts=$conflicts parallel=$(($res | ForEach-Object { ErrCode $_ }) -join ',')" "high"
    Note "CON-03b" "right code after the parallel burst" "$(if (SessionFrom $after 'x') { 'accepted: only ' + $evaluated + ' of 12 guesses counted toward MaxFails=5' } else { 'refused' })"
    Check "CON-04" "parallel wrong codes: no 500" (-not @($res | Where-Object { $_.status -ge 500 }).Count) (($res | ForEach-Object { $_.status }) -join ',')
    $users.company.session = Login-Panel $users.company.userName $Strong $null "QA-company/1.0"
    $name = "qa.race.$run"
    $res = Send-Parallel (@(1..5) | ForEach-Object { @{ Method = "POST"; Path = "$Ap/panel-users"; Session = $owner; Body = @{ userName = $name; nationalCode = (New-NationalCode); mobileNumber = (New-Mobile); roleIds = @("$roleGlobal"); password = $Temp } } })
    $okCount = @($res | Where-Object { $_.json.isSuccess }).Count
    Check "CON-05" "5 parallel creates of one user name -> exactly 1 created" ($okCount -eq 1) "created=$okCount statuses=$(($res | ForEach-Object { $_.status }) -join ',')" "high"
    Check "CON-06" "parallel duplicate creates: no 500" (-not @($res | Where-Object { $_.status -ge 500 }).Count) (($res | ForEach-Object { Brief $_ }) -join ' || ')
    $res = Send-Parallel (@(1..4) | ForEach-Object { @{ Method = "PUT"; Path = "$Ap/roles/$roleCompany"; Session = $owner; Body = @{ persianTitle = "qa-company-$run"; description = "p$_"; isActive = $true; permissionIds = @(($contractKeys + @("sample.reports.read")) | ForEach-Object { $permIds[$_] }); userNames = @($users.company.userName) } } })
    Check "CON-07" "4 parallel updates of one role: no 500 (conflict = 409 or success)" (-not @($res | Where-Object { $_.status -ge 500 }).Count) (($res | ForEach-Object { $_.status }) -join ',')
    $code = "6" + $run.Substring($run.Length - 4)
    $res = Send-Parallel (@(1..4) | ForEach-Object { @{ Method = "POST"; Path = "$Ap/branches"; Session = $owner; Body = @{ code = $code; title = "race $_" } } })
    Check "CON-08" "4 parallel creates of one branch code -> 1 created, no 500" (@($res | Where-Object { $_.json.isSuccess }).Count -eq 1 -and -not @($res | Where-Object { $_.status -ge 500 }).Count) (($res | ForEach-Object { $_.status }) -join ',')
    $s = Login-Panel $users.global.userName $Strong $null "QA-global/1.0"
    $users.global.session = $s
    $res = Send-Parallel (@(1..6) | ForEach-Object { @{ Method = "GET"; Path = "$Ap/panel-access/me"; Session = $s } })
    Check "CON-09" "6 parallel requests of one session (LastSeenAt touch) -> all 200" (-not @($res | Where-Object { $_.status -ne 200 }).Count) (($res | ForEach-Object { $_.status }) -join ',')
    $victim = "qa.par.victim.$run"
    $caps = @(1..8 | ForEach-Object { New-Captcha "QA-ParT/1.0" })
    $res = Send-Parallel ($caps | ForEach-Object { @{ Method = "POST"; Path = "$Ap/authentication/login"; UserAgent = "QA-ParT/1.0"; Body = @{ userName = $victim; password = "Wrong1234x"; captchaToken = $_.token; captchaValue = $_.value } } })
    Check "CON-10" "8 parallel first failures of a new name: no 500 (throttle unique key race)" (-not @($res | Where-Object { $_.status -ge 500 }).Count) (($res | ForEach-Object { "$($_.status):$(ErrCode $_)" }) -join ',')
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "envelope") {
    Set-QaArea "error envelopes"
    $r = Send GET "$Ap/no-such-route" -Session $owner
    Check "ENV-01" "BackOfficeIdentity 404 has a JSON body" ($r.status -eq 404 -and $r.text) "body='$($r.text)'" "low"
    $r = Send DELETE "$Ap/roles" -Session $owner
    Check "ENV-02" "BackOfficeIdentity 405 has a JSON body" ($r.status -eq 405 -and $r.text) "body='$($r.text)'" "low"
    $r = Send POST "$Ap/roles" -Session $owner -RawBody "not json"
    Check "ENV-03" "malformed JSON -> 400 in the same envelope as other errors (isSuccess/error)" ($r.status -eq 400 -and $r.json.PSObject.Properties.Name -contains "isSuccess") (Brief $r) "low"
    Check "ENV-04" "malformed JSON answer does not leak parser internals" ($r.text -notmatch 'Unexpected character|Path ''|line \d+, position') (Brief $r) "info"
    $r = Send POST "$Ap/roles" -Session $owner -RawBody "<a/>" -ContentType "application/xml"
    Check "ENV-05" "unsupported content type -> 415" ($r.status -eq 415) (Brief $r)
    $r = Send POST "$Ap/roles" -Session $owner -Body @{ kind = 0; persianTitle = "" }
    Check "ENV-06" "validation error -> 400 with field errors" ($r.status -eq 400) (Brief $r)
    $r = Send GET "$Ap/roles/$NoSuchId" -Session $owner
    Check "ENV-07" "not found -> 404 Result envelope with code" ($r.status -eq 404 -and (ErrCode $r)) (Brief $r)
    $r = Send POST "$Ap/access-reviews" -Session $owner -Body @{ title = "overflow"; durationDays = 2147483647 }
    Check "ENV-08" "absurd durationDays -> 4xx, not 500" ($r.status -lt 500) (Brief $r) "medium"
    $r = Send POST "$Ap/access-reviews" -Session $owner -Body @{ title = "neg"; durationDays = -3 }
    Check "ENV-09" "negative durationDays refused, not 500" ((-not $r.json.isSuccess) -and $r.status -lt 500) (Brief $r)
    if ($r.json.isSuccess) { [void](Send POST "$Ap/access-reviews/$($r.json.data.id)/close" -Session $owner) }
    $r = Send GET "$Fc/nope" -Session $users.global.session
    Check "ENV-10" "FC 404 is problem+json" ($r.status -eq 404 -and (Header $r "Content-Type") -match "problem") (Brief $r)
    $r = Send GET "/gateway/nope/x"
    Check "ENV-11" "Kong 404 for an unknown service has a JSON message" ($r.status -eq 404) (Brief $r)
}

# ═════════════════════════════════════════════════════════════════════════════
if ((Want "access-review") -and $Destructive) {
    Set-QaArea "access reviews (destructive)"
    $r = Send POST "$Ap/access-reviews" -Session $owner -Body @{ title = "QA review $run"; durationDays = 7 }
    Check "ARV-01" "open review snapshots every membership" ((Ok $r) -and @($r.json.data.items).Count -ge 5) (Brief $r)
    $rv = $r.json.data
    $ownerId = (Send GET "$Ap/panel-access/me" -Session $owner).json.data.userId
    $ownItem = @($rv.items | Where-Object { $_.panelUserId -eq $ownerId })[0]
    $r = Send POST "$Ap/access-reviews/$($rv.id)/confirm" -Session $owner -Body @{ panelUserId = $ownItem.panelUserId; roleId = $ownItem.roleId }
    Check "ARV-02" "reviewer cannot confirm their own membership" (-not $r.json.isSuccess) (Brief $r)
    $gi = @($rv.items | Where-Object { $_.panelUserId -eq $users.global.id })[0]
    $r = Send POST "$Ap/access-reviews/$($rv.id)/confirm" -Session $owner -Body @{ panelUserId = $gi.panelUserId; roleId = $gi.roleId }
    Check "ARV-03" "confirm another user's membership" (Ok $r) (Brief $r)
    $bi = @($rv.items | Where-Object { $_.panelUserId -eq $users.branch.id })[0]
    $r = Send POST "$Ap/access-reviews/$($rv.id)/revoke" -Session $owner -Body @{ panelUserId = $bi.panelUserId; roleId = $bi.roleId }
    Check "ARV-04" "revoke a membership" (Ok $r) (Brief $r)
    $r = Send POST "$Ap/access-reviews/$($rv.id)/confirm" -Session $owner -Body @{ panelUserId = "$NoSuchId"; roleId = "$NoSuchId" }
    Check "ARV-05" "decision on an item not in the review refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/access-reviews/$($rv.id)/close" -Session $owner
    Check "ARV-06" "close" (Ok $r) (Brief $r)
    $me = Send GET "$Ap/panel-access/me" -Session $users.branch.session
    Check "ARV-07" "revoked member loses access at close" ($me.status -eq 401) "me=$($me.status)"
    $me = Send GET "$Ap/panel-access/me" -Session $owner
    Check "ARV-08" "closing a review does not lock out the reviewer who could not confirm themselves" ($me.status -eq 200) "owner me=$($me.status)" "high"
    $r = Send POST "$Ap/access-reviews/$($rv.id)/confirm" -Session $owner -Body @{ panelUserId = $gi.panelUserId; roleId = $gi.roleId }
    Check "ARV-09" "decisions after close refused" (-not $r.json.isSuccess) (Brief $r)
    $r = Send POST "$Ap/access-reviews/$($rv.id)/close" -Session $owner
    Check "ARV-10" "close twice refused, not 500" ((-not $r.json.isSuccess) -and $r.status -lt 500) (Brief $r)
}

# ═════════════════════════════════════════════════════════════════════════════
if (Want "ratelimit") {
    Set-QaArea "rate limits (Kong + services)"
    # Kong backoffice-identity-write: 60/min per IP
    $wait = 61 - [DateTime]::UtcNow.Second; Start-Sleep -Seconds $wait
    $hit = 0; $first = 0
    for ($i = 1; $i -le 70; $i++) {
        $r = Send POST "$Ap/authentication/logout" -NoPace
        if ($r.status -eq 429) { $hit = $i; break }
    }
    Check "RL-01" "BackOfficeIdentity writes limited to ~60/min per IP" ($hit -gt 0 -and $hit -le 62) "429 at call $hit"
    if ($hit) { Check "RL-02" "Kong 429 has a JSON body and security headers" ($r.text -and (Header $r "X-Frame-Options") -eq "DENY") (Brief $r) "low" }
    $spoof = Send POST "$Ap/authentication/logout" -NoPace -Headers @{ "X-Forwarded-For" = "10.9.9.9"; "X-Real-IP" = "10.9.9.9" }
    Check "RL-03" "X-Forwarded-For / X-Real-IP spoofing does not reset the limit" ($spoof.status -eq 429) (Brief $spoof) "high"
    $r = Send GET "$Ap/panel-access/me" -Session $owner -NoPace
    Check "RL-04" "reads still allowed while writes are limited" ($r.status -eq 200) (Brief $r)
    # FC download: Kong 30/min per IP and service 30/min per user
    $wait = 61 - [DateTime]::UtcNow.Second; Start-Sleep -Seconds $wait
    $hit = 0
    for ($i = 1; $i -le 40; $i++) {
        $r = Send GET "$Fc/c-1/file" -Session $users.global.session -NoPace
        if ($r.status -eq 429) { $hit = $i; break }
    }
    Check "RL-05" "contract downloads limited to ~30/min" ($hit -gt 0 -and $hit -le 32) "429 at call $hit $(Brief $r)"
    $r2 = Send GET "$Fc/C-1/FILE" -Session $users.global.session -NoPace
    Check "RL-06" "download limit also counts other-case paths" ($r2.status -in @(429, 404)) (Brief $r2) "medium"
    # login steps 60/min (also covered by Test-KongGateway.ps1)
    $wait = 61 - [DateTime]::UtcNow.Second; Start-Sleep -Seconds $wait
    $hit = 0
    for ($i = 1; $i -le 70; $i++) { $r = Send GET "$Ap/authentication/captcha" -NoPace; if ($r.status -eq 429) { $hit = $i; break } }
    Check "RL-07" "login steps limited to ~60/min per IP" ($hit -gt 0 -and $hit -le 62) "429 at call $hit"
}

# ═════════════════════════════════════════════════════════════════════════════
# Only when BackOfficeIdentity runs with a short Login:IdleTimeoutMinutes (give the same value in -IdleMinutes).
if ((Want "idle") -and $IdleMinutes -gt 0) {
    Set-QaArea "idle timeout seen from the other services"
    $s = Login-Panel $users.global.userName $Strong $null "QA-idle/1.0"
    $codes = @()
    $until = (Get-Date).AddMinutes($IdleMinutes * 2)
    while ((Get-Date) -lt $until) { $codes += (Send GET "$Fc/facility-types" -Session $s).status; Start-Sleep -Seconds 20 }
    Check "IDL-01" "work only in FacilityContracts keeps the BackOfficeIdentity session alive (all 200 for 2x idle)" (-not @($codes | Where-Object { $_ -ne 200 }).Count) ($codes -join ",") "medium"
    Start-Sleep -Seconds ($IdleMinutes * 60 + 15)
    $fcR = Send GET "$Fc/facility-types" -Session $s; $rsR = Send GET "$Rs/me" -Session $s
    Check "IDL-02" "after the idle time FC and RS answer 401 (not from their cache)" ($fcR.status -eq 401 -and $rsR.status -eq 401) "fc=$($fcR.status) rs=$($rsR.status)" "high"
    $r = Send GET "$Ap/panel-access/me" -Session $s
    Check "IDL-03" "BackOfficeIdentity agrees: 401" ($r.status -eq 401) (Brief $r)
}

[void](Save-QaResults $OutFile)
$failed = @($script:QaResults | Where-Object { $_.pass -eq $false }).Count
exit $failed
