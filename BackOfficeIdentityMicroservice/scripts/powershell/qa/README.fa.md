# تست QA از طریق Kong

همهٔ درخواست‌ها از `http://localhost:8000/gateway/<سرویس>/...` می‌روند، با ورود واقعی (کپچا از Redis، رمز، تغییر رمز موقت، کد پیامک `123456` در `Otp:TestMode`). فقط برای محیط تست محلی: کاربر، نقش، شعبه و Application می‌سازند و بخش‌های مخرب کانتینرها را stop/start یا عضویت‌ها را حذف می‌کنند.

| فایل | کار |
|------|-----|
| `QaGateway.Common.ps1` | کمک‌تابع‌ها (dot-source): ارسال با HttpClient، کوکی Secure دستی، ورود کامل، رعایت سقف‌های Kong، جمع کردن نتیجه‌ها در JSON |
| `Test-QAGateway.ps1` | حدود ۴۰۰ بررسی در بخش‌های `edge, auth, authz, permissions, roles, branches, applications, users, escalation, revocation, contracts, sample, paging, events, concurrency, envelope, access-review, idle, ratelimit` |
| `Test-QAResilience.ps1` | قطع SQL Server و Redis (docker stop/start) و رفتار سرویس‌ها |
| `Invoke-QAFullRun.ps1` | اجرای همه به ترتیب درست (همراه اسکریپت‌های موجود Kong، خروج روی دو نمونه، E2E قرارداد) و خلاصه |

## اجرا

```powershell
cd BackOfficeIdentityMicroservice
docker compose -f docker-compose.yml -f docker-compose.two-instances.yml up -d --build   # دیتابیس تازه: panel.owner / Change1234
cd scripts/powershell/qa
.\Invoke-QAFullRun.ps1 -OwnerNewPassword "Owner5678qa" -ResetKong              # بدون access review
.\Invoke-QAFullRun.ps1 -OwnerNewPassword "Owner5678qa" -ResetKong -Destructive  # access review هم (آخر از همه؛ همهٔ عضویت‌های تأییدنشده حذف می‌شوند)
.\Test-QAResilience.ps1 -OwnerPassword "Owner5678qa"
```

- فقط چند بخش: `.\Test-QAGateway.ps1 -OwnerPassword "Owner5678qa" -Sections auth,escalation`
- قفل ۳۰ دقیقه‌ای بعد از ۲۰ رمز اشتباه (حدود ۱۷ دقیقه): `-Sections auth -Slow`
- idle timeout: BackOfficeIdentity را با `Login__IdleTimeoutMinutes=1` اجرا کنید، بعد `-Sections idle -IdleMinutes 1`
- `-ResetKong` بین مجموعه‌ها Kong را restart می‌کند تا سقف ساعتی مراحل ورود (۶۰۰) پر نشود.
- هر `FAIL` یک یافته است؛ `INFO` فقط رفتار را ثبت می‌کند. خروجی هر بخش `qa-*.json` است.
- بعد از `-Destructive` عضویت‌های تأییدنشدهٔ کاربران QA حذف می‌شوند؛ panel.owner (بازکنندهٔ بازبینی) از F-03 به بعد نقشش را نگه می‌دارد. برای دادهٔ تمیز دیتابیس را از نو بسازید (`docker compose down -v`).
