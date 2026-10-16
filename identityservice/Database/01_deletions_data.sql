/* =====================================================================
   01 — حذفی‌ها (مرحلهٔ اول: فقط داده، بدون حذف ساختار)
   ---------------------------------------------------------------------
   در پروژهٔ DB-first که کد در حال اجراست، ستون یا جدولی که Entity هنوز
   به آن اشاره می‌کند نباید حذف شود؛ وگرنه EF در SELECT/INSERT خطا می‌دهد.
   پس حذف ساختاری در فایل 05 و «بعد از» استقرار کد جدید انجام می‌شود.
   اینجا فقط داده‌ای پاک می‌شود که نگه‌داشتنش خطر امنیتی است.

   ⚠ نام جدول‌ها از روی نام Entityها حدس زده شده؛ قبل از اجرا با دیتابیس تطبیق بده.
   ===================================================================== */

SET XACT_ABORT ON;
BEGIN TRAN;

/* 1) رمزهای ذخیره‌شده در لاگ تغییر رمز مشتری
      LastPassword / NewPassword نباید در هیچ لاگی بمانند (حتی هش).
      پیش‌نیاز: در کد، مقداردهی این دو فیلد در Handler تغییر رمز حذف شود. */
IF COL_LENGTH('dbo.ChangePasswordUserManagmentLog', 'LastPassword') IS NOT NULL
    EXEC sp_executesql N'UPDATE dbo.ChangePasswordUserManagmentLog
                          SET LastPassword = NULL
                          WHERE LastPassword IS NOT NULL;';

IF COL_LENGTH('dbo.ChangePasswordUserManagmentLog', 'NewPassword') IS NOT NULL
    EXEC sp_executesql N'UPDATE dbo.ChangePasswordUserManagmentLog
                          SET NewPassword = NULL
                          WHERE NewPassword IS NOT NULL;';

COMMIT;

/* بعد از اجرا: بکاپ‌های قبلی دیتابیس هم این رمزها را دارند؛
   سیاست نگهداری/پاک‌سازی بکاپ با تیم زیرساخت هماهنگ شود. */
