# پنل مدیریت — Identity + Facility

## مدل دسترسی پنل (اول این را بخوانید)
سند کامل با نقشهٔ کسب‌وکار (هر تصمیم از کدام بخش سند)، ارتباط Identity و Facility و خروجی تست‌ها:
**[`identityservice/docs/Panel-Access-Model.pdf`](identityservice/docs/Panel-Access-Model.pdf)** ([HTML](identityservice/docs/Panel-Access-Model.html))

| | آدرس محلی |
|---|---|
| Swagger Identity (Admin.Api) | http://localhost:5005/swagger |
| Swagger Facility | http://localhost:55454/swagger |
| دسترسی کاربر جاری (برای تب‌های فرانت) | `GET http://localhost:5005/Panel/Profile` |
| Facility ← Identity | `POST http://localhost:5005/Internal/Authorization/Resolve` (هدر `X-Api-Key`) |

- **بدون جدول جدید**؛ ۵ ستون: `PanelUser.UserCode/BranchCode/BranchName/CompanyId` و `Role.AllowedScopeType`.
  کلید مجوز در `PanelMenu.ActionName`، ماتریس در `RolePanelMenu`، نقش کاربر در `PanelUserRole`.
- چک دسترسی: `[RequirePermission("key")]` از `OmidBank.Common.Authorization` (مشترک Identity و Facility؛ راهنما: `docs/OmidBank.Common-Authorization.md`).
- تعریف و ویرایش کاربر پنل (`admin.users.write`، API نسخهٔ ۲ با هدر `x-api-version: 2`):
  `POST UserManagement/PanelUsers` (نام کاربری، رمز، نام کامل، کد کاربر، شعبه، `roleIds`، `companyId` برای نقش شرکت)،
  `PUT PanelUsers/{id}` (مشخصات)، `PUT PanelUsers/{id}/Roles`، `POST PanelUsers/{id}/ResetPassword`، `POST PanelUsers/{id}/RevokeSessions`.
  سه مورد آخر و تغییر مشخصات، کاربر را خارج می‌کنند (معیار دسترسی ۶). بدون موبایل، Person با شناسهٔ یکتای `P` + ۱۰ رقم ساخته می‌شود
  و بدون ایمیل `<نام‌کاربری>@panel.local` (ستون‌های یکتا؛ قبلاً کاربر دوم خطا می‌داد).
- `InternalApi:Key` در `Admin.Api/appsettings.json` خالی است (Resolve بسته)؛ مقدار فقط از متغیر محیطی `InternalApi__Key` یا مخزن secret.
- اجرا روی دیتابیس توسعهٔ Identity به ترتیب:
  `Database/01_panel_access.sql` (ستون‌ها) ← `02_panel_access_seed.sql` (کاتالوگ، ۵ نقش، ماتریس) ← `02b_panel_access_test_users.sql` (کاربران `*.test`، فقط توسعه/تست؛ نه روی دیتابیس بانک) ← `03_panel_access_tests.sql` (۳۱ تست PASS/FAIL، به 02b نیاز دارد).
  برگرداندن همه: `99_panel_access_rollback.sql` (02b، 02 و 01؛ دادهٔ قبلی Base می‌ماند).
- تست سرتاسری (ورود ← توکن ← Facility): در `appsettings.Development.json` مقدار `"Captcha": { "DevBypass": "<یک مقدار>" }` و `"InternalApi": { "Key": "<کلید>" }` را بگذارید، بعد:
  `pwsh ./scripts/Test-PanelAccess.ps1 -Password <رمز کاربر الگو> -CaptchaBypass <همان مقدار>`

```
identityservice/   IdentityService.sln  — نسخهٔ خام (شاخهٔ identityservice-base) + مدل دسترسی پنل بالا
facilitymanagement/   FacilityManagement.sln  — پنل تسهیلات (شرکت، پرسنل، وام، تأییدها، داشبورد)
frontend/          React — به هر دو سرویس وصل می‌شود
```
هر Solution جداگانه بیلد و اجرا می‌شود. راهنمای هر کدام در README همان پوشه است.

## اجرای کامل روی سیستم خودتان
> ⚠ `Run-Local.ps1` هنوز برای نسخهٔ قبلی Identity نوشته شده؛ برای مدل جدید از بخش «مدل دسترسی پنل» بالا استفاده کنید.

