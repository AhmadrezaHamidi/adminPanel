# FacilityService — پنل تسهیلات (طرح نگین میثاق)

Solution جدا، با همان ساختار IdentityService:

```
facilityservice/
├── FacilityService.sln
├── src/
│   ├── FacilityService.Domain          Entity، Enums، Rules، Helpers، Exceptions
│   ├── FacilityService.Contracts       ReadModels، CommandResponses، Persistence (IFacilityPanelDbContext)
│   ├── FacilityService.Application     Handler/<بخش>/{Commands,Queries,Shared}، Authorization
│   ├── FacilityService.Infrastructure  DBContext، Configuration، Migrations، Seed، Services/Storage (Minio)
│   ├── FacilityService.IoC             DependencyContainer
│   └── FacilityService.Api             Controllers/V2، Attributes، Swagger، FacilityPanelErrorHandling
├── test/FacilityService.Tests          سناریوهای کسب‌وکار (Handler) + HTTP از کنترلر تا دیتابیس
├── tools/FacilityErDoc                 تولید سند ER
├── Database/                           اسکریپت Migration برای SQL Server
└── docs/                               ER و Flowها
```

## اجرا و تست
```powershell
cd facilityservice
dotnet build FacilityService.sln
dotnet test  FacilityService.sln                                   # SQLite درون‌حافظه؛ SQL Server/Minio لازم نیست
dotnet run --project src\FacilityService.Api                       # http://localhost:55454/swagger
```
در حالت Development، `Identity:BaseUrl` روی `http://localhost:5005` (Admin.Api) است و کلید `InternalApi:Key` باید با Admin.Api یکی باشد.
