# FacilityManagement — پنل تسهیلات (طرح نگین میثاق)

Solution جدا، با همان معماری IdentityService (دو میزبان، Entityهای `XxxEntity`، Repository، OmidBank.Common 14.7.4.8):

```
facilitymanagement/
├── FacilityManagement.sln
├── custom-nuget/NuGet.Config           فید OmidBank.Common (مثل Identity)
├── Admin.Api/                          میزبان پنل: Controllers/V2 ([RequirePermission])، Base، Middlewares، Swagger
├── src/
│   ├── FacilityManagement.Api             میزبان داخلی/سرویس‌به‌سرویس: Controllers/V2/Internal ([FacilityInternalApiKey])
│   ├── FacilityManagement.Common          Authorization ([RequirePermission]، PanelAccess، IPanelAccessProvider) و Attributes مشترک دو میزبان
│   ├── FacilityManagement.Domain          Entity (XxxEntity)، Rules (قواعد کسب‌وکار)، Services (Interface ِ Repositoryها)، Enums، Helpers، Models
│   ├── FacilityManagement.Contracts       ReadModels، CommandResponses، Services/Storage، Transaction (IUnitOfWork)
│   ├── FacilityManagement.Application     Handler/<بخش>/{Commands,Queries,Shared} با BaseCommand/BaseQuery/BaseMessageResponse، Authorization
│   ├── FacilityManagement.Services        IdentityAuthorizationService (توکن ← Identity Resolve ← PanelAccess)
│   ├── FacilityManagement.Infrastructure  DBContext (FacilityDBContext)، Configuration، Migrations، Repositories، Seed، Services/Storage (Minio)
│   └── FacilityManagement.IoC             AddFacilityPanel / AddFacilityCore (ثبت همهٔ لایه‌ها) و DependencyContainer (Scrutor روی Repositories)
├── test/FacilityManagement.Tests          سناریوهای کسب‌وکار (Handler) + HTTP از کنترلر تا دیتابیس
├── tools/FacilityErDoc                 تولید سند ER
├── Database/                           اسکریپت Migration برای SQL Server
└── docs/                               ER و Flowها
```

جریان یک درخواست پنل:
`Controller (BaseFacilityAdminApi)` ← `[RequirePermission(کلید، …)]` (توکن از کوکی یا `Authorization: Bearer` ← Identity) ←
`MediatR` ← `Handler` ← `Repository` ← `IUnitOfWork.SaveChangesAsync` ← `BaseResult` (کد HTTP مثل قبل: ۴۰۰، ۴۰۱، ۴۰۳، ۴۰۴، ۴۰۹، ۴۲۲، ۵۰۳).

## اجرا و تست
```powershell
cd facilitymanagement
dotnet restore FacilityManagement.sln --configfile custom-nuget\NuGet.Config
dotnet build FacilityManagement.sln
dotnet test  FacilityManagement.sln                                   # تست‌ها روی SQL Server محلی (پیش‌فرض .\SQLEXPRESS؛ با FACILITY_TEST_SQLSERVER عوض می‌شود)؛ Minio لازم نیست
dotnet run --project Admin.Api                                     # پنل: http://localhost:55454/swagger
dotnet run --project src\FacilityManagement.Api                       # داخلی: http://localhost:55464/swagger
```
در حالت Development، `Identity:BaseUrl` روی `http://localhost:5005` (Admin.Api ِ Identity) است و کلید `InternalApi:Key` باید با آن یکی باشد.
فقط برای توسعه/تست بدون Identity: `FacilityPanel:BypassPermissions = true` (در Production نادیده گرفته می‌شود).
بعد از تغییر Entityها سند ER را دوباره بساز: `dotnet run --project tools\FacilityErDoc`.

## دادهٔ تست (SQL Server)
1. `Database/facility_panel_migrations.sql` روی دیتابیس Facility (جداول + طرح نگین میثاق)
2. `Database/02_test_data.sql` روی همان دیتابیس: ۳ شرکت، ۱۴ پرسنل، ۸ درخواست وام در همهٔ وضعیت‌ها، گزارش تغییرات.
   شناسهٔ شرکت‌ها را در خروجی چاپ می‌کند.
3. `../identityservice/Database/08_test_users.sql` روی دیتابیس Identity: هفت کاربر `test.*` برای ۵ نقش با دامنهٔ درست،
   و بررسی اینکه ماتریس مجوز نقش‌ها دقیقاً همان کد است (خروجی خالی = درست).
4. (اختیاری، برای پر شدن همهٔ تب‌ها) `Database/03_more_test_data.sql` روی Facility: ۷ شرکت دیگر در ۴ شعبه
   (فعال، روز انتقال نیست، قرارداد تازه، لغوشده، منقضی، شعبهٔ دیجیتال)، ۴۴ پرسنل، ۳۳ درخواست وام در همهٔ ۸ وضعیت و ۴ مرحلهٔ پس از تأیید،
   بارگذاری گروهی و حدود ۲۰۰ ردیف گزارش تغییرات؛ بعد `../identityservice/Database/08b_more_test_data.sql` روی Identity:
   ۱۱ کاربر دیگر (مدیر و منابع انسانی دلتا و زتا، منشی، ناظر ستاد، کاربر غیرفعال و …)، ۲ نقش و ۲ گروه، دسترسی جدا و لاگ امنیتی.
   هر دو چندباره‌اجراشدنی‌اند و بخش پاک‌سازی دارند.
