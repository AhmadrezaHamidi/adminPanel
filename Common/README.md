# OmidBank.Common (سورس)

سورس کتابخانهٔ `OmidBank.Common` کنار `AdminPanelMicroservice/`. هر نوع در یک فایل، با همان namespace که فرستاده شد.

```bash
cd Common
dotnet build
```

- `Diamond/` فایل‌های `OmidBank.Diamond.Common` است (Clock، Jalali، TehranClock) که همراه همین کدها فرستاده شد؛ فعلاً در همین پروژه است.
- همهٔ کد logging (`Observability/CommonLogging/*`، `Observability/Contracts/LogTiers`، `GrpcLoggingInterceptor`، `ExternalHttpLoggingHandler`،
  `HttpDelegateUtility`، `RequestSummaryMiddleware`، `MiddlewareUtility`) و `HttpBodyKind`، `GrpcProtobufMapper`، `GrpcCryptographyInterceptor`،
  `MiddlewareExtension` را خودتان نفرستاده بودید. این‌ها نسخهٔ اصلی همان بستهٔ `OmidBank.Common 0.0.14-order.1` هستند که تا الان استفاده
  می‌شد، بدون ساده‌سازی (EventIdها، متن پیام‌ها، سطح لاگ و LogTierها همان است). اگر نسخهٔ تازه‌تری دارید جایگزینشان کنید.
- `AdminPanelMicroservice` همچنان از NuGet استفاده می‌کند: نسخهٔ `0.0.15-adminpanel.2` همین پوشه pack شده و در
  `AdminPanelMicroservice/nupkgs/` است. بعد از هر تغییر، `<Version>` را بالا ببرید و دوباره pack کنید:

```bash
cd Common
dotnet pack -c Release -o ../AdminPanelMicroservice/nupkgs
```

## چیزهایی که از AdminPanel به اینجا آمد

| نوع | namespace جدید |
|---|---|
| `IDomainEvent`، `IHasDomainEvents`، `DomainEvents`، `IDomainEventDispatcher`، `DomainEventNotification<T>`، `MediatRDomainEventDispatcher`، `AggregateTracker` | `OmidBank.Common.Domain` |
| `ConcurrencyConflictException`، `DuplicateRecordException` | `OmidBank.Common.Exceptions` |
| `PagedRequest`، `BaseRequestValidationSuppressor` | `OmidBank.Common.Requests` |
| `PagedResponse<T>` | `OmidBank.Common.Models.Read.Results` |
| `PagedRequestValidator` | `OmidBank.Common.Validations` |
| `TextRules` (حالا public) | `OmidBank.Common.Text` |

`NationalCode.IsValid` در AdminPanel حالا `NationalCodeRule.IsValid` را صدا می‌زند.
