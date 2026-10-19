/* =====================================================================
   01b — قبل از 02: ایندکس یکتای ایمیل
   ---------------------------------------------------------------------
   ستون Email اختیاری می‌شود (فرم «تعریف کاربر» سند ایمیل ندارد). ایندکس فعلی
   UK_PanelUser_Email (یکتا بین کاربران فعال) روی ستون است و تا برداشته نشود
   ALTER COLUMN ممکن نیست. 02 همان ایندکس را با همان نام دوباره می‌سازد،
   فقط شرط «Email IS NOT NULL» به فیلترش اضافه می‌شود (چند کاربر بدون ایمیل).
   هیچ ایندکس دیگری از Base برداشته نمی‌شود. idempotent.
   ===================================================================== */

IF EXISTS (SELECT 1 FROM sys.indexes
           WHERE object_id = OBJECT_ID('dbo.PanelUser') AND name = 'UK_PanelUser_Email'
             AND (filter_definition IS NULL OR filter_definition NOT LIKE '%Email%'))
    DROP INDEX UK_PanelUser_Email ON dbo.PanelUser;
GO
PRINT N'01b انجام شد.';
