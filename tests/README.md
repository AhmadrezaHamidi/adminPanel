# تست‌ها

| پروژه | تعداد | چه چیزی را می‌سنجد |
|---|---|---|
| `IdentityService.Domain.Tests` | 37 | `AccessScope`، `EffectivePermissions` (دامنه از همان انتساب، Deny بر Allow، snapshot)، رفتار `PanelUserEntity` و `RoleEntity` (بالا رفتن PermissionVersion، نقش سیستمی، ...) |
| `IdentityService.Application.Tests` | 70 | Handlerها با Moq: ایجاد کاربر، فعال/غیرفعال، انتساب‌ها، استثناها، Reset رمز، نقش‌ها، منوی مبتنی بر مجوز، ذخیرهٔ گروهی ماتریس، شعبهٔ کاربر، Endpoint داخلی Resolve، Login، تغییر رمز، PermissionProvider، نشست و قفل ورود |

| `FacilityService.Tests` | 13 | مجوز در Facility (دامنهٔ شعبه/شرکت، Deny)، فیلتر دامنهٔ لیست‌ها، قواعد فایل، کلاینت Identity (نگاشت پاسخ و کش)، یکسان بودن کلیدها با Identity و Seed ۰۵ |

اجرا:
```bash
dotnet test tests/IdentityService.Domain.Tests
dotnet test tests/IdentityService.Application.Tests
dotnet test facilityservice/test/FacilityService.Tests
```

## قبل از اجرا در پروژهٔ خودت
- مسیر `ProjectReference` در دو csproj را با ساختار ریپوی خودت تطبیق بده (الان `../../src/...`).
- پکیج‌ها: `xunit 2.8.1`، `xunit.runner.visualstudio 2.8.1`، `Microsoft.NET.Test.Sdk 17.10.0`، `Moq 4.20.70`.
- `FakeRedis` اینترفیس `IRedisCacheManager` را پیاده می‌کند؛ اگر اینترفیس واقعی متدهای بیشتری دارد، آن‌ها را با `throw new NotImplementedException()` اضافه کن.
- تست‌های Login فرض می‌کنند `EResponseStatusCode.InvalidPassword` و `BadRequest` وجود دارند (⚠ همان فرض‌های داخل کد).
