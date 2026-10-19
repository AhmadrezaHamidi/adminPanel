# پنل مدیریت — Identity + Facility

```
identityservice/   IdentityService.sln  (همان ساختار D:\Projects\Identity\identityservice) — ورود، کاربران، نقش‌ها، مجوزها
facilityservice/   FacilityService.sln  — پنل تسهیلات (شرکت، پرسنل، وام، تأییدها، داشبورد)
frontend/          React — به هر دو سرویس وصل می‌شود
```
هر Solution جداگانه بیلد و اجرا می‌شود. راهنمای هر کدام در README همان پوشه است.

## اجرای کامل روی سیستم خودتان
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

## اعمال تغییرات Identity روی پروژهٔ اصلی
**ساده‌ترین راه:** پوشهٔ `identity-changes/` فقط فایل‌های جدید و تغییرکردهٔ Identity نسبت به Base را با همان ساختار پروژه دارد.
روی `identity-changes\Apply.cmd` دوبار کلیک کنید: فایل‌ها همان‌جا جایگزین می‌شوند (با نسخهٔ پشتیبان). فهرست تغییرات: `identity-changes/CHANGES.md`.

روش پیشرفته (merge سه‌طرفه برای فایل‌هایی که خودتان هم عوض کرده‌اید):
`scripts/Apply-IdentityChanges.ps1` فایل‌های جدید و تغییرکردهٔ `identityservice` (از Base تا v2) را روی پروژهٔ واقعی شما می‌گذارد:
فایل جدید کپی می‌شود؛ فایلی که شما بعد از export عوض نکرده‌اید جایگزین می‌شود؛ فایلی که هر دو طرف عوض کرده‌اند سه‌طرفه merge می‌شود
(تداخل با `<<<<<<< yours`). پایان خط و BOM فایل‌های شما حفظ می‌شود و قبل از نوشتن از همه نسخهٔ پشتیبان گرفته می‌شود.
```powershell
# فقط گزارش (چیزی نوشته نمی‌شود)
powershell -ExecutionPolicy Bypass -File .\scripts\Apply-IdentityChanges.ps1 -Target "D:\Projects\Identity\identityservice"
# اعمال
powershell -ExecutionPolicy Bypass -File .\scripts\Apply-IdentityChanges.ps1 -Target "D:\Projects\Identity\identityservice" -Apply
```
**ساده‌ترین راه:** روی `scripts\Apply-IdentityChanges.cmd` دوبار کلیک کنید. مسیر پروژه را می‌پرسد، گزارش را نشان می‌دهد و قبل از نوشتن تأیید می‌گیرد.
(دوبار کلیک روی `.ps1` فقط Notepad را باز می‌کند.) نسخهٔ ZIP دانلودشده از GitHub هم کار می‌کند و git لازم نیست؛ فایل‌های لازم در `scripts\identity-package` هستند.
`-Target` می‌تواند هر پوشه‌ای داخل پروژه باشد (مثلاً `...\src\IdentityService.Infrastructure`)؛ ریشهٔ پروژه با `IdentityService.sln` پیدا می‌شود.
سند نحوهٔ ذخیرهٔ کاربران (ادمین، شعبه، شرکت، پرسنل): `identityservice/docs/User-Storage.pdf`.

اگر نسخهٔ قبلی v2 (با جدول‌های Permission جدا) را قبلاً گذاشته‌اید، همین اسکریپت فایل‌های آن را جایگزین یا حذف می‌کند (`REMOVE` در گزارش).
اگر پروژهٔ اصلی git است، اول commit کنید (یا یک branch جدید بسازید) تا بعد بتوانید diff را ببینید یا برگردانید.
