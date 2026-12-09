# باقی‌مانده: پیامک به موبایل قبلی هنگام تغییر شماره (مورد ۸ بررسی لاگین)

وضعیت: کدِ کارهای ۱ تا ۸ نوشته شد (تست‌ها اضافه شد)؛ `dotnet test` باید قبل از merge روی CI/ماشین توسعه اجرا شود. انحراف از طرح: متن پیامک در `PanelUserOptions.MobileChangedTemplate` (بخش `PanelUsers`) است، نه `SmsOptions`، چون لایه Application به Infrastructure دسترسی ندارد؛ `{0}` = ۴ رقم آخر شمارهٔ جدید.
قواعد: فقط EF migration (اینجا لازم نیست)، `DateTime.Now`، تست‌ها سبز، یک PR روی v3.

## کارها (به ترتیب)
1. `Core.Domain/SecurityEvents/ESecurityEventType.cs`: مقدار `MobileChanged = 17` (۱۶ = OtpLocked در PR #82؛ ۱۸ و ۱۹ برای thread هشدار امنیتی).
2. `Core.Domain/PanelUsers/Events/PanelUserEvents.cs`: رکورد `MobileChanged(Guid PanelUserId, DateTime OccurredAt, string OldMobile)`.
3. `Core.Domain/PanelUsers/PanelUser.cs` متد `ChangeIdentity`: شماره قبلی را نگه دارد و فقط اگر عوض شد `_events.Raise(new MobileChanged(...))`.
4. `Core.ApplicationService/Services/PanelUsers/PanelUserService.cs` متد `Update` بعد از `ChangeIdentity`: `securityLog.AddAsync(ESecurityEventType.MobileChanged, true, user.Id, user.UserName.Value, "***قبلی -> ***جدید", ct)` (فقط ۴ رقم آخر).
5. `Core.Contracts/.../Authentication/Abstractions/ISmsSender.cs`: متد `Task<bool> SendNoticeAsync(string mobile, string message, CancellationToken ct)` (با thread «هشدار امنیتی» مشترک است؛ فقط یک نسخه نگه دارید) و پیاده‌سازی در `Infrastructure.Services/Sms/SmsSender.cs` و `Development/MockSmsSender.cs`.
6. `Sms/Options/SmsOptions.cs`: `MobileChangedTemplate` = «شماره موبایل حساب پنل شما به ***{0} تغییر کرد. اگر خبر ندارید فوراً با پشتیبانی تماس بگیرید.» (بدون نام کاربری).
7. Handler جدید `NotifyOldMobileOnChange` کنار `EndSessionsOnPanelUserChange.cs`: بعد از ذخیره، پیامک به شماره قبلی؛ در صورت خطا رویداد `MobileChanged` با success=false و دلیل «notice sms failed»؛ خطا تغییر شماره را برنمی‌گرداند.
8. تست‌ها: پیامک می‌رود؛ با تغییر فقط کد ملی نمی‌رود؛ خطای پیامک تغییر را برنمی‌گرداند؛ رویداد با شماره‌های ماسک‌شده. `tests/.../AuthenticationHarness.cs` و `DevelopmentMocksTests.cs` به `ISmsSender` وابسته‌اند و باید با متد جدید به‌روز شوند.

## فرانت
بدون تغییر API. فقط در لیست رویدادهای امنیتی نوع ۱۷ با برچسب «تغییر موبایل» اضافه شود.

## تصمیم باز (با مهسا)
قفل تغییر موبایل توسط خود کاربر (`allowSelf: true` در `Update`): فقط ادمین دیگر بتواند عوض کند؟ پیامک به شماره جدید هم؟
