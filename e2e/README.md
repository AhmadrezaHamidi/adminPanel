# سناریوهای End-to-End پنل (AdminPanel.E2E)

سناریوهای کسب‌وکاری هر **Actor** روی سرویس‌های واقعی محلی: Identity (`5079`)، Facility (`5089`) و فرانت/پروکسی Vite (`5173`).
هر گامِ تغییردهنده بین دو عکس از دیتابیس اجرا می‌شود و **ردیف‌به‌ردیف ردگیری** می‌شود (SQLite فسیلیتی + SQL Server `IdentityDev`).

```bash
dotnet test e2e/AdminPanel.E2E
```

- اگر سرویس‌ها بالا نباشند، سناریوها **Skip** می‌شوند (نه Fail) و دلیلش نوشته می‌شود.
- گزارش کامل (هر Request/Response و هر تغییر دیتابیس، به تفکیک Actor): `e2e/out/E2E-Report.md`
- تنظیمات در `AdminPanel.E2E/e2e.settings.json`؛ هر مقدار با متغیر محیطی `E2E_<Key>` عوض می‌شود (مثلاً `E2E_BaseUrl`).
- سناریوها دادهٔ تازه با برچسب اجرا می‌سازند (شرکت/پرسنل/کاربر «آزمون …»)؛ دیتابیس توسعه را قبل از اجرا پشتیبان بگیر اگر برایت مهم است.

## طراحی (Screenplay + DDD)

| لایه | پوشه | نقش |
|---|---|---|
| Actor | `Screenplay/Actor.cs`، `PanelRole.cs` | بازیگر با نقش سند (ادمین، شعبهٔ دیجیتال، کاربر شعبه، مدیر شرکت، منابع انسانی) |
| Ability | `Abilities/` | `CallThePanelApi` (نشست کوکی هر بازیگر)، `TraceTheDatabase` (عکس قبل/بعد با `IDatabaseProbe` — Strategy) |
| Task | `Tasks/` | کارهای دامنه: `LoadCompany`، `IntroducePersonnel`، `DecideOnPersonnel`، `RequestLoan`، `DecideOnLoans`، `CreatePanelUser`… — همه از `TracedTask` (Template Method) |
| Question | `Questions/` | `TheLoanStatus`، `TheVisibleIds`، `ThePermissions`، `TheStoredRow` + assertionهای `Outcome` |
| Domain | `Domain/` | Value Objectها (`NationalCode`، `LegalNationalId` با رقم کنترل) و Builderها (`CompanyBuilder`، `PersonnelBuilder`، `PanelUserBuilder`) |
| Reporting | `Reporting/` | `IExchangeRecorder` (Observer) → خروجی xunit + گزارش Markdown |
| Scenarios | `Scenarios/` | یک کلاس برای هر Actor + `LoanJourneyScenarios` (سفر کامل وام بین Actorها) |

SOLID: هر کلاس یک مسئولیت؛ کار/پرسش تازه بدون دست‌زدن به بقیه اضافه می‌شود (OCP)؛ بازیگر فقط به `IAbility/ITask/IQuestion` وابسته است (DIP)؛ دیتابیس تازه = یک `IDatabaseProbe` تازه.

## افزودن سناریو

```csharp
[Scenario]
public Task HR_introduces_someone() => Scenario("عنوان فارسی سناریو", async () =>
{
    var hr = await Cast.SignedIn(PanelRole.CompanyHr);
    await Given("شرکت انتخاب شده", hr.Does(LoadCompany.FromLookup()));
    await When("یک نفر معرفی می‌کند", hr.Does(IntroducePersonnel.ToTheLoadedCompany(PersonnelBuilder.APerson(RunTag))));
    await Then("ردیف پرسنل «در انتظار مدیر» ثبت می‌شود", hr.Sees(o => o.Succeeded().Inserted("facility.Personnel", 1)));
});
```

قواعد دادهٔ آزمون که سرویس اعمال می‌کند: نام شرکت و پرسنل فقط حروف فارسی (`PersianTag`)، فایل‌ها حداقل ۱KB، مبلغ وام ۱۰ میلیون تا ۴ میلیارد.
