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
