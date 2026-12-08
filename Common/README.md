# OmidBank.Common (سورس)

سورس کتابخانهٔ `OmidBank.Common` کنار `BackOfficeIdentityMicroservice/`.

مرجع این پوشه مخزن https://github.com/miladultra275/common است (شاخهٔ develope، پوشهٔ src/OmidBank.Common). این پوشه کپی همان است؛ تغییرها اول آنجا انجام شود. هر نوع در یک فایل، با همان namespace که فرستاده شد.

```bash
cd Common
dotnet build
```

- `Calendar/` فایل‌های `OmidBank.Common.Calendar` است (Clock، Jalali، TehranClock) که همراه همین کدها فرستاده شد؛ فعلاً در همین پروژه است.
- پوشهٔ `Observability` (لاگ، middlewareها، interceptorهای gRPC و handler لاگ HTTP) به درخواست مهسا کامل حذف شده است.
- `BackOfficeIdentityMicroservice` همچنان از NuGet استفاده می‌کند: نسخهٔ `0.0.15-adminpanel.3` همین پوشه pack شده و در
  `BackOfficeIdentityMicroservice/nupkgs/` است. بعد از هر تغییر، `<Version>` را بالا ببرید و دوباره pack کنید:

```bash
cd Common
dotnet pack -c Release -o ../BackOfficeIdentityMicroservice/nupkgs
```

## چیزهایی که از BackOfficeIdentity به اینجا آمد

| نوع | namespace جدید |
|---|---|
| `IDomainEvent`، `IHasDomainEvents`، `DomainEvents`، `IDomainEventDispatcher`، `DomainEventNotification<T>`، `MediatRDomainEventDispatcher`، `AggregateTracker` | `OmidBank.Common.Domain` |
| `ConcurrencyConflictException`، `DuplicateRecordException` | `OmidBank.Common.Exceptions` |
| `PagedRequest`، `BaseRequestValidationSuppressor` | `OmidBank.Common.Requests` |
| `PagedResponse<T>` | `OmidBank.Common.Models.Read.Results` |
| `PagedRequestValidator` | `OmidBank.Common.Validations` |
| `TextRules` (حالا public) | `OmidBank.Common.Text` |

`NationalCode.IsValid` در BackOfficeIdentity حالا `NationalCodeRule.IsValid` را صدا می‌زند.