`Run-Local.ps1` در ریشهٔ ریپو: clone/به‌روزرسانی شاخهٔ v2، ساخت دیتابیس تست Facility، درج دادهٔ تست (و کاربران `test.*` در Identity)،
اجرای همهٔ تست‌ها، بالا آوردن Admin.Api و Facility و فرانت، و تست دود. خلاصه در `local-run\summary.txt`.
```powershell
powershell -ExecutionPolicy Bypass -File .\Run-Local.ps1 -IdentityDb "<دیتابیس توسعهٔ Identity>"
```

### بدون OmidBank و بدون appsettings واقعی Identity (Docker)
```powershell
.\local-run\stop.ps1          # اگر اجرای قبلی باز است
git pull
powershell -ExecutionPolicy Bypass -File .\Run-Local.ps1 -DockerSql -SkipTests -DevIdentity
```
- SQL Server 2022 در Docker (`sa` / `Dev@Pass2026`، پورت 1433) + دیتابیس Facility و دادهٔ تست.
- Identity توسعه (`identityservice\tools\PanelBuildCheck\Admin.Api`) روی 5005 با دیتابیس جدای `IdentityPanel_Dev`؛
  در اولین اجرا جدول‌های پنل Base را می‌سازد، اسکریپت‌های 01b..05 را اجرا می‌کند و ۷ کاربر را می‌سازد.
- Facility روی 55454 و فرانت روی http://localhost:5173 (به هر دو وصل).
- تست سرتاسری: ورود با `manager` ← Facility فقط شرکت آلفا را برمی‌گرداند.

| کاربر (رمز = نام کاربری) | نقش |
|---|---|
| `admin` | ادمین |
| `digital` | شعبهٔ دیجیتال |
| `branch`، `branch2` | کاربر شعبه (150002، 150003) |
| `manager` | مدیر شرکت آلفا |
| `hr.alfa` | منابع انسانی آلفا |
| `manager3` | مدیر شرکت گاما |

و دادهٔ تست بیشتر (`08b` و `03`؛ رمز هم همان نام کاربری):

| کاربر | نقش |
|---|---|
| `branch3` | کاربر شعبهٔ تجریش (150004) + گروه «تیم اعتبارات شعب» |
| `branch.bazar2` | کاربر شعبهٔ بازار + همان گروه؛ «لغو قرارداد» از او گرفته شده |
| `manager.delta`، `hr.delta` | مدیر و منابع انسانی شرکت دلتا؛ «ثبت وام» از `hr.delta` گرفته شده |
| `manager.zeta`، `hr.zeta` | مدیر و منابع انسانی شرکت زتا؛ `manager.zeta` «مشاهدهٔ شرکت‌ها» را جدا دارد |
| `secretary.alfa` | منشی شرکت آلفا (نقش تازه: منابع انسانی بدون حذف پرسنل و ثبت وام، با داشبورد) |
| `hr.gamma` | منابع انسانی گاما |
| `digital2` | شعبهٔ دیجیتال دوم + گروه «گزارش ستاد» |
| `auditor` | ناظر ستاد (فقط مشاهده، سراسری) |
| `branch.old` | غیرفعال (ورود ممکن نیست) |

اگر Admin.Api بالا نیامد: `Get-Content local-run\admin-api.log -Tail 30`

## Deployment

SQL scripts are in `identityservice/Database/`. Run them in this order on the Base Identity DB:

1. `01_panel_access.sql` (schema: new columns only, no new tables).
2. `02_panel_access_seed.sql` (menus, keys in `PanelMenu.ActionName`, `RolePanelMenu` matrix).
   `02b_panel_access_test_users.sql` runs **only on test**, never in production.
3. `03_panel_access_tests.sql` must report **all PASS**; stop if any check fails.

Note: once `feature/d1-d4-sql-scope-test-deploy` is merged, the D4 file `deploy_panel_access.sql`
may replace steps 1 + 2.

Then deploy the services:

4. Identity Admin.Api: set `InternalApi:Key` (from the secret store, not in git) and leave
   `Captcha:DevBypass` **empty** in production.
5. FacilityManagement: same `InternalApi:Key` value as Admin.Api.
6. Smoke: `Panel/Profile` returns the signed-in user's menus; `Resolve` with a wrong
   `InternalApi:Key` returns **401**.

Rollback: run `99_panel_access_rollback.sql`, then redeploy the previous service builds.
