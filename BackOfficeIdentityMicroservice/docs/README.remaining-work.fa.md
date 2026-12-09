# کارهای باقی‌مانده (بازبینی امنیتی لاگین)

## انجام شد: مورد ۱۲، step-up (این PR)
- `POST api/v1/authentication/step-up` با `{ "password" }` رمز را چک می‌کند و `PanelSession.StepUpUntil` را برای `Login:StepUpMinutes` (۵ دقیقه) می‌گذارد.
- `[RequireStepUp]` (فیلتر `RequireStepUpFilter`، Order=1 بعد از `PanelAuthorize`) روی: ویرایش/تغییر نقش/غیرفعال/ریست رمز کاربر، ویرایش/غیرفعال نقش و مجوز.
- بدون step-up: 403 با کد `Session-StepUpRequired`. فرانت باید دیالوگ رمز نشان دهد، step-up بزند و همان درخواست را تکرار کند.
- `GET panel-access/me` فیلد `StepUpExpiresInSeconds` دارد. رمز اشتباه با `LoginThrottle` (کلید `stepup:{userId}`) شمرده می‌شود و در قفل، نشست بسته می‌شود.
- رویدادها: `StepUpSucceeded=17`، `StepUpFailed=18` (عدد ۱۶ برای PR #82 `OtpLocked` رزرو است).
- تست‌ها: `StepUpTests`؛ `ApiClient` در تست‌ها خودکار step-up می‌زند.

## باقی: مورد ۱۳، سیاست رمز (اولویت کم، شروع نشده)
فایل‌ها: `Core.Domain/PanelUsers/PlainPassword.cs` (همه مسیرها از `PlainPassword.Of` رد می‌شوند)، `PasswordOptions.cs`، `PasswordWeakException`، `DevelopmentDataSeeder.cs`، `appsettings.Development.json`.
1. حداقل ۱۲ کاراکتر (`Password:MinLength`)، برای همه کاربران.
2. رد رمز بیش از ۷۲ بایت UTF-8 (bcrypt بقیه را نادیده می‌گیرد؛ سقف ۶۴ کاراکتر می‌ماند).
3. لیست رمزهای رایج (فایل embedded حدود ۱۰۰۰ رمز؛ مقایسه بدون حساسیت به حروف، بعد از حذف رقم/نماد انتهایی و leet)، رد تکرار و توالی (`aaaa...`, `1234...`)، خطای جدید `PasswordBlockedException` با پیام جدا (از `scripts/GenerateMessages.cs`).
4. رمز `Change1234` در seed و حدود ۳۰ رمز ۱۰ حرفی در تست‌ها (`TestData`, `PanelUsersTests`, ...) باید ۱۲ حرفی شوند.
5. رمزهای فعلی کاربران دست نمی‌خورند؛ فرانت راهنمای «حداقل ۱۲» و پیام «رمز رایج» را نشان دهد.

## نکته‌های دیگر
- قبل از merge: rebase روی v3 (PR #82 هم `ESecurityEventType` را عوض می‌کند).
- Kong QA برای step-up اجرا نشده است.
