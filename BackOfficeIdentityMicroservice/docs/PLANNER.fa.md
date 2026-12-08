# Planner دامنه BackOfficeIdentity

این فایل را Claude در هر اجرای زمان‌بندی‌شده می‌خواند، اولین کار باز (`[ ]`) را انجام می‌دهد و تیک می‌زند (`[x]`). هر کار یک commit جدا است.

## قواعد کار (از مهسا)
- تغییرات تا حد ممکن کم باشند و مصرف token کم بماند (بدون subagent، فقط فایل‌های لازم خوانده شوند).
- هر کار = کد + تست کنار آن. کد عمومی (template) باشد تا در پروژه‌های دیگر هم قابل استفاده باشد.
- تغییر schema فقط با EF Core migration، نه SQL. از `DateTime.Now` (از `TimeProvider.GetLocalNow`) استفاده شود.
- پیام‌های خطای جدید در کاتالوگ `scripts/GenerateMessages.cs` و در فایل‌های تولیدشده (resx، Designer و Exception) با همان فرمت اضافه شوند.
- شاخه: `feature/adminpanel-domain-template` (PR #50، base: `fix/adminpanel-domain-weaknesses`). هر کار روی همین شاخه commit و push می‌شود.
- dotnet در cloud نیست؛ کد با خواندن دقیق بررسی می‌شود و در پیام نهایی گفته می‌شود که کامپایل نشده است.
- بعد از هر اجرا یک پیام کوتاه فارسی به مهسا در ترد «QA review BackOfficeIdentity domain fixes» داده می‌شود.
- هیچ‌چیز merge نمی‌شود، مگر مهسا بگوید.
- **گام بررسی پیش از هر بخش (کم‌هزینه):** فقط فایل‌های نام‌برده در همان بخش و یک نمونه مشابه موجود (مثلاً `LoginThrottle` برای Entity، Configuration، Profile و Repository، و `20261130100000_InitialCreate` برای migration) با grep یا sed خوانده شوند؛ بعد کد نوشته شود. هر بخش حداکثر یک بار مرور پس از نوشتن داشته باشد.
- این فایل در repo هم هست: `BackOfficeIdentityMicroservice/docs/PLANNER.fa.md` (هر دو نسخه با هم به‌روز می‌شوند).

## وضعیت

### ۱. جدول، migration و API برای ApprovalRequest (حذف شد در 2026-12-01؛ پایین را ببینید)
- [x] **1.1 EF:** `ApprovalRequestEntity` + `ApprovalRequestEntityConfiguration` (schema `admin`، index یکتا روی `BusinessId`، index روی `(Status, ExpiresAt)`، `RowVersion`، طول‌ها از ثابت‌های Domain) + `ApprovalRequestEntityProfile` (ToDomain/ToEntity/Apply) + `DbSet` در `AppDbContext`.
- [x] **1.2 Migration:** `20261130130000_AddApprovalRequest` + به‌روزرسانی `AppDbContextModelSnapshot`.
- [x] **1.3 Repository:** `IApprovalRequestsCommandRepository` (Retrieve، Insert، Update، RetrievePendingDueAsync) و پیاده‌سازی EF.
- [x] **1.4 Application:** `ApprovalService` عمومی با `Submit`، `Approve`، `Reject`، `Cancel`، `Get` و `List`. اجرای عملیات بعد از تأیید با `IApprovalHandler` (کلید Operation → handler)، که handlerها با Scrutor ثبت می‌شوند. اولین handler `panel-user.reset-password` است. هر تصمیم یک SecurityEvent ثبت می‌کند (در صورت نیاز نوع جدید در انتهای enum).
- [x] **1.5 API:** `api/v1/approvals`: POST، GET، GET `{id}`، POST `{id}/approve`، POST `{id}/reject`، POST `{id}/cancel`، با کلیدهای دسترسی `admin.approvals.read` و `admin.approvals.decide` (+ seed دسترسی در migration).
- [x] **1.6 تست:** ApprovalService با NSubstitute (self-approval، اجرای handler فقط بعد از تأیید، Applied بعد از اجرای موفق، handler ناموجود) + نگاشت Entity ↔ Domain (round-trip).

### ۲. اعمال ValidityPeriod روی عضویت نقش‌ها
- [x] **2.1 Domain:** `PanelUserRole` فیلد اختیاری `ValidUntil` بگیرد. `Join(role, currentRoles, now, until?)` و `AssignRoles(..., until?)` اضافه شود؛ `ActiveRoleIdsAt(now)` فقط عضویت‌های منقضی‌نشده را بدهد. `ResolveScope` و بررسی دسترسی‌ها از عضویت‌های معتبر استفاده کنند.
- [x] **2.2 EF + migration:** ستون nullable `ValidUntil` روی جدول `PanelUserRole` (`AddRoleMembershipValidity`) + snapshot + mapping.
- [x] **2.3 Application/API:** فیلد اختیاری `ValidUntil` در درخواست‌های تغییر نقش کاربر و فرم نقش؛ query دسترسی (`PanelAccess/me` و Resolve) عضویت منقضی را حساب نکند.
- [x] **2.4 تست:** عضویت قبل و بعد از پایان، `ResolveScope` با عضویت منقضی، نگاشت.

### ۳. Domain Event و بازبینی دوره‌ای دسترسی
- [x] **3.1 Domain Event عمومی (template):** `IDomainEvent`، `IHasDomainEvents` و کلاس `DomainEvents` (لیست + `Raise` + `Clear`) در Domain/Common، بدون تغییر `AggregateRoot` کامن. PanelUser این رویدادها را raise کند: `PanelUserDeactivated`، `PanelUserSuspended`، `PanelUserLocked`، `PasswordChanged` و `RolesChanged`.
- [x] **3.2 Dispatch:** بعد از `SaveChanges` موفق، `EfCoreUnitOfWork` رویدادهای aggregateهای tracked را با MediatR (`INotification`) publish کند. یک handler بستن نشست‌ها را از `PanelSessionRevoker` صدا بزند. فراخوانی‌های مستقیم فعلی فعلاً بمانند (تغییر کم) و در PR توضیح داده شود.
- [x] **3.3 بازبینی دوره‌ای دسترسی:** Aggregate `AccessReview` (یک دوره: Open → Closed) با `AccessReviewItem` برای هر (کاربر، نقش): `Confirm` و `Revoke` توسط بازبین. آیتمی که تا مهلت تصمیم نگرفته، در `Close` خودکار Revoke شود. از `StateMachine` و `ValidityPeriod` استفاده شود.
- [x] **3.4 EF + migration + API** برای AccessReview (`api/v1/access-reviews`).
- [x] **3.5 Job‌ها:** یک `BackgroundService` ساده (یا Hangfire اگر در پروژه باشد) برای: منقضی کردن ApprovalRequestها (`ExpireIfDue`)، تعلیق کاربران بی‌فعالیت (`SuspendIfDormant`)، بستن بازبینی‌های سررسیده. فاصله‌ها از تنظیمات خوانده شوند.
- [x] **3.6 تست:** raise و clear رویدادها، dispatch بعد از save (و عدم dispatch در صورت خطا)، Confirm/Revoke/Close خودکار.

### ۴. تست‌ها و غنی‌سازی بیشتر
- [x] **4.1** تست نگاشت EF برای PanelUser با وضعیت‌های Suspended و Locked (عدد ۳ و ۴).
- [x] **4.2** وصل کردن `SegregationOfDutiesPolicy` به `AssignRoles`/`Join` در PanelUserService و RoleService (جفت‌ها از تنظیمات `Sod:Conflicts`) + تست.
- [x] **4.3** وصل کردن `PasswordPolicy` به Login (`RequirePasswordChangeIfExpired` در مرحله رمز، تنظیم `Password:MaxAgeDays`) + تست.
- [x] **4.4** تاریخچه رمز (۵ رمز آخر تکراری نباشد): جدول `PanelUserPasswordHistory` + migration + تست.
- [x] **4.5** به‌روزرسانی PDF قواعد کسب‌وکار (`domain-business.fa.pdf`) با بخش‌های جدید.

### ۵. Application (درخواست مهسا، 2026-12-01)
- [x] **5.1** جدول `Application` (کلید تجاری، `ApplicationName` یکتا، عنوان، فعال/غیرفعال) + Aggregate در Domain + EF + migration.
- [x] **5.2** هر کاربر پنل به یک Application تعلق دارد (`PanelUser.ApplicationId` اختیاری، ستون nullable + migration)؛ در ساخت/ویرایش کاربر و پاسخ‌ها و فیلتر لیست.
- [x] **5.3** API `api/v1/applications` (لیست، جزئیات، ساخت، ویرایش، فعال/غیرفعال) با کلیدهای `admin.applications.read` و `admin.applications.write` + تست Domain و نگاشت.

## گزارش اجراها
- 2026-11-30: PR #50 (template: StateMachine، ValidityPeriod، ApprovalRequest، چرخه عمر کاربر، PasswordPolicy، SoD) ساخته شد. اجرای بعدی حدود 2026-11-30 ساعت 08:42 به وقت لس‌آنجلس است.
- 2026-11-30 (اجرای زمان‌بندی‌شده): بخش ۱ کامل شد (۴ commit). نکته‌ها: رمز موقتِ بازنشانی در Payload ذخیره نمی‌شود و فقط یک‌بار در پاسخ Approve برمی‌گردد؛ اگر handler خطا بدهد، تأیید هم ذخیره نمی‌شود؛ کلیدهای دسترسی جدید در `PanelPermissionKeys.All` هستند (seeder محیط توسعه آن‌ها را می‌سازد) و seed با SQL در migration گذاشته نشد (قاعده: بدون SQL). Submit و Cancel با `admin.approvals.read` و Approve و Reject با `admin.approvals.decide`. کامپایل نشده است. بعدی: بخش ۲ (ValidityPeriod روی عضویت نقش).
- 2026-11-30: بخش ۲ کامل شد (۴ commit، migration `20261130140000_AddRoleMembershipValidity`). عضویت منقضی حذف نمی‌شود ولی دسترسی نمی‌دهد (Resolve، بررسی scope در فرم نقش و ChangeProfile)؛ Join دوباره تاریخ پایان را تمدید می‌کند. فیلدها: `ValidUntil` در تغییر نقش کاربر و `MembersValidUntil` در فرم نقش (برای اعضای تازه). کامپایل نشده است. بعدی: بخش ۳.
- 2026-11-30 (اجرای زمان‌بندی‌شده دوم): بخش ۳ کامل شد (۷ commit، migration `20261130150000_AddAccessReview`). رویدادها بعد از SaveChanges موفق با MediatR منتشر می‌شوند (repository کاربر aggregate را در `AggregateTracker` ثبت می‌کند؛ اگر save خطا بدهد چیزی منتشر نمی‌شود و خطای handler فقط log می‌شود). فراخوانی‌های مستقیم `PanelSessionRevoker` مانده‌اند و handler جدید فقط پشتیبان است. بستن بازبینی، عضویت‌های لغوشده را با `Leave` حذف می‌کند و رویداد `RolesChanged` نشست‌ها را می‌بندد. Job: `MaintenanceJob` در Host (تنظیمات `Maintenance`: Interval، DormantAfter، Enabled). کلیدهای دسترسی `admin.access-reviews.read/decide`. برای تست، بسته `Microsoft.EntityFrameworkCore.InMemory` به پروژه تست اضافه شد. کامپایل نشده است. بعدی: بخش ۴.
- 2026-12-01: بخش ۴ و ۵ کامل شد. SoD از `Sod:Conflicts` (جفت BusinessId نقش‌ها) در ساخت کاربر، تغییر نقش و فرم نقش؛ انقضای رمز از `Password:MaxAgeDays` در مرحله رمز ورود؛ تاریخچه رمز (migration `20261201090000_AddPasswordHistory`)؛ جدول Application و `PanelUser.ApplicationId` (migration `20261201100000_AddApplication`) با API `api/v1/applications` (کلیدهای `admin.applications.read/write`؛ در ویرایش کاربر، ApplicationId خالی یعنی بدون تغییر). PDF قواعد کسب‌وکار با بخش ۱۱ به‌روز شد. کامپایل نشده است. همه کارهای planner انجام شده‌اند.
- 2026-12-01: به خواست مهسا ApprovalRequest (Maker-Checker) کامل حذف شد (migration `20261201110000_DropApprovalRequest`). ادمین مستقیم کار می‌کند و هر کار غیر GET ادمین یک SecurityEvent از نوع `AdminAction` (۱۵) با انجام‌دهنده، مسیر، نتیجه و ورودی بدون رمز می‌سازد (`AdminActionAuditFilter`).
