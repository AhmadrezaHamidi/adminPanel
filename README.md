# AdminPanel — پنل تسهیلات سازمانی (Admin + Facility)

پنل طرح «نگین میثاق» در دو سرویس:
- **Admin.Api + IdentityService** (کامل): ورود، منو، کاربران پنل، نقش‌ها، مجوزهای دامنه‌دار (سراسری / شعبه / شرکت)،
  استثنای مجوز به‌ازای کاربر، ابطال فوری نشست بعد از تغییر دسترسی، لاگ امنیتی، Endpoint داخلی احراز مجوز برای Facility.
- **FacilityService.Api + FacilityService.*** (کامل، با Entity پیشنهادی): Command/Query/DTO و کنترلرهای ۸ تب دیگر با چک مجوز از Identity،
  Entityها و قواعد طرح (`FacilityService.Domain`)، Handler همهٔ ۵۴ Endpoint (`Application/Handler/<Context>/Commands|Queries/<Name>`)،
  DbContext و EF Migration با اسکریپت SQL Server (`FacilityService.Infrastructure`، `Database/Facility`).
  ⚠ Entityها پیشنهاد من‌اند (Entity واقعی Facility را ندیده‌ام)؛ قواعد همان نمونهٔ پنل و بک‌اند شبیه‌سازی‌شدهٔ فرانت است.

