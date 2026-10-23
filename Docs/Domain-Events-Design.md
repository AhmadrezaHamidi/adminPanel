# طراحی DDD و Domain Eventها — AdminPanel (Identity + Facility)

> وضعیت: **پیشنهاد طراحی** (کدی تغییر نکرده). مبنا: بیزنس خوانده‌شده از `Docs/*`، کد `facilityservice/` و `identityservice/`، و الگوی رویداد در پروژه‌های مجاور (`Salmandan`، `Template3`).

## ۱. بیزنس در یک نگاه

پنل مدیریتی بانک برای **وام کارکنان شرکت‌ها** است و دو سرویس مستقل دارد:

| سرویس | مسئولیت | DB امروز |
|---|---|---|
| **Identity** | کاربر پنل، نقش، مجوز، دامنهٔ دسترسی (سراسری/شعبه/شرکت)، نشست (Redis)، لاگ امنیتی | SQL Server |
| **Facility** | شرکت و قرارداد، موجودی ماهانه، پرسنل، درخواست وام (چندمرحله‌ای)، اطلاعات پایهٔ طرح، گزارش تغییرات | SQLite (دمو) ← SQL Server |

جریان اصلی بیزنس: شرکت ثبت می‌شود ← موجودی ماهانه تعیین می‌شود ← پرسنل معرفی و توسط مدیر شرکت تأیید می‌شوند ← دسته‌درخواست وام ثبت می‌شود ← **مدیر شرکت ← اعتبارات ← (اختیاری) شعبهٔ دیجیتال** تصمیم می‌گیرند ← مرحلهٔ پس از تأیید (پرونده، دریافت، عدم اعطا).

## ۲. آنچه در پروژه‌های اطراف پیدا شد

| منبع | الگو | استفاده در این طرح |
|---|---|---|
| `Salmandan` | پروژهٔ جدا `Care.Event` (فقط `record`های `IEvent` به تفکیک Context) + `Care.Event.Handler` + `DomainEventDispatchBehavior` (بعد از موفقیت Command، همهٔ Handlerها؛ رویداد بدون Handler بی‌صدا رد می‌شود؛ خطای Handler، Command را نمی‌شکند) | همین قالب، ولی با Outbox برای رویدادهای حیاتی |
| `Template3` / `Mafia` | `AggregateRoot<T>` که رویداد جمع می‌کند و `DrainDomainEvents()` | پایهٔ `AggregateRoot` در Facility |
| `identityservice` (همین ریپو) | `OutboxMessageEntity` (EventId، Type، Payload، Attempts، ProcessedAt) | موجود است؛ به Facility هم بیاید و برای رویداد بین‌سرویسی استفاده شود |
| `docker/` و `Template3/docker-compose` | SQL Server، Redis، MinIO، Seq، Grafana | زیرساخت مشترک؛ **Gateway و Broker هنوز نیست** |

**وضع فعلی Facility:** Entityها رفتار دارند (`LoanRequest.TryDecide/Cancel`، `Company.Cancel`، `Personnel.TryDecide` …) و تاریخچه را داخل خودشان نگه می‌دارند، ولی رویدادی منتشر نمی‌شود؛ گزارش تغییرات را Handler دستی می‌نویسد (`FacilityPanelHandlerBase`، متد ثبت `ChangeLog`). Identity بعد از `SaveChanges` با `CancellationToken.None` نشست Redis را باطل می‌کند — اگر فرایند بین این دو بمیرد، ابطال گم می‌شود (در PLANNER هم ⚠ ثبت شده). Outbox دقیقاً همین را حل می‌کند.

## ۳. معماری پیشنهادی (Microservice)

```
مرورگر ──► API Gateway (YARP) ──┬──► Identity.Api ── SQL: IdentityDb ── Redis (نشست)
                                 └──► Facility.Api ── SQL: FacilityDb ── MinIO (فایل)
                                          │                │
                      Outbox (جدول، همان تراکنش)   Outbox (جدول، همان تراکنش)
                                          └──────► Message Broker (RabbitMQ) ◄──────┘
                                                 Seq/Grafana برای لاگ و مانیتور
```

