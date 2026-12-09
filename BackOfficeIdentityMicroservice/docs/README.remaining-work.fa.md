# کارهای باقی‌مانده (ورود با کد پیامکی و رمز موقت)

وضعیت: PR #88 (`feature/otp-before-password-change` به `v3`) کامل است و تست‌ها سبزند (378 واحد، 150 یکپارچه). بعد از review و merge، این‌ها می‌مانند.

1. **PR #82** (`feature/otp-per-user-limits`، سقف OTP برای هر کاربر) را روی v3 جدید rebase کنید. روی v3 قدیمی ساخته شده و با #88 تداخل دارد.
   - فایل: `AuthenticationService.cs`، `AuthenticationController.cs`، `LoginResponse.cs`.
   - در `ChangeTemporaryPassword` بررسی قفل OTP لازم نیست، چون آنجا پیامکی نمی‌رود.
   - صفر کردن شمارندهٔ OTP (`otp.Throttle.Reset`) از `VerifyOtp` به متد `OpenSessionAsync` برود تا هر دو مسیر ورود کامل آن را صفر کنند.
   - در `VerifyOtp`، کد درستِ رمز موقت (`PasswordChangeRequired`) هنوز ورود کامل نیست و شمارنده را صفر نکند.
2. **فرانت:** بعد از `login` همیشه صفحهٔ کد؛ اگر `login/otp` گفت `mustChangePassword=true`، فرم رمز جدید و `login/change-password` با همان `otpTracker`. شرح در `frontend-api-changes.fa.md`.
3. **مهلت تغییر رمز بعد از کد:** الان همان ۳۰ دقیقهٔ کل ورود است. اگر کوتاه‌تر می‌خواهید، یک ستون و یک migration لازم است.
4. اسکریپت‌های PowerShell (`Test-QAGateway.ps1`، `QaGateway.Common.ps1`، `New-PanelRolesAndUsers.ps1`، `Test-IdleTimeout.ps1`، `Test-LogoutTwoInstances.ps1`، `Test-FacilityContractsE2E.ps1`) با ترتیب جدید ویرایش شدند ولی روی سرور واقعی اجرا نشده‌اند. یک بار اجرا و درستی را بررسی کنید.
5. بقیهٔ کارهای امنیتی ورود: `docs/README.deploy.fa.md` بخش ۱۳.