- **frontend/** (React + TypeScript): همهٔ ۹ تب نمونهٔ پنل، با بک‌اند شبیه‌سازی‌شده یا اتصال به سرویس‌ها — [`frontend/README.md`](frontend/README.md)

**فهرست همهٔ Endpointها، Commandها و Queryها: [`Docs/API-Catalog.md`](Docs/API-Catalog.md)**
**همهٔ جدول‌های دیتابیس (دلیل ایجاد، فیلدها، آدرس سولوشن): [`Docs/Database-Tables.md`](Docs/Database-Tables.md)**
**داستان‌های کاربری ← تست‌ها: [`Docs/UserStory-Tests.md`](Docs/UserStory-Tests.md)**
**Entityها، فیلدها و رابطه‌های Facility (نمودار ER): [`facilityservice/docs/Facility-ER.md`](facilityservice/docs/Facility-ER.md)** — نسخهٔ HTML: `facilityservice/docs/Facility-ER.html`

```bash
dotnet test identityservice/IdentityService.sln   # میکروسرویس Identity: 112 تست (Domain 37، Application 75)
dotnet test facilityservice/FacilityService.sln   # میکروسرویس Facility: 55 تست (Handlerها روی SQLite، جریان HTTP، هم‌خوانی Migration؛ Minio بدون سرور Skip)
cd frontend && npm install && npm run dev   # پنل React روی http://localhost:5173 (بک‌اند شبیه‌سازی‌شده)
npm test                                    # 65 تست داستان کاربری + npm run e2e (Playwright روی مرورگر)
dotnet test e2e/AdminPanel.E2E                  # ۲۱ سناریوی End-to-End به تفکیک Actor (سرویس‌ها باید بالا باشند، وگرنه Skip)
python3 tools/e2e/api_tester.py --direct        # تستر API: ۷ کاربر، ماتریس مجوزها، جریان‌های نوشتنی با diff دیتابیس؛ گزارش tools/e2e/out/E2E-Report.md
python3 tools/generate-api-catalog.py --write   # به‌روزرسانی جدول‌های Docs/API-Catalog.md از روی کنترلرها
python3 tools/build-db-doc.py                   # Docs/Database-Tables.md (Facility از مدل EF، Identity از دیتابیس زندهٔ IdentityDev؛ نیاز به sqlcmd)
python3 tools/build-pdfs.py                     # همهٔ *.md ← pdf/ (راست‌به‌چپ؛ در Flowها آدرس کامل Routeها + ترتیب فراخوانی؛ نیاز: pip install markdown و Edge/Chrome)
python3 tools/build-api-guide.py                # صفحهٔ /guide هر دو API (Flowها + ترتیب کار + فهرست Endpointها) از Docs/*-Flows.md و کنترلرها
dotnet run --project facilityservice/tools/FacilityErDoc   # به‌روزرسانی facilityservice/docs/Facility-ER.md و .html از روی مدل EF
```

## ساختار

دو میکروسرویس جدا در یک ریپو، هر کدام با پوشه و سولوشن خودش و بدون ProjectReference به دیگری (ارتباط فقط HTTP داخلی) — جزئیات: [`Docs/Architecture.md`](Docs/Architecture.md)

```
├── facilityservice/                   ← میکروسرویس Facility (شرکت، پرسنل، وام، تأییدها، داشبورد): FacilityService.sln
│   ├── src/FacilityService.Domain/        ← Entity/<Context>، Enums، Rules (CreditRules)، Helpers (Jalali، PersianText، NationalCode)، Exceptions
│   ├── src/FacilityService.Contracts/     ← <Context>/ReadModels و CommandResponses (DTO)، Common، Persistence (IFacilityPanelDbContext، IFacilityFileStorage)
│   ├── src/FacilityService.Application/   ← Handler/<Context>/Commands|Queries/<Name>/ (Command + Handler)، Handler/<Context>/Shared، Authorization/
│   ├── src/FacilityService.Infrastructure/← DBContext/، Configuration/<Context>/، Migrations/، Services/Storage، Seed/
│   ├── src/FacilityService.IoC/           ← DependencyContainer.AddFacilityPanelServices
│   ├── src/FacilityService.Api/           ← Attributes/، Authorization/ (کلاینت Identity)، Base/، Controllers/V2/<Context>/، Swagger/، Program.Facility.cs
│   ├── test/FacilityService.Tests/        ← xUnit: Handlerها روی SQLite، جریان HTTP، هم‌خوانی Migration، سند ER
│   ├── tools/FacilityErDoc/               ← سند Entityها از مدل EF
│   ├── Database/facility_panel_migrations.sql ← اسکریپت idempotent همهٔ Migrationهای Facility
│   └── docs/                              ← Facility-ER.md / .html، Facility-Flows.md
├── identityservice/                   ← میکروسرویس Identity (کاربر، نقش، مجوز، ورود): IdentityService.sln
│   ├── Admin.Api/                     ← Attributes/، Controllers/، Swagger/، Program.AdminPanel.cs
│   ├── src/IdentityService.{Domain,Application,Infrastructure}/  ← Authorization/، Entity/، Handler/Admin/...، Configurations/، Repositories/
│   ├── test/                          ← xUnit تست‌های Identity (IdentityService.Domain.Tests و Application.Tests)
│   ├── Database/                      ← Identity به ترتیب: 02 → 03 → 04 → 05 → 06 (01 فقط در صورت نیاز، 07 اختیاری)
│   └── Stubs/                         ← ⚠ فقط برای کامپایل این ریپو (با پوشه‌های _stubs/ به پروژهٔ اصلی کپی نشوند)
├── Docs/                              ← فهرست کامل در بخش «سندها» پایین
├── frontend/                          ← پنل React (راهنما: frontend/README.md و DESIGN.md)
├── e2e/                               ← AdminPanel.E2E: سناریوهای End-to-End به تفکیک Actor روی سرویس‌های واقعی محلی (e2e/README.md)
├── pdf/                               ← PDF همهٔ سندها (ساختهٔ tools/build-pdfs.py؛ همان ساختار پوشهٔ md ها)
├── tools/                             ← generate-api-catalog.py، build-api-guide.py، build-db-doc.py، build-pdfs.py، fix-structure.ps1، e2e/api_tester.py
├── .claude/launch.json                ← تعریف اجرای identity-api، facility-api و frontend
└── IdentityMerge/                     ← پچ ادغام روی identityservice واقعی
```

## اجرای محلی

سه پروسه، هر کدام در ترمینال جدا (یا از `.claude/launch.json`):

| سرویس | آدرس | دستور |
|---|---|---|
| Identity (`Admin.Api`) | `http://localhost:5079` | `dotnet run --project identityservice/Admin.Api --urls http://localhost:5079` |
| Facility (`FacilityService.Api`) | `http://localhost:5089` | `dotnet run --project facilityservice/src/FacilityService.Api --urls http://localhost:5089` |
| فرانت (Vite) | `http://localhost:5173` | `cd frontend && npm run dev:real` |

- Identity به SQL Server Express محلی وصل است: `ConnectionStrings__Identity="Server=.\SQLEXPRESS;Database=IdentityDev;Integrated Security=True;TrustServerCertificate=True"`؛ اسکریپت‌های `identityservice/Database/02..07` باید روی `IdentityDev` اجرا شده باشند.
- Facility در `Development` با SQLite (`facility-panel.db`) بالا می‌آید و با `FacilityPanel__SeedSampleData=true` دادهٔ نمونه (۱۴ پرسنل، ۸ درخواست وام، ۹ لاگ تغییرات) می‌سازد. برای Seed تازه فایل `facility-panel.db` را پاک کن.
- فرانت، `/api/admin` را به 5079 و `/api/facility` را به 5089 پروکسی می‌کند (`frontend/vite.config.ts`؛ با `ADMIN_API_URL` و `FACILITY_API_URL` عوض می‌شود). `npm run dev` به‌جای آن بک‌اند شبیه‌سازی‌شده دارد و به سرویس‌ها نیاز ندارد.
- در Development صفحهٔ ورود بخش «ورود سریع (فقط توسعه)» دارد: هفت کاربر نمونه (فهرست در `DEV_USERS` فایل `frontend/src/pages/LoginPage.tsx`؛ کاربران توسعهٔ Identity در `identityservice/Admin.Api/_stubs/DevelopmentHost.cs`) که کپچای توسعه را خودکار پر می‌کند. مجوز هر نقش: `Docs/AdminPanel-Matrix-Mapping.md` و `identityservice/Database/07_optional_prototype_roles.sql`.
- هر سرویس صفحهٔ `/guide` دارد (Flowها، ترتیب فراخوانی، فهرست Endpointها) و Swagger در محیط غیر Production.

## سندها

| سند | محتوا |
|---|---|
| [`Docs/Architecture.md`](Docs/Architecture.md) | لایه‌ها، Bounded Contextها، جهت وابستگی، دلیل نبودن Repository در Facility |
| [`Docs/API-Catalog.md`](Docs/API-Catalog.md) | همهٔ Endpointها، Commandها و Queryهای دو سرویس (تولید خودکار با `generate-api-catalog.py`) |
| [`Docs/Database-Tables.md`](Docs/Database-Tables.md) | ۳۰ جدول، فیلدها، دلیل ایجاد، آدرس سولوشن |
| [`Docs/AdminPanel-Requirements-Spec.md`](Docs/AdminPanel-Requirements-Spec.md) | نیازمندی‌های پنل مدیریت کاربران |
| [`Docs/AdminPanel-Matrix-Mapping.md`](Docs/AdminPanel-Matrix-Mapping.md) | نگاشت ماتریس نقش/مجوز به کد و تصمیم‌های بیزنس (`Qn`) |
| [`Docs/AdminPanel-Endpoints.md`](Docs/AdminPanel-Endpoints.md)، [`Docs/AdminPanel-Flows.md`](Docs/AdminPanel-Flows.md) | Endpointها و Flowهای Admin با Route کامل |
| [`Docs/AdminPanel-Tasks.md`](Docs/AdminPanel-Tasks.md)، [`Docs/facility-admin-tasks-v2.md`](Docs/facility-admin-tasks-v2.md) | فهرست کارهای Admin و Facility |
| [`Docs/UserStory-Tests.md`](Docs/UserStory-Tests.md) | داستان کاربری ← تست |
| [`Docs/Panel-Assessment.md`](Docs/Panel-Assessment.md) | ارزیابی و امتیازدهی داستان‌ها |
| [`Docs/Story-Gap-Report.md`](Docs/Story-Gap-Report.md) | کمبودها و موارد خلاف تصمیم بیزنس بعد از مرور داستان‌ها |
| [`Docs/adminpanel-analysis.md`](Docs/adminpanel-analysis.md) | تحلیل اولیهٔ پنل |
| [`facilityservice/docs/`](facilityservice/docs/Facility-ER.md) | نمودار ER و Flowهای Facility |
| [`e2e/README.md`](e2e/README.md)، [`identityservice/test/README.md`](identityservice/test/README.md) | راهنمای تست‌های E2E و Identity |

### کپی به پروژهٔ اصلی (identityservice)

پروژهٔ واقعی identityservice دریافت و بیزینس پنل روی ساختار آن ادغام شد: پچ آمادهٔ اعمال در
[`IdentityMerge/`](IdentityMerge/README.md) (`patch -p1 < IdentityMerge/identityservice-business.patch`).
پوشه‌های `identityservice/src/IdentityService.*` و `identityservice/Admin.Api/` این ریپو همچنان نسخهٔ مستقل (با stub برای OmidBank.Common) برای اجرا و تست محلی‌اند.

### کپی به پروژهٔ Facility

- ساختار لایه‌ها مثل identityservice است ([`Docs/Architecture.md`](Docs/Architecture.md)): پروژه‌های `FacilityService.Domain`، `.Contracts`، `.Application`، `.Infrastructure`، `.IoC` را کپی کن؛
  `FacilityService.Infrastructure` (یا DbSetها را به DbContext فعلی اضافه کن و `FacilityPanelModel.Configure(modelBuilder)` را صدا بزن)
- `FacilityService.Api/Attributes`، `Authorization`، `Controllers`، `Swagger`، `FacilityPanelServiceRegistration.cs` ← پروژهٔ API
- به‌جز `_stubs/` و csprojها. Program (نمونه: `FacilityService.Api/Program.Facility.cs`):
  `AddFacilityPanelAuthorization(configuration)`، `AddFacilityPanelServices(configuration)` (از FacilityService.IoC)، `AddFacilitySwagger()`.
  پکیج‌ها: `Microsoft.EntityFrameworkCore.SqlServer` 8.x؛ اگر MediatR از قبل ثبت شده، فقط `FacilityExceptionBehavior<,>` را اضافه کن.
- دیتابیس با **EF Core Migration** (`facilityservice/src/FacilityService.Infrastructure/Migrations`): `InitialFacilityPanel` (۱۸ جدول در اسکیمای `panel`)
  و `SeedNeginMisaghScheme` (دادهٔ صفحهٔ اول نمونهٔ پنل: طرح نگین میثاق، ۳۰ طرح، دلایل). سه راه اعمال:
  1. خودکار هنگام شروع: `FacilityPanel:ApplyMigrationsOnStartup = true` (در Development همیشه)
  2. ابزار: `dotnet tool restore` و بعد
     `FACILITY_PANEL_CONNECTION="..." dotnet ef database update -p facilityservice/src/FacilityService.Infrastructure -s facilityservice/src/FacilityService.Infrastructure`
  3. اسکریپت DBA (idempotent، اجرای دوباره بی‌اثر): `facilityservice/Database/facility_panel_migrations.sql`
  Migration جدید بعد از تغییر مدل: `dotnet ef migrations add <Name> -p facilityservice/src/FacilityService.Infrastructure -s facilityservice/src/FacilityService.Infrastructure -o Migrations`
  و بعد `UPDATE_SQL=1 dotnet test --filter SqlScriptTests` (تست، مدلِ بدون Migration و اسکریپت کهنه را رد می‌کند).
- تنظیمات: `ConnectionStrings:FacilityPanel`، `Identity:BaseUrl`، `InternalApi:Key` (همان کلید در Admin.Api).
- فایل‌ها: با `FacilityPanel:Minio` (`Endpoint`، `AccessKey`، `SecretKey`، `Bucket`، `UseSsl`، `Region`) در Minio ذخیره می‌شوند
  (`MinioFacilityFileStorage`، کلید `facility-panel/yyyy/MM/...`)؛ بدون آن روی دیسک (`LocalFacilityFileStorage`، فقط توسعه).
- اجرای محلی بدون SQL Server: `ASPNETCORE_ENVIRONMENT=Development dotnet run --project facilityservice/src/FacilityService.Api --urls http://localhost:5089`
  (SQLite در `facility-panel.db`، جداول و دادهٔ اولیه خودکار؛ برای ورود، Admin.Api روی 5079 لازم است).
- `BulkUserImport/UploadExel` را بردار (بدون چک مجوز بود)؛ جایگزین `POST Companies/{companyId}/Personnel/Import`.

## ترتیب استقرار

1. `src/` را کپی کن و build بگیر.
2. `identityservice/Database/02` ← `03` ← `04` ← `05` ← `06` روی دیتابیس **توسعه** (`07` فقط اگر ۷ نقش نمونهٔ پنل لازم است).
   - قبل از ۰۵، آدرس واقعی منوها (`PanelMenu.Url`) را در `@menuMap` بگذار.
   - تناقض‌های سند در ۰۵ با `⚠ Qn` علامت خورده‌اند (توضیح: `Docs/AdminPanel-Matrix-Mapping.md` بخش ۵).
3. `identityservice/Admin.Api/` را کپی کن (بعد از ۰۴، وگرنه همه 403 می‌گیرند).
4. پکیج‌ها در `Admin.Api.csproj`:
   ```xml
   <PackageReference Include="Swashbuckle.AspNetCore" Version="6.6.2" />
   <PackageReference Include="Swashbuckle.AspNetCore.Annotations" Version="6.6.2" />
   <PropertyGroup><GenerateDocumentationFile>true</GenerateDocumentationFile><NoWarn>$(NoWarn);1591</NoWarn></PropertyGroup>
   <ItemGroup><EmbeddedResource Include="Swagger/guide.html" /></ItemGroup>   <!-- راهنمای /guide؛ ساخت: python3 tools/build-api-guide.py -->
   ```
5. `Program.cs` (نمونه: `identityservice/Admin.Api/Program.AdminPanel.cs`):
   ```csharp
   builder.Services.AddAdminPanelUserManagement(builder.Configuration);
   builder.Services.AddAdminSwagger();
   if (!app.Environment.IsProduction()) app.UseAdminSwagger();
   ```
   `appsettings`: `Facility:BaseUrl` (Lookup شرکت‌ها) و `InternalApi:Key` (Endpoint داخلی برای Facility).
6. Handlerهای قدیمی هم‌نام (`MainMenuQuery`، `SearchAccessesQuery`، `CreateRoleCommand` قدیمی، …) را حذف کن.

## تغییرات لازم در فرانت

- `Logout` حالا POST است؛ `MainMenu` نشست معتبر می‌خواهد و خروجی‌اش درخت منو با `requiredPermission` است.
- `PUT PanelUsers/{id}/Active`: `isActive` در بدنه.
- `POST Accesses` حذف شد.
- توکن فقط در کوکی HttpOnly (`credentials: 'include'`).
- هر 401 ← صفحهٔ ورود (بعد از تغییر دسترسی، نشست قبلی باطل است).
- دکمه‌ها با کلیدهای `GET Authentication/Me` نمایش/مخفی شوند.
- فرم‌های ویرایش `rowVersion` دریافتی را برگردانند.

## ⚠ تطبیق با کد اصلی

| مورد | فایل |
|---|---|
| مقادیر `EResponseStatusCode` (DoneSuccessfully، InvalidPassword، BadRequest، ItemIsNotFound) | `Common/UserManagementResult.cs`، `LoginHandler.cs` |
| `ECacheTime.OneHour/OneDay` | `Authorization/PermissionProvider.cs` |
| نام متد هش `Cryptography.Hash` | `Common/PasswordHasher.cs` |
| امضای `IJwtService.ValidateToken` و `CookieKey.Token` | `Attributes/PermissionAuthorizationFilter.cs` |
| `RequestInfo` در `BaseQuery` باید `[JsonIgnore]` باشد | OmidBank.Common |
| هدر کلید API برای Facility (`X-Api-Key`) | `AdminPanelServiceRegistration.cs` |
| D3: Person حداقلی برای کاربر پنل | `Common/Directories.cs` |
| D6: منبع فهرست شعب (فعلاً خالی) | `Infrastructure/Repositories/Directories.cs` |

## هنوز انجام نشده

- **Entityهای واقعی Facility**: Entityهای این ریپو پیشنهادی‌اند. اگر Facility جدول شرکت/پرسنل/وام دارد، Handlerها فقط به
  `IFacilityPanelDbContext` وابسته‌اند؛ نگاشت EF (`FacilityPanelModel`) را به جداول موجود تطبیق بده.
- فرمول اعتبار (`CreditRules`) همان نمونهٔ پنل است و در سند صریح نیامده (⚠ Q)؛ همین‌طور فهرست عملیات قابل بازگردانی (Q16).
- EF Core 8 فیلتر `Contains` روی فهرست را با `OPENJSON` می‌سازد (SQL Server 2016 به بعد)؛ روی نسخهٔ قدیمی‌تر در `UseSqlServer` مقدار `UseCompatibilityLevel(120)` بده.
- Worker صف Outbox.
- اسکریپت‌های Identity (`identityservice/Database/02..07`) روی دیتابیس واقعی اجرا نشده‌اند (به جداول فعلی Identity وابسته‌اند)؛ کد با Stub انواع OmidBank کامپایل شده، نه با کتابخانهٔ واقعی.
  Migrationهای Facility روی SQL Server 2022 از هر سه راه (اسکریپت دو بار، `dotnet ef database update`، شروع برنامه) اعمال شده‌اند و
  تست‌های Handler روی دیتابیسی که همین Migrationها ساخته‌اند پاس می‌شوند (پایین).

## تست روی سرویس‌های واقعی (اختیاری)

```bash
# همهٔ تست‌های Handler روی SQL Server (هر تست یک دیتابیس موقت می‌سازد و پاک می‌کند)
FACILITY_TEST_SQLSERVER="Server=localhost,1433;Database=master;User Id=sa;Password=...;TrustServerCertificate=True" \
  dotnet test facilityservice/test/FacilityService.Tests --filter "FullyQualifiedName~Handlers&FullyQualifiedName!~HttpPipeline&FullyQualifiedName!~SqlScript"
# ذخیرهٔ فایل در Minio (بدون این متغیر Skip می‌شود)
FACILITY_TEST_S3=localhost:9000 FACILITY_TEST_S3_KEY=... FACILITY_TEST_S3_SECRET=... dotnet test facilityservice/test/FacilityService.Tests --filter MinioStorageTests
```