- **Gateway:** تنها نقطهٔ ورود؛ مسیریابی `/identity/*` و `/facility/*`، CORS، Rate limit، کوکی HttpOnly. اعتبارسنجی نقش همچنان داخل سرویس‌هاست (Gateway فقط درگاه است).
- **دیتابیس جدا برای هر سرویس** (همین امروز هم Join بین‌سرویسی نداریم)؛ داده بین سرویس‌ها فقط با API داخلی یا رویداد می‌رود.
- **دو نوع رویداد:**
  - **Domain Event** — داخل همان سرویس، هم‌زمان (in-process)، برای ChangeLog، به‌روزرسانی Read Model و قواعد جانبی.
  - **Integration Event** — بین سرویس‌ها، از Outbox به Broker؛ *At-least-once* پس Consumer باید **Idempotent** باشد (جدول `InboxMessage`).
- **گام اول بدون Broker:** Outbox فعلی Identity با Worker پولینگ کافی است؛ Broker فقط وقتی لازم می‌شود که Consumer سوم (مثلاً Notification) بیاید. تصمیم نهایی در §۸.

## ۴. Aggregateها و Domain Eventهای Facility

قاعدهٔ نام‌گذاری: گذشتهٔ ساده، فارسی در `<summary>`، رکورد immutable، شناسهٔ Aggregate + حداقل داده (نه Entity کامل). ستون «بیرون؟» یعنی Integration Event هم می‌شود.

### Companies — `Company` (ریشه) · `MonthlyBalance`، `CompanyPlan`، `BalanceDocument` داخل ریشه
| رویداد | از کدام رفتار | داده | مصرف‌کننده | بیرون؟ |
|---|---|---|---|---|
| `CompanyRegistered` | `Company.Create` | CompanyId، NationalId، BranchCode، SchemeId | ChangeLog | ✔ Identity (Lookup شرکت) |
| `CompanyUpdated` | `Update` | CompanyId، فیلدهای عوض‌شده | ChangeLog | ✔ (نام/شعبه) |
| `CompanyContractCancelled` | `Cancel` | CompanyId، تاریخ لغو، ReasonId | ChangeLog؛ بستن درخواست‌های باز | ✔ |
| `CompanyDeleted` | `Delete` | CompanyId | ChangeLog | ✔ |
| `MonthlyBalancesSet` | `SetBalances` | CompanyId، ماه‌ها (قبل/بعد) | ChangeLog؛ بازمحاسبهٔ اعتبار | ✖ |
| `MonthlyBalancesRestored` | `RestoreBalances` | CompanyId، SnapshotLogId | ChangeLog | ✖ |

### Employees — `Personnel` (ریشه) · `PersonnelImportBatch` ریشهٔ جدا
| رویداد | رفتار | مصرف |
|---|---|---|
| `PersonnelIntroduced` | `Create` | ChangeLog، اطلاع مدیر شرکت |
| `PersonnelEdited` | `Edit` | ChangeLog |
| `PersonnelApproved` / `PersonnelRejected` | `TryDecide` | ChangeLog؛ اجازهٔ ورود به دسته‌وام |
| `PersonnelDeleted` / `PersonnelUndeleted` | `Delete` / `Undelete` | ChangeLog؛ لغو درخواست باز او |
| `PersonnelImportCompleted` | پایان Import | اطلاع کاربر |

### Loans — `LoanBatch` (ریشه) و `LoanRequest` (ریشهٔ جدا؛ فقط با شناسه به Batch وصل است)
| رویداد | رفتار | داده | مصرف |
|---|---|---|---|
| `LoanBatchSubmitted` | `new LoanBatch` | BatchId، CompanyId، PlanId، تعداد | ChangeLog |
| `LoanRequestCreated` | `LoanRequest.Create` | RequestId، PersonnelId، Amount | ChangeLog، رزرو اعتبار طرح |
| `LoanRequestStageApproved` | `TryDecide(approve)` | RequestId، Stage، From→To | ChangeLog، اعلان مرحلهٔ بعد |
| `LoanRequestStageRejected` | `TryDecide(reject)` | RequestId، Stage، ReasonId | ChangeLog، **آزادسازی اعتبار** |
| `LoanRequestFinallyApproved` | وضعیت `Approved` | RequestId، Amount | ChangeLog؛ ✔ بیرون (سیستم وام/پرداخت آینده) |
| `LoanRequestCancelled` | `Cancel` / `RemoveFromBatch` | RequestId، ReasonId | ChangeLog، آزادسازی اعتبار |
| `LoanPostStageChanged` | `SetPostStage` | RequestId، Stage | ChangeLog |
| `LoanDocumentAttached` | `AttachDocument` | RequestId، FileId | ChangeLog |

