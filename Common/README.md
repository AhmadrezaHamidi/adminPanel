# OmidBank.Common (سورس)

سورس کتابخانهٔ `OmidBank.Common` کنار `AdminPanelMicroservice/`. هر نوع در یک فایل، با همان namespace که فرستاده شد.

```bash
cd Common
dotnet build
```

- `Diamond/` فایل‌های `OmidBank.Diamond.Common` است (Clock، Jalali، TehranClock) که همراه همین کدها فرستاده شد؛ فعلاً در همین پروژه است.
- فایل‌هایی که اولشان نوشته «در کدهای ارسالی نبود» را خودتان نفرستاده بودید ولی کدهای دیگر به آن‌ها نیاز دارند
  (`CommonCacheLog`، `HttpBodyKind`، `MiddlewareUtility`، `GrpcProtobufMapper`، `GrpcCryptographyInterceptor`،
  `GrpcLoggingInterceptor`، `ExternalHttpLoggingHandler`). از بستهٔ `nupkgs/OmidBank.Common.0.0.14-order.1` بازنویسی شده‌اند؛
  دو تای آخر نسخهٔ ساده‌شده (فقط لاگ خلاصه) هستند. فایل واقعی خودتان را جایگزینشان کنید.
- `RequestSummaryMiddleware` و `MiddlewareExtension` هم از همان بسته بازنویسی شده‌اند. نگاشت exception به status همان است؛
  ولی بدنهٔ درخواست و پاسخ فقط در سطح Debug لاگ می‌شود (رمز عبور و OTP در لاگ عادی نمی‌آید).
- `AdminPanelMicroservice` همچنان از NuGet استفاده می‌کند: نسخهٔ `0.0.15-adminpanel.1` همین پوشه pack شده و در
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
