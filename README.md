# AdminPanel — مدیریت کاربران و دسترسی پنل تسهیلات سازمانی

ماژول دسترسی پنل مدیریت (Admin.Api + IdentityService) برای طرح «نگین میثاق»:
نقش‌ها، مجوزهای دامنه‌دار (سراسری / شعبه / شرکت)، استثنای مجوز به‌ازای کاربر، ابطال فوری نشست بعد از
تغییر دسترسی، منوی مبتنی بر مجوز، لاگ امنیتی و Swagger همراه راهنمای Flowها.

```bash
dotnet build AdminPanel.sln     # 0 Error، 0 Warning
dotnet test  AdminPanel.sln     # 98 تست (Domain: 37، Application: 61)
```

## ساختار

```
├── Docs/
│   ├── AdminPanel-Matrix-Mapping.md   ← ماتریس سند ← کلید مجوز، منو، Login، تناقض‌های سند (Q1..Q16)
│   ├── AdminPanel-Flows.md            ← ترتیب صدا زدن Endpointها (همین در Swagger هم نمایش داده می‌شود)
│   ├── AdminPanel-Endpoints.md        ← ۳۷ Endpoint، مجوز هر کدام
│   ├── AdminPanel-Requirements-Spec.md← R1..R11
│   └── AdminPanel-Tasks.md, adminpanel-analysis.md, facility-admin-tasks-v2.md
├── Database/                          ← به ترتیب: 02 → 03 → 04 → 05 (01 فقط در صورت نیاز)
├── src/
│   ├── IdentityService.Domain/        ← Authorization/ (AccessScope، EffectivePermissions، کلیدهای Admin و Facility)، Entity/، IRepositories/
│   ├── IdentityService.Application/   ← Authorization/، Common/، Contracts/، Handler/Admin/...
│   └── IdentityService.Infrastructure/← Configurations/، Repositories/، AdminPanelServiceRegistration.cs
├── Admin.Api/                         ← Attributes/، Controllers/، Swagger/، Program.AdminPanel.cs
├── tests/                             ← xUnit + Moq
├── tools/fix-structure.ps1
└── Stubs/ و پوشه‌های _stubs/          ← ⚠ فقط برای کامپایل این ریپو؛ به پروژهٔ اصلی کپی نشوند
```

### کپی به پروژهٔ اصلی (identityservice)

همهٔ فایل‌های `src/`، `Admin.Api/` و `tests/` را در همان مسیر کپی کن، **به‌جز**:
- `Stubs/` و هر پوشهٔ `_stubs/` (جایگزین ساختگی OmidBank.Common، DbContext و کلاس‌های موجود تو)
- فایل‌های `*.csproj` داخل `src/` و `Admin.Api/` (فقط برای این ریپو؛ پکیج‌های لازم در بخش بعد)

## ترتیب استقرار

1. `src/` را کپی کن و build بگیر.
2. `Database/02` ← `03` ← `04` ← `05` روی دیتابیس **توسعه**.
   - قبل از ۰۵، آدرس واقعی منوها (`PanelMenu.Url`) را در `@menuMap` بگذار.
   - تناقض‌های سند در ۰۵ با `⚠ Qn` علامت خورده‌اند (توضیح: `Docs/AdminPanel-Matrix-Mapping.md` بخش ۵).
3. `Admin.Api/` را کپی کن (بعد از ۰۴، وگرنه همه 403 می‌گیرند).
4. پکیج‌ها در `Admin.Api.csproj`:
   ```xml
   <PackageReference Include="Swashbuckle.AspNetCore" Version="6.6.2" />
   <PackageReference Include="Swashbuckle.AspNetCore.Annotations" Version="6.6.2" />
   <PropertyGroup><GenerateDocumentationFile>true</GenerateDocumentationFile><NoWarn>$(NoWarn);1591</NoWarn></PropertyGroup>
   <ItemGroup><EmbeddedResource Include="Swagger/AdminPanel-Flows.md" /></ItemGroup>
   ```
5. `Program.cs` (نمونه: `Admin.Api/Program.AdminPanel.cs`):
   ```csharp
   builder.Services.AddAdminPanelUserManagement(builder.Configuration);
   builder.Services.AddAdminSwagger();
   if (!app.Environment.IsProduction()) app.UseAdminSwagger();
   ```
   `appsettings`: `Facility:BaseUrl` (Lookup شرکت‌ها).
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

- **Facility** هیچ Endpointی را با مجوز و دامنه چک نمی‌کند (`BulkUserImport/UploadExel` الان `[FacilityAnonymous]` است).
  قرارداد پیشنهادی: `Docs/AdminPanel-Matrix-Mapping.md` بخش ۶. Entityهای Facility هنوز بررسی نشده‌اند.
- Worker صف Outbox.
- SQLها روی دیتابیس واقعی اجرا نشده‌اند؛ کد با Stub انواع OmidBank کامپایل شده، نه با کتابخانهٔ واقعی.