> `LoanRequestStageApproved/Rejected` یک رویداد با فیلد `Stage` است، نه سه رویداد جدا — مسیر مدیر/اعتبارات/دیجیتال یک قاعدهٔ واحد دارد.

### BasicInfo — `Scheme` (ریشه) · `SchemePlan`، `SchemeSettings` داخل آن · `Reason` ریشهٔ جدا
`SchemePlanActivated`، `SchemePlanDeactivated`، `SchemeSettingsChanged` (شامل `DigitalApprovalEnabled` — روی مسیر `LoanRequest.TryDecide` اثر دارد)، `ReasonCreated|Updated|Deactivated`.

### ChangeLogs
`ChangeLog` **Aggregate نیست، Read Model است**: از این به بعد فقط Handlerِ رویدادها آن را می‌نویسد (جایگزین فراخوانی دستی در `FacilityPanelHandlerBase`). `ChangeLogRestored` بعد از بازگردانی (Q16: فعلاً ساخته نمی‌شود).

## ۵. Aggregateها و رویدادهای Identity

| ریشه | رویداد | بیرون؟ (مصرف Facility) |
|---|---|---|
| `PanelUser` | `PanelUserCreated`، `PanelUserUpdated`، `PanelUserActivated`، `PanelUserDeactivated`، `PanelUserPasswordChanged`، `PanelUserPasswordReset`، `PanelUserSessionsRevoked`، `PanelUserAssignmentsChanged`، `PanelUserPermissionsChanged` | ✔ `Deactivated`، `SessionsRevoked`، `AssignmentsChanged` ← ابطال کش مجوز Facility |
| `Role` | `RoleCreated`، `RoleUpdated`، `RoleActivated`، `RoleDeactivated`، `RolePermissionsChanged`، `AccessMatrixChanged` | ✔ `RolePermissionsChanged`، `RoleDeactivated` |
| `Permission` | `PermissionActivated|Deactivated` | ✔ |
| امنیتی | `LoginSucceeded`، `LoginFailed`، `AccountLocked` | ✖ (فقط `SecurityAudit` + Seq) |

اثر عملی: امروز Facility مجوز را با کش ۵ ثانیه‌ای از Identity می‌گیرد؛ با `RolePermissionsChanged` می‌توان کش را همان لحظه باطل کرد و بازهٔ ۵ ثانیه را حذف.

## ۶. مکانیزم (کوچک و مطابق الگوی موجود)

```csharp
// Domain — بدون وابستگی به زیرساخت
public interface IDomainEvent { Guid EventId { get; } DateTime OccurredAt { get; } }

public abstract class AggregateRoot : VersionedEntity   // VersionedEntity فعلی حفظ می‌شود
{
    private readonly List<IDomainEvent> _events = [];
    protected void Raise(IDomainEvent e) => _events.Add(e);
    public IReadOnlyList<IDomainEvent> DrainEvents() { var r = _events.ToArray(); _events.Clear(); return r; }
}

/// <summary>مرحلهٔ تصمیم یک درخواست وام</summary>
public sealed record LoanRequestStageRejected(
    Guid EventId, DateTime OccurredAt, long RequestId, long CompanyId, ApprovalStage Stage, int? ReasonId) : IDomainEvent;
```

`LoanRequest.Transition(...)` (همان نقطه‌ای که الان `History.Add` می‌کند) بعد از تغییر وضعیت `Raise(...)` می‌زند. چون `Transition` تنها مسیر تغییر وضعیت است، هیچ تصمیمی بدون رویداد نمی‌ماند.

