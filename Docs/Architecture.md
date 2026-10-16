# معماری و ساختار پروژه (مثل identityservice)

ساختار سرویس Facility (شرکت، پرسنل، وام، تأییدها، داشبورد، گزارش تغییرات) با همان قاعدهٔ لایه‌ای و Bounded Context پروژهٔ واقعی
`identityservice` چیده شده است: هر **بخش بیزنس (Context)** در هر لایه پوشهٔ خودش را دارد و هر **Command/Query کنار Handler خودش** در یک پوشه است.
رفتار سیستم عوض نشده؛ همهٔ تست‌ها (۳۷ + ۷۴ + ۵۶) و کاتالوگ Endpointها قبل و بعد از جابه‌جایی یکی‌اند.

## ۱. لایه‌ها: نمونهٔ واقعی ← این ریپو

| لایه | identityservice (واقعی) | Facility در این ریپو |
|---|---|---|
| Api | `IdentityService.Api/Controllers/V2/...` | `facilityservice/src/FacilityService.Api/Controllers/V2/<Context>/` + `Base/` + `Authorization/` + `Attributes/` + `Swagger/` |
| Application | `Handler/<Context>/Commands/<Name>/<Name>Command(.Handler).cs`، `Queries/...`، `Services/` | `Handler/<Context>/Commands\|Queries/<Name>/` ، `Handler/<Context>/Shared/` ، `Handler/Shared/` ، `Authorization/` |
| Contracts | `<Context>/CommandResponses`، `ReadModels`، `Repositories` | `<Context>/CommandResponses`، `ReadModels` + `Common/` + `Persistence/` (پورت‌های داده) |
| Domain | `Entity/<Context>`، `IRepositories`، `Models` | `Entity/<Context>`، `Enums`، `Rules`، `Helpers`، `Exceptions` |
| Infrastructure | `Configuration/<Context>`، `Repositories/<Context>`، `Migrations`، `DBContext` | `DBContext/`، `Configuration/<Context>/`، `Migrations/`، `Services/Storage/`، `Seed/` |
| IoC | `DependencyContainer.RegisterServices` | `DependencyContainer.AddFacilityPanelServices` |

### جهت وابستگی (فقط به سمت داخل)

```
FacilityService.Api ──► Application ──► Contracts ──► Domain
        │                                  ▲
        └────► IoC ──► Infrastructure ─────┘        (Infrastructure فقط Contracts + Domain را می‌شناسد)
```

Application و Infrastructure همدیگر را نمی‌شناسند؛ اتصال‌شان فقط با پورت‌های `Contracts/Persistence` (`IFacilityPanelDbContext`، `IFacilityFileStorage`) و در IoC است.

## ۲. بخش‌های بیزنس (Bounded Context)

| Context | Entityهای Domain | Command | Query | Controller |
|---|---|:-:|:-:|---|
| **Companies** (شرکت‌ها و میانگین موجودی) | Company، CompanyPlan، MonthlyBalance، CompanyCancellation، BalanceDocument | 7 | 7 | `CompaniesController` |
| **Employees** (پرسنل شرکت) | Personnel، PersonnelHistory، PersonnelImportBatch | 5 | 4 | `PersonnelController` |
| **Loans** (تخصیص وام) | LoanBatch، LoanRequest، LoanRequestHistory، LoanRequestDocument | 4 | 4 | `LoansController` |
| **Approvals** (تأیید مدیر شرکت / اعتبارات / دیجیتال) | (از Loans) | 2 | 2 | `ApprovalsController` |
| **BasicInfo** (اطلاعات پایه طرح، دلایل) | Scheme، SchemeSettings، SchemePlan، Reason | 4 | 4 | `BasicInfoController` |
| **Dashboard** | — (فقط خواندن) | 0 | 3 | `DashboardController` |
| **ChangeLogs** (گزارش تغییرات و بازگردانی) | ChangeLog | 1 | 2 | `ChangeLogsController` |
| **Internal** (Lookup شرکت‌ها برای Identity) | — | 0 | 1 | `InternalCompaniesController` |
| Common | Registrar، VersionedEntity، StoredFile | | | |

> نام Context «Employees» عمداً با «Personnel» فرق دارد: Entity `Personnel` و Namespace هم‌نام در C# با هم تداخل می‌کنند.

## ۳. نقشهٔ پوشه‌ها

Facility یک سرویس جداست و پوشهٔ خودش را دارد (مثل ریپوی identityservice: `src/` + `test/` + سولوشن مستقل):

