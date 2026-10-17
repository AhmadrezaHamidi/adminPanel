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
  در اولین اجرا اسکریپت‌های 02..06 و ۷ کاربر را خودش می‌سازد.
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

اگر Admin.Api بالا نیامد: `Get-Content local-run\admin-api.log -Tail 30`
