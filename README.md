# AdminPanel — پنل تسهیلات سازمانی (Admin + Facility)

پنل طرح «نگین میثاق» در دو سرویس:
- **Admin.Api + IdentityService** (کامل): ورود، منو، کاربران پنل، نقش‌ها، مجوزهای دامنه‌دار (سراسری / شعبه / شرکت)،
  استثنای مجوز به‌ازای کاربر، ابطال فوری نشست بعد از تغییر دسترسی، لاگ امنیتی، Endpoint داخلی احراز مجوز برای Facility.
- **FacilityPanel.Api + FacilityService.*** (کامل، با Entity پیشنهادی): Command/Query/DTO و کنترلرهای ۸ تب دیگر با چک مجوز از Identity،
  Entityها و قواعد طرح (`FacilityService.Domain`)، Handler همهٔ ۵۴ Endpoint (`Application/Handler/<Context>/Commands|Queries/<Name>`)،
  DbContext و EF Migration با اسکریپت SQL Server (`FacilityService.Infrastructure`، `Database/Facility`).
  ⚠ Entityها پیشنهاد من‌اند (Entity واقعی Facility را ندیده‌ام)؛ قواعد همان نمونهٔ پنل و بک‌اند شبیه‌سازی‌شدهٔ فرانت است.

- **frontend/** (React + TypeScript): همهٔ ۹ تب نمونهٔ پنل، با بک‌اند شبیه‌سازی‌شده یا اتصال به سرویس‌ها — [`frontend/README.md`](frontend/README.md)

**فهرست همهٔ Endpointها، Commandها و Queryها: [`Docs/API-Catalog.md`](Docs/API-Catalog.md)**
**داستان‌های کاربری ← تست‌ها: [`Docs/UserStory-Tests.md`](Docs/UserStory-Tests.md)**
**Entityها، فیلدها و رابطه‌های Facility (نمودار ER): [`Docs/Facility-ER.md`](Docs/Facility-ER.md)** — نسخهٔ HTML: `Docs/Facility-ER.html`

```bash
dotnet build AdminPanel.sln     # 0 Error
dotnet test  AdminPanel.sln     # 166 تست (Identity Domain: 37، Identity Application: 73، Facility: 56 — Handlerها روی SQLite، یک جریان کامل HTTP، هم‌خوانی Migration با مدل؛ تست Minio بدون سرور Skip می‌شود)
cd frontend && npm install && npm run dev   # پنل React روی http://localhost:5173 (بک‌اند شبیه‌سازی‌شده)
npm test                                    # 59 تست داستان کاربری + npm run e2e (6 تست مرورگر)
python3 tools/generate-api-catalog.py --write   # به‌روزرسانی جدول‌های Docs/API-Catalog.md از روی کنترلرها
python3 tools/build-api-guide.py                # صفحهٔ /guide هر دو API (Flowها + ترتیب کار + فهرست Endpointها) از Docs/*-Flows.md و کنترلرها
dotnet run --project tools/FacilityErDoc         # به‌روزرسانی Docs/Facility-ER.md و .html از روی مدل EF
```

## ساختار

```
├── Docs/
│   ├── API-Catalog.md                 ← همهٔ Endpointهای هر دو سرویس + تب‌ها + قواعد Handlerهای Facility
│   ├── AdminPanel-Matrix-Mapping.md   ← ماتریس سند ← کلید مجوز، منو، Login، تناقض‌های سند (Q1..Q18)
│   ├── AdminPanel-Flows.md            ← ترتیب صدا زدن Endpointهای Admin (منبع صفحهٔ /guide)
│   ├── Facility-Flows.md              ← ترتیب صدا زدن Endpointهای Facility (منبع صفحهٔ /guide)
│   ├── Facility-ER.md / .html         ← نمودار ER، همهٔ جدول‌ها و فیلدها، کلیدهای خارجی (ساخته از مدل EF با tools/FacilityErDoc)
│   ├── AdminPanel-Endpoints.md        ← ۳۷ Endpoint، مجوز هر کدام
│   ├── AdminPanel-Requirements-Spec.md← R1..R11
│   └── AdminPanel-Tasks.md, adminpanel-analysis.md, facility-admin-tasks-v2.md
├── Database/                          ← Identity به ترتیب: 02 → 03 → 04 → 05 → 06 (01 فقط در صورت نیاز، 07 اختیاری)
│   └── Facility/                      ← facility_panel_migrations.sql (اسکریپت idempotent همهٔ Migrationهای Facility)
├── src/
│   ├── IdentityService.Domain/        ← Authorization/ (AccessScope، EffectivePermissions، کلیدهای Admin و Facility)، Entity/، IRepositories/
│   ├── IdentityService.Application/   ← Authorization/، Common/، Contracts/، Handler/Admin/...
│   ├── IdentityService.Infrastructure/← Configurations/، Repositories/، AdminPanelServiceRegistration.cs
│   ├── FacilityService.Domain/        ← Entity/<Context> (Companies، Employees، Loans، BasicInfo، ChangeLogs، Common)، Enums، Rules (CreditRules)، Helpers (Jalali، PersianText)، Exceptions
│   ├── FacilityService.Contracts/     ← <Context>/ReadModels و CommandResponses (DTO)، Common، Persistence (IFacilityPanelDbContext، IFacilityFileStorage)
│   ├── FacilityService.Application/   ← Handler/<Context>/Commands|Queries/<Name>/ (Command + Handler کنار هم)، Handler/<Context>/Shared، Handler/Shared، Authorization/
│   ├── FacilityService.Infrastructure/← DBContext/، Configuration/<Context>/ (یک کلاس EF برای هر Entity)، Migrations/، Services/Storage (Minio/محلی)، Seed/
│   └── FacilityService.IoC/           ← DependencyContainer.AddFacilityPanelServices
├── Admin.Api/                         ← Attributes/، Controllers/، Swagger/، Program.AdminPanel.cs
├── FacilityPanel.Api/                 ← Attributes/، Authorization/ (کلاینت Identity)، Base/، Controllers/V2/<Context>/، Swagger/، Program.Facility.cs
├── tests/                             ← xUnit + Moq
├── tools/                             ← FacilityErDoc/ (سند Entityها از مدل EF)، fix-structure.ps1، generate-api-catalog.py
└── Stubs/ و پوشه‌های _stubs/          ← ⚠ فقط برای کامپایل این ریپو؛ به پروژهٔ اصلی کپی نشوند
```

### کپی به پروژهٔ اصلی (identityservice)

پروژهٔ واقعی identityservice دریافت و بیزینس پنل روی ساختار آن ادغام شد: پچ آمادهٔ اعمال در
[`IdentityMerge/`](IdentityMerge/README.md) (`patch -p1 < IdentityMerge/identityservice-business.patch`).
پوشه‌های `src/IdentityService.*` و `Admin.Api/` این ریپو همچنان نسخهٔ مستقل (با stub برای OmidBank.Common) برای اجرا و تست محلی‌اند.

### کپی به پروژهٔ Facility

- ساختار لایه‌ها مثل identityservice است ([`Docs/Architecture.md`](Docs/Architecture.md)): پروژه‌های `FacilityService.Domain`، `.Contracts`، `.Application`، `.Infrastructure`، `.IoC` را کپی کن؛
  `FacilityService.Infrastructure` (یا DbSetها را به DbContext فعلی اضافه کن و `FacilityPanelModel.Configure(modelBuilder)` را صدا بزن)
- `FacilityPanel.Api/Attributes`، `Authorization`، `Controllers`، `Swagger`، `FacilityPanelServiceRegistration.cs` ← پروژهٔ API
- به‌جز `_stubs/` و csprojها. Program (نمونه: `FacilityPanel.Api/Program.Facility.cs`):
  `AddFacilityPanelAuthorization(configuration)`، `AddFacilityPanelServices(configuration)` (از FacilityService.IoC)، `AddFacilitySwagger()`.
  پکیج‌ها: `Microsoft.EntityFrameworkCore.SqlServer` 8.x؛ اگر MediatR از قبل ثبت شده، فقط `FacilityExceptionBehavior<,>` را اضافه کن.
- دیتابیس با **EF Core Migration** (`src/FacilityService.Infrastructure/Migrations`): `InitialFacilityPanel` (۱۸ جدول در اسکیمای `panel`)
  و `SeedNeginMisaghScheme` (دادهٔ صفحهٔ اول نمونهٔ پنل: طرح نگین میثاق، ۳۰ طرح، دلایل). سه راه اعمال:
  1. خودکار هنگام شروع: `FacilityPanel:ApplyMigrationsOnStartup = true` (در Development همیشه)
  2. ابزار: `dotnet tool restore` و بعد
     `FACILITY_PANEL_CONNECTION="..." dotnet ef database update -p src/FacilityService.Infrastructure -s src/FacilityService.Infrastructure`
  3. اسکریپت DBA (idempotent، اجرای دوباره بی‌اثر): `Database/Facility/facility_panel_migrations.sql`
  Migration جدید بعد از تغییر مدل: `dotnet ef migrations add <Name> -p src/FacilityService.Infrastructure -s src/FacilityService.Infrastructure -o Migrations`
  و بعد `UPDATE_SQL=1 dotnet test --filter SqlScriptTests` (تست، مدلِ بدون Migration و اسکریپت کهنه را رد می‌کند).
- تنظیمات: `ConnectionStrings:FacilityPanel`، `Identity:BaseUrl`، `InternalApi:Key` (همان کلید در Admin.Api).
- فایل‌ها: با `FacilityPanel:Minio` (`Endpoint`، `AccessKey`، `SecretKey`، `Bucket`، `UseSsl`، `Region`) در Minio ذخیره می‌شوند
  (`MinioFacilityFileStorage`، کلید `facility-panel/yyyy/MM/...`)؛ بدون آن روی دیسک (`LocalFacilityFileStorage`، فقط توسعه).
- اجرای محلی بدون SQL Server: `ASPNETCORE_ENVIRONMENT=Development dotnet run --project FacilityPanel.Api --urls http://localhost:5089`
  (SQLite در `facility-panel.db`، جداول و دادهٔ اولیه خودکار؛ برای ورود، Admin.Api روی 5079 لازم است).
- `BulkUserImport/UploadExel` را بردار (بدون چک مجوز بود)؛ جایگزین `POST Companies/{companyId}/Personnel/Import`.

## ترتیب استقرار

1. `src/` را کپی کن و build بگیر.
2. `Database/02` ← `03` ← `04` ← `05` ← `06` روی دیتابیس **توسعه** (`07` فقط اگر ۷ نقش نمونهٔ پنل لازم است).
   - قبل از ۰۵، آدرس واقعی منوها (`PanelMenu.Url`) را در `@menuMap` بگذار.
   - تناقض‌های سند در ۰۵ با `⚠ Qn` علامت خورده‌اند (توضیح: `Docs/AdminPanel-Matrix-Mapping.md` بخش ۵).
3. `Admin.Api/` را کپی کن (بعد از ۰۴، وگرنه همه 403 می‌گیرند).
4. پکیج‌ها در `Admin.Api.csproj`:
   ```xml
   <PackageReference Include="Swashbuckle.AspNetCore" Version="6.6.2" />
   <PackageReference Include="Swashbuckle.AspNetCore.Annotations" Version="6.6.2" />
   <PropertyGroup><GenerateDocumentationFile>true</GenerateDocumentationFile><NoWarn>$(NoWarn);1591</NoWarn></PropertyGroup>
   <ItemGroup><EmbeddedResource Include="Swagger/guide.html" /></ItemGroup>   <!-- راهنمای /guide؛ ساخت: python3 tools/build-api-guide.py -->
   ```
5. `Program.cs` (نمونه: `Admin.Api/Program.AdminPanel.cs`):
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
- اسکریپت‌های Identity (`Database/02..07`) روی دیتابیس واقعی اجرا نشده‌اند (به جداول فعلی Identity وابسته‌اند)؛ کد با Stub انواع OmidBank کامپایل شده، نه با کتابخانهٔ واقعی.
  Migrationهای Facility روی SQL Server 2022 از هر سه راه (اسکریپت دو بار، `dotnet ef database update`، شروع برنامه) اعمال شده‌اند و
  تست‌های Handler روی دیتابیسی که همین Migrationها ساخته‌اند پاس می‌شوند (پایین).

## تست روی سرویس‌های واقعی (اختیاری)

```bash
# همهٔ تست‌های Handler روی SQL Server (هر تست یک دیتابیس موقت می‌سازد و پاک می‌کند)
FACILITY_TEST_SQLSERVER="Server=localhost,1433;Database=master;User Id=sa;Password=...;TrustServerCertificate=True" \
  dotnet test tests/FacilityService.Tests --filter "FullyQualifiedName~Handlers&FullyQualifiedName!~HttpPipeline&FullyQualifiedName!~SqlScript"
# ذخیرهٔ فایل در Minio (بدون این متغیر Skip می‌شود)
FACILITY_TEST_S3=localhost:9000 FACILITY_TEST_S3_KEY=... FACILITY_TEST_S3_SECRET=... dotnet test tests/FacilityService.Tests --filter MinioStorageTests
```
