# PanelBuildCheck — بیلد کد جدید پنل بدون پکیج OmidBank.Common

این پوشه **جزو تحویلی نیست** و روی پروژهٔ اصلی اثری ندارد. فقط برای این است که بدون دسترسی به NuGet خصوصی
`OmidBank.Common` بشود کد جدید پنل (مجوزها، AccessScope، Login، کنترلرهای جدید) را کامپایل و اجرا کرد.

## چه چیزی mock شده (گزینهٔ ۱)
فقط همان بخش‌هایی از `OmidBank.Common` که کد جدید پنل لازم دارد — مثل پوشهٔ `Stubs/` ریپوی adminPanel:
- `OmidBank.Stubs/Stubs.cs` — `ECacheTime`، `RequestInfo`، `BaseResponse`، `ICacheService` و …
- `Admin.Api/_stubs/ExistingApiTypes.cs` — `OmidBank.Common.Attribute.AuthenticationUserAdminByCookieAttribute` (توکن را از کوکی برمی‌دارد)
- `IdentityService.*/_stubs/` — کلاس‌های موجود Base که کد جدید به آن‌ها ارجاع می‌دهد (`IUserRepository`، `ActiveTokenModel`، `ApplicationDBContext` و …) به شکل حداقلی

بقیهٔ فایل‌ها **کپی نیستند**؛ با `<Compile Include="../../../..." Link=...>` مستقیم از همین ریپو لینک شده‌اند،
پس هر تغییری در کد اصلی همین‌جا هم بیلد می‌شود.

## اجرا
```powershell
cd tools\PanelBuildCheck
dotnet build AdminPanel.Check.sln
dotnet run --project Admin.Api\Admin.Api.Check.csproj      # http://localhost:5005/swagger
```
پنل Facility جداگانه: `dotnet run --project ..\..\..\facilityservice\src\FacilityService.Api` (پورت 55454، `Identity:BaseUrl` = `http://localhost:5005`).

## روی پروژهٔ واقعی
در پروژهٔ اصلی (`D:\Projects\Identity\identityservice`) که `OmidBank.Common` دارد، این پوشه لازم نیست؛
همان solution خودتان را بیلد کنید. اگر آنجا خطای CS0104 (ابهام) برای `RequirePermission`/`InternalApiKey` دیدید،
نام کامل `Admin.Api.Presentation.Attributes.X` را بنویسید.

## محدودیت
stubها رفتار واقعی کتابخانه را ندارند (مثلاً Cache در حافظه است). این فقط برای بیلد و تست دستی API است.
