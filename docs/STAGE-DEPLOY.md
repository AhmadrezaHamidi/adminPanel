# استقرار روی Stage — دسترسی پنل (Identity) و FacilityManagement

ترتیب کامل، از دیتابیس تا تنظیمات. همهٔ اسکریپت‌ها **چندباره‌اجراشدنی** هستند (اجرای دوباره همان نتیجه را می‌دهد).
همه را با `sqlcmd ... -b -I -f 65001` اجرا کنید: `-b` روی اولین خطا متوقف می‌شود، `-I` برای ایندکس‌های فیلتردار لازم است
و `-f 65001` برای متن فارسی.

```
sqlcmd -S <server> -d <db> -E -b -I -f 65001 -i <file.sql> -o <file>.log
```
(به‌جای `-E` برای ورود SQL: `-U <login> -P <password>`)

## ۰. پیش از شروع
- از هر دو دیتابیس بکاپ بگیرید (`BACKUP DATABASE ... WITH COPY_ONLY`).
- SQL Server 2017 یا بالاتر (برای ویو و تست‌ها؛ خود استقرار 2016+).

## ۱. دیتابیس Identity (مثلاً `OmidBank_Identity_test`) — پوشهٔ `identityservice/Database`

| # | فایل | لازم؟ | کار |
|---|---|---|---|
| 1 | `deploy_panel_access.sql` | **بله** | ستون‌ها (01) + کلیدها، ۵ نقش و ماتریس (02) + ایندکس‌ها (04) در **یک تراکنش**، با پیش‌بررسی و پس‌بررسی. آخر لاگ باید `RESULT = SUCCESS` باشد. کلیدهای حذف‌شده (`facility.personnel.approve`، `facility.digital-approval.decide`) را هم پاک می‌کند. |
| 2 | `05_vw_PanelUserAccess.sql` | پیشنهادی | ویو `dbo.vw_PanelUserAccess` برای بررسی دسترسی هر کاربر (بدون PasswordHash). |
| 3 | `06_assign_panel_users.sql` | **بله** | نقش و شعبه/شرکت کاربران واقعی Stage. جدول `@Assign` را پر کنید، اول با `@Apply = 0` (پیش‌نمایش) بعد `@Apply = 1`. |
| 4 | `02b_panel_access_test_users.sql` | اختیاری (فقط تست/Stage) | ۱۰ کاربر `*.test` برای سناریوهای پذیرش. `@AlfaCompanyId` و `@GammaCompanyId` را با خروجی مرحلهٔ ۲-۲ یکی کنید. |
| 5 | `02c_panel_access_more_test_users.sql` | اختیاری (فقط تست/Stage) | ۹ کاربر برای شرکت‌های دلتا تا کاپا (`@GammaCompanyId`، `@DeltaCompanyId`، `@ZetaCompanyId`). |
| 6 | `03_panel_access_tests.sql` | پیشنهادی | بررسی خودکار: ردیف آخر `Total / Passed / Failed`؛ `Failed` باید ۰ باشد. با `-W -s "|"` اجرا کنید. |

بعد از اجرا:
```sql
SELECT UserName, Roles, EffectiveScope, KeyCount, AccessStatus
FROM dbo.vw_PanelUserAccess ORDER BY PanelUserId;
```
هر کاربری که باید وارد پنل شود `✅ OK` داشته باشد. `⛔ ...` یعنی 401 (غیرفعال، بدون نقش، نقش شعبه بدون BranchCode، نقش شرکت بدون CompanyId).
`⚠ هیچ تبی نمی‌بیند` یعنی نقشی دارد که هیچ کلیدی ندارد (مثل نقش‌های قدیمی SuperAdmin/Operator) — با 06 یکی از ۵ نقش را بدهید.

بازگشت: `99_panel_access_rollback.sql` (راهنما در `DEPLOY.md`).

## ۲. دیتابیس Facility — پوشهٔ `facilitymanagement/Database`

