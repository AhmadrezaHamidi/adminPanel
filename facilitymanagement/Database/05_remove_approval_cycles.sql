/* =====================================================================
   05_remove_approval_cycles.sql — دادهٔ موجود بعد از تصمیم ۲۰۲۶-۱۰-۲۱

   ۱) پرسنل چرخهٔ تأیید ندارد: هر فرد ثبت‌شده فعال (Status = 2) است.
      افرادی که «در انتظار تأیید مدیر شرکت» (1) مانده‌اند فعال می‌شوند.
      افراد «ردشده» (3) دست نمی‌خورند؛ ویرایش هر کدام در پنل آن فرد را فعال می‌کند.
   ۲) مرحلهٔ «تأیید شعبهٔ دیجیتال» حذف شد: درخواست‌هایی که بعد از تأیید اعتبارات
      «در انتظار تأیید شعبهٔ دیجیتال» (5) مانده‌اند «تأییدشده» (7) می‌شوند.
      ردشده‌های دیجیتال (6) همان‌طور می‌مانند (مبلغشان آزاد است).

   ساختار جدول عوض نمی‌شود (Migration لازم نیست). قابل اجرای چندباره.
   اول بخش «پیش‌نمایش» را جدا اجرا کنید و تعدادها را ببینید.
   ===================================================================== */
SET NOCOUNT ON;
SET XACT_ABORT ON;

/* ---------- پیش‌نمایش (بدون تغییر) ---------- */
SELECT N'پرسنل در انتظار تأیید ← فعال' AS Item, COUNT(*) AS Rows FROM panel.Personnel WHERE Status = 1
UNION ALL SELECT N'پرسنل ردشده (بدون تغییر)', COUNT(*) FROM panel.Personnel WHERE Status = 3
UNION ALL SELECT N'درخواست در انتظار شعبهٔ دیجیتال ← تأییدشده', COUNT(*) FROM panel.LoanRequests WHERE Status = 5
UNION ALL SELECT N'درخواست ردشده توسط دیجیتال (بدون تغییر)', COUNT(*) FROM panel.LoanRequests WHERE Status = 6;

/* ---------- تغییر ---------- */
BEGIN TRANSACTION;

UPDATE panel.Personnel SET Status = 2, Version = Version + 1 WHERE Status = 1;
PRINT CONCAT(N'پرسنل فعال‌شده: ', @@ROWCOUNT);

UPDATE panel.LoanRequests SET Status = 7, Version = Version + 1 WHERE Status = 5;
PRINT CONCAT(N'درخواست‌های تأییدشده: ', @@ROWCOUNT);

-- تنظیم بی‌استفادهٔ مرحلهٔ دیجیتال خاموش (ستون برای سازگاری می‌ماند)
UPDATE panel.SchemeSettings SET DigitalApprovalEnabled = 0 WHERE DigitalApprovalEnabled = 1;

COMMIT TRANSACTION;
PRINT N'05_remove_approval_cycles: انجام شد.';