**انتشار:**
1. `FacilityPanelDbContext.SaveChangesAsync` رویدادهای همهٔ Aggregateهای tracked را جمع می‌کند.
2. رویدادهای **داخلی** بعد از موفقیت ذخیره به Handlerها می‌رسند (مثل `DomainEventDispatchBehavior` سالمندان: چند Handler، بدون Handler مجاز، خطا Command را نمی‌شکند ولی لاگ می‌شود).
3. رویدادهای **بیرونی** هم‌زمان در **همان تراکنش** در `OutboxMessage` نوشته می‌شوند؛ Worker آن را می‌فرستد و `ProcessedAt` می‌زند.
4. Consumer قبل از اجرا `EventId` را در `InboxMessage` چک می‌کند (Idempotency).

**قراردادها:** رویدادهای بیرونی در پروژهٔ Contracts کوچک جدا (`Messages`) با نسخه (`…V1`)؛ فقط فیلد اضافه می‌شود، فیلد حذف/تغییر نوع نمی‌شود.

## ۷. طراحی SQL

```sql
CREATE TABLE OutboxMessage (
  Id BIGINT IDENTITY PRIMARY KEY, EventId UNIQUEIDENTIFIER NOT NULL UNIQUE,
  Type NVARCHAR(200) NOT NULL, Payload NVARCHAR(MAX) NOT NULL,
  OccurredAt DATETIME2 NOT NULL, ProcessedAt DATETIME2 NULL,
  Attempts INT NOT NULL DEFAULT 0, LastError NVARCHAR(2000) NULL);
CREATE INDEX IX_Outbox_Pending ON OutboxMessage (Id) WHERE ProcessedAt IS NULL;

CREATE TABLE InboxMessage (          -- فقط در سرویس مصرف‌کننده
  EventId UNIQUEIDENTIFIER PRIMARY KEY, Type NVARCHAR(200) NOT NULL, ProcessedAt DATETIME2 NOT NULL);
```

- Identity قبلاً `OutboxMessage` دارد (فقط `Inbox` اضافه شود). Facility هر دو را با Migration می‌گیرد.
- Worker: خواندن `TOP N WHERE ProcessedAt IS NULL ORDER BY Id`، با `UPDLOCK, READPAST` تا چند نمونه با هم تداخل نکنند؛ بعد از N خطا ← `DeadLetter` (ستون `Attempts` + هشدار Grafana).
- پاک‌سازی: پیام‌های پردازش‌شدهٔ قدیمی‌تر از ۳۰ روز.
- Facility روی SQLite (دمو) هم باید کار کند: `UPDLOCK` فقط روی SQL Server؛ در SQLite Worker تکی است.

## ۸. تصمیم‌هایی که باید شما بگیرید

1. **Gateway:** YARP داخل .NET (پیشنهاد من، ساده و هم‌زبان) یا Nginx/Ocelot؟
2. **Broker:** فعلاً فقط Outbox با پولینگ (بدون زیرساخت جدید) یا از الان RabbitMQ در docker-compose؟
3. **چه چیزی واقعاً بین‌سرویسی است؟** پیشنهاد: فقط رویدادهای ✔ بالا. بقیه Domain Event داخلی می‌مانند.
4. **ChangeLog:** موافقید فقط با Handlerِ رویداد نوشته شود؟ (رفتار فعلی ۱ به ۱ حفظ می‌شود، تست‌ها باید سبز بمانند.)

## ۹. مراحل اجرا (هر مرحله مستقل و قابل تست)

1. `IDomainEvent` + `AggregateRoot` + Dispatcher داخلی در Facility؛ رویدادهای Loans (`Transition`).
2. Handler رویداد ← `ChangeLog`؛ حذف فراخوانی دستی؛ مقایسهٔ خروجی ChangeLog با قبل در تست.
3. بقیهٔ Contextها (Companies، Employees، BasicInfo).
4. Outbox در Facility (+ Inbox)، Worker.
5. Identity: انتقال ابطال نشست Redis به Outbox؛ Integration Eventهای ✔.
6. Facility مصرف‌کنندهٔ `RolePermissionsChanged` برای ابطال کش.
7. Gateway.