| # | فایل | لازم؟ | کار |
|---|---|---|---|
| 1 | `facility_panel_migrations.sql` | **بله** | همهٔ Migrationها: جداول، طرح نگین میثاق، طرح‌ها، دلایل، توضیح ستون‌ها، و **`ReasonsPerScheme`** (ستون `Reasons.SchemeId`). |
| 2 | `02_test_data.sql` | اختیاری (فقط تست/Stage) | ۳ شرکت (آلفا، بتا، گاما)، ۱۴ پرسنل، ۸ درخواست. **شناسهٔ شرکت‌ها را در خروجی آخر چاپ می‌کند** ← در 02b بگذارید. |
| 3 | `03_more_test_data.sql` | اختیاری (فقط تست/Stage) | ۷ شرکت دیگر در ۴ شعبه، ۴۴ پرسنل، ۳۳ درخواست. شناسهٔ دلتا و زتا ← در 02c. |
| — | `04_reasons_per_scheme.sql` | **نه** | جایش را Migration ِ `ReasonsPerScheme` گرفته. |
| — | `05_remove_approval_cycles.sql` | فقط دیتابیس قدیمی | اگر Stage دادهٔ قبل از ۲۰۲۶-۱۰-۲۱ دارد (پرسنل «در انتظار تأیید» یا درخواست «در انتظار شعبهٔ دیجیتال»). روی دیتابیس تازه لازم نیست. |

> اگر Stage قبلاً `04_reasons_per_scheme.sql` را اجرا کرده، `facility_panel_migrations.sql` خطا نمی‌دهد:
> Migration جدید شرطی است و فقط نام ایندکس یکتا را با EF یکی می‌کند.

## ۳. تنظیمات برنامه‌ها

### Identity — `Admin.Api`
| کلید | مقدار |
|---|---|
| `InternalApi:Key` (متغیر محیطی `InternalApi__Key`) | یک کلید تصادفی طولانی؛ **همان مقدار در Facility** |

### Facility — `facilitymanagement/Admin.Api` (پنل)
| کلید | مقدار |
|---|---|
| `ConnectionStrings:FacilityConnection` | اتصال دیتابیس Facility |
| `Identity:BaseUrl` | آدرس Admin.Api ِ Identity که Facility به آن دسترسی دارد (مثلاً `http://identity-admin:5005`) |
| `Identity:ApiVersion` | `2` (کنترلر `Internal/Authorization` در Identity با `[ApiVersion("2")]`) |
| `Identity:TimeoutSeconds` | `5` تا `10` |
| `InternalApi:Key` | همان کلید Identity |
| `FacilityPanel:TokenCookieName` | فقط اگر کوکی ورود Identity اسمی غیر از `token` دارد |
| `FacilityPanel:Minio:*` | `Endpoint`، `AccessKey`، `SecretKey`، `Bucket`، `UseSsl` (و `PublicEndpoint` اگر مرورگر Minio را با آدرس دیگری می‌بیند) |
| `Cors:Origins` | آدرس فرانت Stage |
| `FacilityPanel:BypassPermissions` | **`false`** (یا اصلاً نگذارید). روی Stage روشن نکنید: فقط Production آن را نادیده می‌گیرد. |
| `FacilityPanel:ApplyMigrationsOnStartup` | `false` (Migrationها با اسکریپت مرحلهٔ ۲ اجرا شده‌اند) |

### Facility — `src/FacilityManagement.Api` (داخلی، فقط شبکهٔ داخلی)
`ConnectionStrings:FacilityConnection` و همان `InternalApi:Key`.

## ۴. بررسی بعد از استقرار
1. ویو Identity: همه `✅ OK` (مرحلهٔ ۱).
2. `POST {Identity}/Internal/Authorization/Resolve` با هدرهای `X-Api-Key` و `x-api-version: 2` و بدنهٔ `{"token":"<کوکی token>"}` ← `200` و `isSuccess: true`.
3. Facility: `GET {Facility}/Companies` با همان توکن در `Authorization: Bearer` ← `200`؛ بدون توکن ← `401`؛
   کاربری بدون `facility.companies.view` (مثلاً `hr.test`) ← `403`.
4. لاگ Facility: پیام `Identity rejected the internal API key` یعنی کلید دو طرف یکی نیست؛
   `Identity Resolve failed with 500` همراه `LogRequestId` یعنی خطا در خود Identity (همان شناسه را در لاگ Identity بگردید).
