# FacilityContractsMicroservice — صفحهٔ «دانلود قرارداد تسهیلات»

سرویس منبع (Resource) که توکن BackOfficeIdentity را با `OmidBank.BackOffice.Identity.Client` می‌سنجد و قراردادهای تسهیلات
(نگین امید، نگین زرین، ...) را از سامانهٔ صادرکنندهٔ قرارداد، از طریق `IFacilityContractSource`، نشان می‌دهد.

## API
| مسیر | کلید |
|---|---|
| `GET api/v1/facility-contracts?facilityType=&branchCode=&nationalCode=&mobile=&facilityNumber=&page=&pageSize=` | `facility.contracts.view` |
| `GET api/v1/facility-contracts/{id}/file` (PDF) | `facility.contracts.download` |
| `GET api/v1/facility-contracts/archive?nationalCode=...` (zip همهٔ قراردادهای یک نفر) | `facility.contracts.download` |
| `GET api/v1/facility-contracts/facility-types` | `facility.contracts.view` |
| `GET api/v1/facility-contracts/branches` (کد + نام، مثل «001 شعبه مرکزی») | `facility.contracts.view` |

## نقش‌ها (در BackOfficeIdentity، فقط داده)
- ادمین و شعبهٔ دیجیتال: نقش با Scope = Global و دو کلید بالا → همهٔ قراردادها.
- کاربر شعبه: نقش با Scope = Branch و دو کلید بالا؛ کد شعبه از پروفایل کاربر → فقط شعبهٔ خودش.
  فیلتر شعبهٔ دیگر نتیجهٔ خالی، و دانلود قرارداد شعبهٔ دیگر 404 می‌دهد.

## دانلود همه
کد ملی الزامی است؛ سقف `MaxFilesPerArchive` (۵۰) و `MaxArchiveBytes` (۱۰۰ مگابایت). zip در فایل موقت ساخته و
stream می‌شود. هر دانلود (تکی/zip) لاگ می‌شود و محدودیت `DownloadsPerMinute` (۳۰) برای هر کاربر دارد.

## منبع داده
فعلاً فقط `SampleFacilityContractSource` (با `FacilityContracts:UseSampleSource=true` در Development). بدون آن سرویس
بالا نمی‌آید. وقتی API سامانهٔ قرارداد معلوم شد، یک adapter که `IFacilityContractSource` را پیاده می‌کند اضافه شود.

## اجرا و تست
```
dotnet test FacilityContractsMicroservice/OmidBank.FacilityContracts.slnx
```

تست End-to-End با BackOfficeIdentity واقعی (ورود کامل هر کاربر و صدا زدن همهٔ endpointها):
1. BackOfficeIdentity را در Development اجرا کنید و `BackOfficeIdentityMicroservice/scripts/powershell/New-PanelRolesAndUsers.ps1` را بزنید.
2. این سرویس را با `BackOfficeIdentity__BaseUrl` همان BackOfficeIdentity اجرا کنید (Development = منبع نمونه). ورود Session-based است: کلید امضا لازم نیست.
3. `scripts/Test-FacilityContractsE2E.ps1 -BackOfficeIdentityUrl http://localhost:7095 -ContractsUrl http://localhost:7200`
4. از طریق Kong: `scripts/Test-FacilityContractsE2E.ps1 -GatewayUrl http://localhost:8000` (مسیرهای /gateway/adminpanel و /gateway/facility-contracts)