ریسک اصلی: مرحلهٔ ۲ — اگر ترتیب/محتوای ChangeLog فرق کند، گزارش تغییرات (که بیزنس به آن تکیه دارد) عوض می‌شود؛ پس تست مقایسه‌ای قبل از حذف کد قدیمی الزامی است.

## ۱۰. وضعیت پیاده‌سازی (2026-10-23) — مرحلهٔ ۱ و ۲ برای **Loans، Companies، Employees و BasicInfo**

انجام شد: `IDomainEvent`/`DomainEvent`، `AggregateRoot` (پایهٔ `VersionedEntity` و `LoanBatch`؛ ستون جدید ندارد)، رویدادهای `Domain/Events/Loans`، `IDomainEventHandler<T>` در Contracts، Dispatcher داخل `FacilityPanelDbContext.SaveChangesAsync`، Handlerهای ChangeLog در `Application/Handler/ChangeLogs/EventHandlers`، ثبت خودکار Handlerها، و ۵ تست `LoanDomainEventTests`.

تفاوت با طرح بالا (آگاهانه):
- **رویداد داخلی پیش از ذخیره** پردازش می‌شود (نه بعد از آن)، چون ChangeLog باید در همان `SaveChanges` و همان تراکنش تغییر اصلی بنویسد؛ پردازش بعد از ذخیره به `SaveChanges` دوم و از دست رفتن اتمیک بودن می‌انجامید. خطای Handler، Command را شکست می‌دهد (برخلاف الگوی Salmandan که فقط لاگ می‌کند).
- رویدادها به‌جای `OccurredAt` فیلد `At` و `By` (ثبت‌کننده) دارند، تا ChangeLog همان زمان/کاربر قبلی را بنویسد؛ ترتیب با `Sequence` حفظ می‌شود.
- `LoanRequestCreated` ساخته نشد (ChangeLog قدیمی فقط یک خلاصه برای کل دسته داشت ← `LoanBatchSubmitted`).
- Seed دادهٔ نمونه با `DomainEventsEnabled = false` اجرا می‌شود (خودش ChangeLog می‌سازد).

افزوده‌شده در همان روز: رویدادهای Companies (`CompanyRegistered|Updated|ContractCancelled|Deleted`، `MonthlyBalancesSet`، `BalanceDocumentsAttached|Removed`)، Employees (`PersonnelIntroduced|Edited|Decided|Deleted`، `PersonnelImportCompleted`) و BasicInfo (`SchemeSettingsChanged`، `ReasonCreated|Updated|Deactivated`) با Handlerهای ChangeLog در `Application/Handler/ChangeLogs/EventHandlers`. هر ۱۶ فراخوانی دستی `Log(...)` فرمان‌ها حذف شد؛ تست `ChangeLogEventParityTests` (۶ تست) یک‌ردیفی‌بودن و متن را می‌سنجد.

نکته‌های طراحی:
- `CompanyRegistered` خودِ Aggregate را همراه دارد، چون شناسهٔ شرکت جدید پیش از ذخیره ساخته نشده؛ این فقط برای رویداد داخلی است و **رویداد بیرونی (Outbox) باید فقط شناسه داشته باشد**.
- `Company.Update/Delete`، `Reason.Update/Deactivate` حالا `by, at` می‌گیرند. `SchemeSettings.Update` پارامتر اختیاری `by/at` دارد: Seed بدون آن‌ها رویداد نمی‌دهد.
- `Personnel.Create(..., raiseEvent: false)` برای بارگذاری گروهی (یک رویداد خلاصه به‌جای رویداد هر نفر).
- `Reason.Create` فکتوری برای افزودن توسط کاربر؛ سازندهٔ ساده برای Seed رویداد ندارد.
- `Log(...)` در `RestoreChangeCommandHandler` مانده (کد فعلاً Unreachable است چون بازگردانی ساخته نمی‌شود، Q16)؛ وقتی ساخته شد، رویداد `ChangeLogRestored` بگیرد.

مانده: Outbox/Inbox در Facility، Identity، Gateway.
