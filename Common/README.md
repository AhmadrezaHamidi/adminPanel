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
- `AdminPanelMicroservice` هنوز از بستهٔ nupkg استفاده می‌کند و تغییری نکرده است. برای اینکه به این سورس وصل شود
  `RequestSummaryMiddleware` (در `OmidBank.Common.Observability.Middlewares`) هم لازم است که در کدهای ارسالی نبود.