```
facilityservice/
├── FacilityService.sln
├── src/
│   ├── FacilityService.Domain/
│   │   ├── Entity/{Common,BasicInfo,Companies,Employees,Loans,ChangeLogs}/   ← یک فایل برای هر Entity
│   │   └── Enums/  Rules/ (CreditRules، فرمول اعتبار)  Helpers/ (Jalali، PersianText، FacilityClock)  Exceptions/
│   ├── FacilityService.Contracts/
│   │   ├── <Context>/ReadModels/            ← DTOهای خروجی Queryها
│   │   ├── <Context>/CommandResponses/      ← DTOهای خروجی Commandها
│   │   ├── Common/  (FileUpload، StoredFileDto، FacilityPagedResponse، RegistrarDto، FileRules، …)
│   │   └── Persistence/  (IFacilityPanelDbContext، IFacilityFileStorage)
│   ├── FacilityService.Application/
│   │   ├── Handler/<Context>/Commands/<Name>/{<Name>Command.cs, <Name>CommandHandler.cs}
│   │   ├── Handler/<Context>/Queries/<Name>/{<Name>Query.cs,   <Name>QueryHandler.cs}
│   │   ├── Handler/<Context>/Shared/<Source>HandlerBase.cs   ← عضوهای مشترک Handlerهای همان بخش
│   │   ├── Handler/Shared/  (FacilityPanelHandlerBase، FacilityPagedQuery، Behaviors/، Csv، PersonnelSheetReader)
│   │   └── Authorization/   (کلیدهای مجوز، PanelPermissions، IFacilityCurrentUser)
│   ├── FacilityService.Infrastructure/
│   │   ├── DBContext/  (FacilityPanelDbContext، FacilityPanelModel، FacilityPanelComments)
│   │   ├── Configuration/<Context>/<Entity>Configuration.cs  ← IEntityTypeConfiguration
│   │   └── Migrations/  Services/Storage/ (Minio، محلی)  Seed/ (دادهٔ اولیه و نمونه)
│   ├── FacilityService.IoC/DependencyContainer.cs
│   └── FacilityService.Api/  Controllers/V2/<Context>/  Base/  Authorization/ (کلاینت Identity)  Attributes/  Swagger/
├── test/FacilityService.Tests/
├── tools/FacilityErDoc/          ← سند ER از مدل EF
├── Database/facility_panel_migrations.sql
└── docs/  (Facility-ER.md / .html، Facility-Flows.md)
```

دو میکروسرویس، هر کدام با سولوشن خودش و بدون سولوشن مشترک در ریشه: `identityservice/IdentityService.sln` (`Admin.Api`، `src/IdentityService.*`، `test/`، `Stubs`، `Database/`) و `facilityservice/FacilityService.sln`. هیچ ProjectReference بین دو سرویس نیست؛ هم‌خوانی کلیدهای مجوز Facility با تست `Every_key_is_seeded_in_sql_05` روی `identityservice/Database/05_seed_facility_permissions.sql` چک می‌شود.

## ۴. اضافه کردن یک Endpoint جدید

1. **Contracts:** DTO خروجی در `Contracts/<Context>/ReadModels` (یا `CommandResponses`).
2. **Application:** پوشهٔ `Handler/<Context>/Queries/<Name>/` (یا `Commands/`) با دو فایل `<Name>Query.cs` و `<Name>QueryHandler.cs`.
   Handler از `<Source>HandlerBase` (یا `FacilityPanelHandlerBase`) ارث می‌برد و دامنه را با `ScopedCompanies/CompanyInScopeAsync` اعمال می‌کند.
3. **Api:** یک اکشن در Controller همان Context با `[RequireFacilityPermission(...)]`.
4. **مجوز:** کلید در `Authorization/FacilityPermissionKeys.cs` و در Identity (`identityservice/Database/05_seed_facility_permissions.sql`).
5. **تست:** در `facilityservice/test/FacilityService.Tests/Handlers` + `python3 tools/generate-api-catalog.py --write`.

Namespaceها از روی پوشه ساخته شده‌اند (مثلاً `FacilityService.Application.Handler.Companies.Commands.CreateCompany`)؛
`using`ها در csproj هر پروژه به‌صورت Global ثبت شده‌اند (مثل ImplicitUsings).

## ۵. نقش و مجوز از Identity

- ورود فقط از Identity (`Admin.Api` ← `POST Authentication/Login`)؛ توکن در کوکی HttpOnly.
- `GET Authentication/Me` نقش‌ها و مجوزهای دامنه‌دار (سراسری / شعبه / شرکت) را می‌دهد و `GET Authentication/MainMenu` منوی همان کاربر را.
  فرانت فقط تب‌های منو را می‌سازد و دکمه‌ها را با کلید مجوز نشان/مخفی می‌کند.
- Facility نقش را خودش نگه نمی‌دارد: در هر درخواست از Identity (`IdentityAuthorizationClient` ← `POST Internal/Authorization/Resolve` با `X-Api-Key`) مجوز و دامنهٔ کاربر را می‌گیرد
  (کش ۵ ثانیه‌ای) و `PanelPermissions` روی منبع (شعبه/شرکت) اعمال می‌شود. منبع خارج از دامنه ← ۴۰۴.

## ۶. تفاوت عمدی با identityservice

| مورد | identityservice | اینجا | دلیل |
|---|---|---|---|
| Repository | `IRepositories` + `Repositories/<Context>` | Handlerها از `IFacilityPanelDbContext` استفاده می‌کنند | کوئری‌های دامنه‌دار (فیلتر شعبه/شرکت قبل از صفحه‌بندی) روی `IQueryable` نوشته شده؛ پشت Repository جدا شدنشان تست‌های موجود را می‌شکست. در صورت نیاز می‌شود Context به Context اضافه کرد. |
| `Services` (پروژهٔ جدا) | وجود دارد | ندارد | سرویس بیرونی مشترکی در Facility نیست (فقط ذخیره‌ساز فایل، در Infrastructure) |
| `Base*` MediatR | `OmidBank.Common` (NuGet خصوصی) | `Application/_stubs` | فقط برای کامپایل این ریپو؛ در پروژهٔ اصلی حذف می‌شود |

## ۷. Identity (Admin.Api) — هنوز انجام نشده

بخش Identity در این ریپو (`identityservice/src/IdentityService.*`، `identityservice/Admin.Api`) هنوز به این شکل بازچینی نشده: `Handler/Admin` دارد ولی قراردادها داخل
`Application/Contracts` است و پروژهٔ `Contracts`/`IoC` جدا ندارد. ساختار واقعی (Contracts، IoC، Services) در پچ
[`IdentityMerge/`](../IdentityMerge/README.md) آمده که روی ریپوی واقعی `identityservice` اعمال می‌شود.
