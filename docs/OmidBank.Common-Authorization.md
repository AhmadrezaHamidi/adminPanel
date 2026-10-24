# OmidBank.Common.Authorization — کد مجوز پنل مشترک Identity و Facility

تا امروز دو نسخهٔ تقریباً یکسان از این کد در دو پروژهٔ جدا بود (`IdentityService.Common` و `FacilityManagement.Common`)؛
متن پیام‌ها هم با هم فرق داشت. حالا یک نسخه است و در `OmidBank.Common` می‌نشیند (namespace `OmidBank.Common.Authorization`).
هر دو سرویس فقط `using OmidBank.Common.Authorization;` دارند.

## فایل‌ها (پوشهٔ `Authorization/` داخل OmidBank.Common)
منبع این پنج فایل: [`tools/OmidBank.Common.Local/Authorization/`](../tools/OmidBank.Common.Local/Authorization/)

| فایل | کار |
|---|---|
| `PanelScopeType.cs` | دامنهٔ داده: `Global` ۰، `Branch` ۱، `Company` ۲ |
| `PanelAccess.cs` | دسترسی مؤثر کاربر: کلیدها + یک دامنه؛ `Has(key)`، `Can(key, branchCode, companyId)` |
| `IPanelAccessProvider.cs` | توکن ← `PanelAccess` (`ReadToken`، `GetByTokenAsync`)؛ هر سرویس پیاده‌سازی خودش را دارد |
| `PanelAccessHttpContext.cs` | `HttpContext.GetPanelAccess()` و `LoadAsync`؛ دسترسی یک بار در هر درخواست بارگذاری می‌شود |
| `RequirePermissionAttribute.cs` | `[RequirePermission(k1, k2, …)]`: یکی از کلیدها کافی است؛ بدون کلید = فقط نشست معتبر |

## پاسخ‌ها (یکی برای هر دو سرویس)
| وضعیت | وقتی | متن |
|---|---|---|
| ۴۰۱ | توکن نیست یا نامعتبر است | نشست نامعتبر است؛ دوباره وارد شوید. |
| ۴۰۳ | کلید لازم را ندارد | به این بخش دسترسی ندارید. |
| ۵۰۳ | سرویس دسترسی (Identity/Redis/DB) در دسترس نیست | سرویس احراز هویت در دسترس نیست؛ چند لحظه بعد دوباره تلاش کنید. |

بدنه همیشه `{ isSuccess, statusCode, message, data }` است. تست‌ها: `facilitymanagement/test/FacilityManagement.Tests/RequirePermissionTests.cs`.

## کار تیم OmidBank.Common
1. پوشهٔ بالا را عیناً در ریپوی `OmidBank.Common` کپی کنید (فقط به ASP.NET Core و قالب پاسخ همان پکیج وابسته است).
2. نسخهٔ پکیج را بالا ببرید و منتشر کنید. در این ریپو نسخهٔ **`14.7.5.0`** گذاشته شده؛ اگر شمارهٔ دیگری منتشر می‌شود، `Version` را در
   `facilitymanagement/src/FacilityManagement.Common/*.csproj` و `facilitymanagement/src/FacilityManagement.Domain/*.csproj` عوض کنید
   و مرجع `OmidBank.Common` در `identityservice/Admin.Api/Admin.Api.csproj` را به همان نسخه ببرید.
3. ⚠ تا آن نسخه منتشر نشود، بیلد سمت بانک (`nuget.abromid.ir`) پیدا نمی‌شود: `Unable to find package OmidBank.Common with version (>= 14.7.5)`.

## بیلد محلی (بدون فید بانک)
`tools/OmidBank.Common.Local` همین فایل‌ها را دارد و فقط برای توسعهٔ محلی است (هرگز منتشر نشود):
```powershell
.\tools\OmidBank.Common.Local\Build-LocalPackage.ps1 -Version 14.7.5.0
dotnet restore facilitymanagement\FacilityManagement.sln --configfile tools\OmidBank.Common.Local\NuGet.Local.config
```
پکیج stub در `%USERPROFILE%\.nuget\packages\omidbank.common\14.7.5` می‌نشیند؛ هنگام استفاده از پکیج واقعی آن پوشه را پاک کنید.

## چه چیزی عوض شد
- پاک شد: `identityservice/src/IdentityService.Common` (پروژه، ارجاع و ورودی sln) و `facilitymanagement/src/FacilityManagement.Common/Authorization`.
- `FacilityManagement.Common` فقط `FacilityInternalApiKeyAttribute` را نگه داشت.
- متن ۴۰۱/۴۰۳ در Identity با Facility یکی شد (قبلاً Identity: «توکن نامعتبر است یا نشست منقضی شده.» و «شما به این بخش دسترسی ندارید.»).
