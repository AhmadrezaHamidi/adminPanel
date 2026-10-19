# پنل مدیریت — Identity + Facility

```
identityservice/   IdentityService.sln  — دقیقاً نسخهٔ خام (شاخهٔ identityservice-base)، بدون تغییرات پنل
facilityservice/   FacilityService.sln  — پنل تسهیلات (شرکت، پرسنل، وام، تأییدها، داشبورد)
frontend/          React — به هر دو سرویس وصل می‌شود
```
هر Solution جداگانه بیلد و اجرا می‌شود. راهنمای هر کدام در README همان پوشه است.

## اجرای کامل روی سیستم خودتان
> ⚠ `identityservice` به نسخهٔ خام برگشته است؛ بخش‌های Identity پنل در `Run-Local.ps1` (کاربران تست، `-DevIdentity`، تست‌های مجوز) دیگر کار نمی‌کنند.

`Run-Local.ps1` در ریشهٔ ریپو: clone/به‌روزرسانی شاخهٔ v2، ساخت دیتابیس تست Facility، درج دادهٔ تست (و کاربران `test.*` در Identity)،
اجرای همهٔ تست‌ها، بالا آوردن Admin.Api و Facility و فرانت، و تست دود. خلاصه در `local-run\summary.txt`.
```powershell
powershell -ExecutionPolicy Bypass -File .\Run-Local.ps1 -IdentityDb "<دیتابیس توسعهٔ Identity>"
```

### بدون OmidBank و بدون appsettings واقعی Identity (Docker)
```powershell
.\local-run\stop.ps1          # اگر اجرای قبلی باز است
git pull
powershell -ExecutionPolicy Bypass -File .\Run-Local.ps1 -DockerSql -SkipTests -DevIdentity
```
- SQL Server 2022 در Docker (`sa` / `Dev@Pass2026`، پورت 1433) + دیتابیس Facility و دادهٔ تست.
- Identity توسعه (`identityservice\tools\PanelBuildCheck\Admin.Api`) روی 5005 با دیتابیس جدای `IdentityPanel_Dev`؛
  در اولین اجرا جدول‌های پنل Base را می‌سازد، اسکریپت‌های 01b..05 را اجرا می‌کند و ۷ کاربر را می‌سازد.
- Facility روی 55454 و فرانت روی http://localhost:5173 (به هر دو وصل).
- تست سرتاسری: ورود با `manager` ← Facility فقط شرکت آلفا را برمی‌گرداند.

| کاربر (رمز = نام کاربری) | نقش |
|---|---|
| `admin` | ادمین |
| `digital` | شعبهٔ دیجیتال |
| `branch`، `branch2` | کاربر شعبه (150002، 150003) |
| `manager` | مدیر شرکت آلفا |
| `hr.alfa` | منابع انسانی آلفا |
| `manager3` | مدیر شرکت گاما |

و دادهٔ تست بیشتر (`08b` و `03`؛ رمز هم همان نام کاربری):

| کاربر | نقش |
|---|---|
| `branch3` | کاربر شعبهٔ تجریش (150004) + گروه «تیم اعتبارات شعب» |
| `branch.bazar2` | کاربر شعبهٔ بازار + همان گروه؛ «لغو قرارداد» از او گرفته شده |
| `manager.delta`، `hr.delta` | مدیر و منابع انسانی شرکت دلتا؛ «ثبت وام» از `hr.delta` گرفته شده |
| `manager.zeta`، `hr.zeta` | مدیر و منابع انسانی شرکت زتا؛ `manager.zeta` «مشاهدهٔ شرکت‌ها» را جدا دارد |
| `secretary.alfa` | منشی شرکت آلفا (نقش تازه: منابع انسانی بدون حذف پرسنل و ثبت وام، با داشبورد) |
| `hr.gamma` | منابع انسانی گاما |
| `digital2` | شعبهٔ دیجیتال دوم + گروه «گزارش ستاد» |
| `auditor` | ناظر ستاد (فقط مشاهده، سراسری) |
| `branch.old` | غیرفعال (ورود ممکن نیست) |

اگر Admin.Api بالا نیامد: `Get-Content local-run\admin-api.log -Tail 30`
