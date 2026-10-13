"""
نقشهٔ دادهٔ Facility: Docs/Facility-ER.md (با نمودار mermaid) و Docs/Facility-ER.html.
اجرا از ریشهٔ ریپو:  python3 tools/generate-facility-er.py
بعد از تغییر مدل EF (Migration جدید) جدول‌های T و R همین فایل را به‌روز کن.
"""
import html, sys, os
if len(sys.argv) == 1:
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    sys.argv += [os.path.join(root, 'tools/facility-er/template.html'), os.path.join(root, 'Docs/Facility-ER.html'), os.path.join(root, 'Docs/Facility-ER.md')]
REG = "عکس فوری کاربر (JSON): شناسه، نام، کد کاربر، نام و کد شعبه"
VER = "نسخهٔ همزمانی؛ با هر تغییر +۱ (در API: rowVersion)"
G = {
 'base': ('اطلاعات پایه', 'صفحهٔ اول نمونهٔ پنل'),
 'company': ('شرکت', 'تب مدیریت شرکت‌ها'),
 'personnel': ('پرسنل', 'تب پرسنل شرکت'),
 'loan': ('وام', 'تخصیص وام و تأییدها'),
 'common': ('مشترک', 'فایل‌ها، دلایل و گزارش تغییرات'),
}
# (name, sqltype, key, nullable, desc)
T = [
 ('Schemes','base','طرح کلان','نگین میثاق، شجره طیبه، هم‌پیمان، …',[
  ('Id','int','PK','','شناسهٔ طرح (Identity)'),
  ('Code','nvarchar(30)','UK','','کد یکتا؛ مثلاً NEGIN'),
  ('Title','nvarchar(100)','','','نام طرح'),
  ('IsActive','bit','','','فعال/غیرفعال')]),
 ('SchemeSettings','base','اطلاعات پایهٔ طرح','همان فرم صفحهٔ اول نمونه (دکمهٔ «ذخیره تنظیمات پایه»)',[
  ('SchemeId','int','PK, FK','','شناسهٔ طرح (۱ به ۱ با Schemes)'),
  ('ContractTypes','varchar(50)','','','انواع عقد مجاز، JSON: [1,2]'),
  ('QardHasanRate','decimal(5,2)','','','نرخ قرض‌الحسنه (درصد) — bQarz؛ روی همهٔ طرح‌های قرض‌الحسنه'),
  ('MurabahaRates','varchar(200)','','','نرخ‌های مرابحه، JSON: [5,10,15,20,23]'),
  ('RepaymentTermsMonths','varchar(200)','','','مدت‌های بازپرداخت (ماه)، JSON'),
  ('SalaryFromSepahMultiplierYes','decimal(5,2)','','','ضریب دریافت حقوق از سپه — بله (۱٫۱)'),
  ('SalaryFromSepahMultiplierNo','decimal(5,2)','','','ضریب دریافت حقوق از سپه — خیر (۱)'),
  ('ContractDurationMonths','int','','','مدت قرارداد (ماه، ۱ تا ۱۲۰)'),
  ('GraceMonthsAfterExpiry','int','','','مهلت استفاده از مانده پس از انقضا (ماه)'),
  ('MaxPlansPerCompany','int','','','حداکثر طرح قابل انتخاب برای هر شرکت (۱ تا ۱۰)'),
  ('PersonnelIntroductionDelayMonths','int','','','مهلت مجاز شدن معرفی پرسنل پس از انعقاد (ماه)'),
  ('WaitingPeriodDays','int','','','دورهٔ انتظار معرفی به بانک (روز)'),
  ('DigitalApprovalEnabled','bit','','','مرحلهٔ تأیید شعبهٔ دیجیتال فعال است؟'),
  ('Version','int','','',VER)]),
 ('SchemePlans','base','طرح قابل انتخاب','هر ردیف «جدول درصد قابل استفاده»؛ ۳۰ طرح در نمونه',[
  ('Id','int','PK','','شناسهٔ طرح؛ بعد از ویرایش اطلاعات پایه ثابت می‌ماند'),
  ('SchemeId','int','FK, UK¹','','طرح کلان'),
  ('ContractType','tinyint','UK¹','','۱ قرض‌الحسنه، ۲ مرابحه'),
  ('Rate','decimal(5,2)','UK¹','','نرخ (درصد)'),
  ('TermMonths','int','UK¹','','مدت بازپرداخت (ماه)'),
  ('UsablePercent','decimal(5,2)','','','درصد قابل استفاده از مجموع میانگین'),
  ('IsActive','bit','','','ردیف حذف‌شده از جدول غیرفعال می‌شود، نه پاک')]),
 ('Companies','company','شرکت','شرکت طرف تفاهم‌نامه؛ حذف نرم',[
  ('Id','bigint','PK','','شناسهٔ شرکت (در Identity = ScopeId دامنهٔ شرکت)'),
  ('SchemeId','int','FK','','طرح کلان'),
  ('Name','nvarchar(100)','','','نام شرکت (فارسی، ۳ تا ۱۰۰)'),
  ('NationalId','varchar(11)','IX','','شناسهٔ ملی ۱۱ رقمی؛ بین شرکت‌های حذف‌نشده یکتا'),
  ('AgreementNumber','nvarchar(50)','','','شمارهٔ تفاهم‌نامه'),
  ('AccountNumber','varchar(24)','','','شمارهٔ حساب جاری (۸ تا ۲۴ رقم)'),
  ('ContractDate','date','','','تاریخ انعقاد قرارداد'),
  ('AccountOpeningDate','date','','','افتتاح حساب سپرده؛ روزِ ماهش = روز مجاز انتقال اعتبار'),
  ('SalaryFromSepah','bit','','','حقوق پرسنل از بانک سپه؟'),
  ('BranchCode','varchar(50)','IX','','شعبهٔ شرکت (دامنهٔ کاربر شعبه)'),
  ('Status','tinyint','','','۱ فعال، ۲ لغو قرارداد، ۳ منقضی، ۴ حذف‌شده'),
  ('Registrar','nvarchar(400)','','',REG),
  ('CreatedAt','datetime2','','','زمان ثبت'),
  ('AgreementFileId','bigint','FK','✓','فایل تفاهم‌نامه'),
  ('DeletedAt','datetime2','','✓','زمان حذف نرم'),
  ('DeleteDescription','nvarchar(500)','','✓','توضیح حذف'),
  ('BalancesVersion','int','','','نسخهٔ جدای جدول میانگین‌ها'),
  ('Version','int','','',VER)]),
 ('CompanyPlans','company','طرح‌های تفاهم‌نامه','جدول واسط شرکت ↔ طرح (چند به چند)',[
  ('CompanyId','bigint','PK, FK','','شرکت'),
  ('PlanId','int','PK, FK','','طرح')]),
 ('MonthlyBalances','company','میانگین موجودی ماهانه','۱۲ ماه سال جاری قرارداد (US-B4)',[
  ('CompanyId','bigint','PK, FK','','شرکت'),
  ('Month','varchar(7)','PK','','ماه شمسی، مثل 1405/07'),
  ('Amount','bigint','','','میانگین موجودی (ریال)'),
  ('EditedBy','nvarchar(400)','','',REG),
  ('EditedAt','datetime2','','','زمان ثبت/ویرایش')]),
 ('CompanyCancellations','company','لغو قرارداد','مدال لغو (US-B6)؛ حداکثر یکی برای هر شرکت',[
  ('CompanyId','bigint','PK, FK','','شرکت (۱ به ۰..۱)'),
  ('CancelDate','date','','','تاریخ لغو (۱۴۰۵/۰۱/۰۱ تا امروز)'),
  ('ReasonId','int','FK','','دلیل از فهرست (نوع ۱)'),
  ('ReasonTitle','nvarchar(100)','','','عنوان دلیل در لحظهٔ لغو'),
  ('Description','nvarchar(1000)','','','توضیح (۵ تا ۱۰۰۰)'),
  ('LetterFileId','bigint','FK','','فایل نامهٔ لغو (الزامی)'),
  ('CancelledBy','nvarchar(400)','','',REG),
  ('CancelledAt','datetime2','','','زمان ثبت لغو')]),
 ('BalanceDocuments','company','مستند میانگین موجودی','US-B5؛ حذف فقط ادمین',[
  ('Id','bigint','PK','','شناسه'),
  ('CompanyId','bigint','FK','','شرکت'),
  ('Month','varchar(7)','','✓','ماه مربوط (اختیاری)'),
  ('DocumentTypeId','int','FK','','نوع مستند (دلیل نوع ۶: بنکو، نامه، …)'),
  ('Description','nvarchar(500)','','✓','توضیح'),
  ('FileId','bigint','FK','','فایل')]),
 ('Personnel','personnel','پرسنل','افراد معرفی‌شدهٔ شرکت؛ قفل پس از استفاده در وام',[
  ('Id','bigint','PK','','شناسه'),
  ('CompanyId','bigint','FK','','شرکت'),
  ('Priority','int','','','اولویت تخصیص (۱ تا ۹۹۹)'),
  ('FullName','nvarchar(60)','','','نام و نام خانوادگی'),
  ('NationalCode','varchar(10)','IX','','کد ملی؛ در هر شرکت یکتا'),
  ('Mobile','varchar(11)','','','موبایل (۰۹…)'),
  ('PersonnelCode','varchar(20)','','','کد پرسنلی'),
  ('HireDate','date','','','تاریخ استخدام (آینده ممنوع)'),
  ('Status','tinyint','','','۱ در انتظار مدیر، ۲ تأییدشده، ۳ ردشده، ۴ حذف‌شده'),
  ('RejectReason','nvarchar(200)','','✓','علت رد'),
  ('CreatedAt','datetime2','','','زمان معرفی'),
  ('DecidedAt','datetime2','','✓','زمان تصمیم مدیر'),
  ('Registrar','nvarchar(400)','','',REG),
  ('ImportBatchId','bigint','FK','✓','اگر از فایل اکسل آمده'),
  ('DeleteDescription','nvarchar(500)','','✓','توضیح حذف'),
  ('DeleteFileId','bigint','FK','✓','فایل مستند حذف'),
  ('Version','int','','',VER)]),
 ('PersonnelHistory','personnel','تاریخچهٔ وضعیت پرسنل','US-E3: وضعیت‌ها با تاریخ و ساعت',[
  ('Id','bigint','PK','','شناسه'),
  ('PersonnelId','bigint','FK','','پرسنل'),
  ('From','tinyint','','✓','وضعیت قبلی'),
  ('To','tinyint','','','وضعیت جدید'),
  ('Reason','nvarchar(200)','','✓','دلیل'),
  ('Description','nvarchar(1000)','','✓','توضیح'),
  ('By','nvarchar(400)','','',REG),
  ('At','datetime2','','','زمان')]),
 ('PersonnelImports','personnel','بارگذاری گروهی پرسنل','نتیجهٔ هر فایل اکسل/CSV (US-E2)',[
  ('Id','bigint','PK','','شناسه'),
  ('CompanyId','bigint','FK','','شرکت'),
  ('FileName','nvarchar(260)','','','نام فایل'),
  ('TotalRows','int','','','تعداد ردیف'),
  ('Accepted','int','','','ثبت‌شده'),
  ('Rejected','int','','','ردشده'),
  ('ErrorsJson','nvarchar(max)','','','خطای هر ردیف: [{row, column, message}]'),
  ('Registrar','nvarchar(400)','','',REG),
  ('CreatedAt','datetime2','','','زمان')]),
 ('LoanBatches','loan','ثبت تخصیص وام','چند درخواست هم‌طرح که با هم ثبت شدند (US-D3)',[
  ('Id','bigint','PK','','شناسهٔ ثبت'),
  ('CompanyId','bigint','FK','','شرکت'),
  ('BranchCode','varchar(50)','','','کپی شعبهٔ شرکت'),
  ('PlanId','int','FK','','طرح'),
  ('Mode','tinyint','','','۱ مبلغ یکسان، ۲ مبلغ جدا برای هر نفر'),
  ('BaseDate','date','','','تاریخ مبنا (فقط یک ماه گذشته)'),
  ('Description','nvarchar(1000)','','✓','توضیح'),
  ('Registrar','nvarchar(400)','','',REG),
  ('CreatedAt','datetime2','','','زمان ثبت')]),
 ('LoanRequests','loan','درخواست وام','درخواست یک نفر؛ جریان تأیید چندمرحله‌ای',[
  ('Id','bigint','PK','','شناسهٔ درخواست'),
  ('BatchId','bigint','FK','','ثبت'),
  ('CompanyId','bigint','FK','','شرکت (کپی از ثبت)'),
  ('BranchCode','varchar(50)','IX','','کپی شعبهٔ شرکت، برای فیلتر دامنه بدون Join'),
  ('PersonnelId','bigint','FK','','پرسنل'),
  ('PlanId','int','FK','','طرح (کپی از ثبت)'),
  ('Amount','bigint','','','مبلغ (۱۰ میلیون تا ۴ میلیارد ریال)'),
  ('PaymentOrder','int','','','ترتیب پرداخت (پیش‌فرض اولویت پرسنل)'),
  ('CreatedAt','datetime2','','','زمان ثبت'),
  ('DecidedAt','datetime2','','✓','زمان آخرین تصمیم'),
  ('Status','tinyint','IX','','۱ انتظار مدیر، ۲ رد مدیر، ۳ انتظار اعتبارات، ۴ رد اعتبارات، ۵ انتظار دیجیتال، ۶ رد دیجیتال، ۷ تأییدشده، ۸ لغوشده'),
  ('PostStage','tinyint','','✓','پس از تأیید: ۱ تشکیل پرونده، ۲ دریافت از امید بانک، ۳ دریافت در شعبه، ۴ عدم اعطای غیرحضوری'),
  ('Description','nvarchar(1200)','','✓','دلیل و توضیح رد/لغو'),
  ('Registrar','nvarchar(400)','','',REG),
  ('Version','int','','',VER)]),
 ('LoanRequestHistory','loan','تاریخچهٔ تصمیم‌ها','قاعدهٔ ۵: تاریخ، تصمیم‌گیرنده، وضعیت قبلی و جدید',[
  ('Id','bigint','PK','','شناسه'),
  ('RequestId','bigint','FK','','درخواست'),
  ('From','tinyint','','✓','وضعیت قبلی'),
  ('To','tinyint','','','وضعیت جدید'),
  ('Stage','tinyint','','✓','مرحلهٔ پس از تأیید (اگر تغییر مرحله بوده)'),
  ('Reason','nvarchar(200)','','✓','دلیل'),
  ('Description','nvarchar(1000)','','✓','توضیح'),
  ('By','nvarchar(400)','','',REG),
  ('At','datetime2','','','زمان')]),
 ('LoanRequestDocuments','loan','پیوست تصمیم','مصوبه/سند پیوست تصمیم اعتبارات',[
  ('RequestId','bigint','PK, FK','','درخواست'),
  ('FileId','bigint','PK, FK','','فایل (یک فایل می‌تواند پیوست چند درخواست گروهی باشد)')]),
 ('Reasons','common','فهرست‌های داینامیک','دلایل و انواع مستند؛ حذف نرم',[
  ('Id','int','PK','','شناسه'),
  ('Type','tinyint','IX','','۱ لغو قرارداد، ۲ رد وام، ۳ عدم اعطای غیرحضوری، ۴ لغو درخواست، ۵ رد پرسنل، ۶ نوع مستند'),
  ('Title','nvarchar(100)','','','عنوان'),
  ('IsActive','bit','','','فعال'),
  ('SortOrder','int','','','ترتیب نمایش')]),
 ('Files','common','فایل','متادیتای فایل؛ محتوا در Minio',[
  ('Id','bigint','PK','','شناسه'),
  ('FileName','nvarchar(260)','','','نام اصلی'),
  ('ContentType','nvarchar(150)','','','نوع فایل'),
  ('Size','bigint','','','حجم (بایت)'),
  ('StorageKey','nvarchar(300)','','','کلید Minio: facility-panel/yyyy/MM/…'),
  ('UploadedAt','datetime2','','','زمان بارگذاری'),
  ('UploadedBy','nvarchar(150)','','','بارگذارکننده')]),
 ('ChangeLogs','common','گزارش تغییرات','US-A4: هر ثبت، ویرایش، لغو، حذف و تصمیم',[
  ('Id','bigint','PK','','شناسه'),
  ('At','datetime2','IX','','زمان'),
  ('UserId','int','','','کاربر پنل در Identity (بدون FK؛ سرویس دیگر)'),
  ('User','nvarchar(400)','','',REG),
  ('Category','tinyint','','','۱ شرکت، ۲ پرسنل، ۳ وام، ۴ کاربر'),
  ('Action','nvarchar(100)','','','عملیات'),
  ('Details','nvarchar(2000)','','','جزئیات'),
  ('Before','nvarchar(max)','','✓','مقدار قبلی (JSON)'),
  ('After','nvarchar(max)','','✓','مقدار جدید (JSON)'),
  ('CompanyId','bigint','FK','✓','شرکت؛ null = تغییر اطلاعات پایه'),
  ('BranchCode','varchar(50)','IX','✓','شعبهٔ شرکت (فیلتر دامنه)'),
  ('RestoreKind','varchar(50)','','✓','balances یا personnel-delete'),
  ('RestorePayload','nvarchar(max)','','✓','دادهٔ لازم برای بازگردانی'),
  ('RestoredAt','datetime2','','✓','زمان بازگردانی')]),
]
# (child, col, parent, card mermaid, card fa, required, ondelete, meaning)
R = [
 ('SchemeSettings','SchemeId','Schemes','Schemes ||--|| SchemeSettings','۱ : ۱','✓','Cascade','هر طرح یک فرم اطلاعات پایه'),
 ('SchemePlans','SchemeId','SchemeSettings','SchemeSettings ||--o{ SchemePlans','۱ : N','✓','Cascade','طرح‌های جدول درصد قابل استفاده'),
 ('Companies','SchemeId','Schemes','Schemes ||--o{ Companies','۱ : N','✓','Restrict','شرکت عضو یک طرح کلان است'),
 ('Companies','AgreementFileId','Files','Files |o--o{ Companies','۰..۱ : N','—','Restrict','فایل تفاهم‌نامه'),
 ('CompanyPlans','CompanyId','Companies','Companies ||--|{ CompanyPlans','۱ : N','✓','Cascade','طرح‌های تفاهم‌نامهٔ شرکت (۱ تا سقف)'),
 ('CompanyPlans','PlanId','SchemePlans','SchemePlans ||--o{ CompanyPlans','۱ : N','✓','Restrict','شرکت ↔ طرح: چند به چند'),
 ('MonthlyBalances','CompanyId','Companies','Companies ||--o{ MonthlyBalances','۱ : N','✓','Cascade','یک ردیف برای هر ماه'),
 ('CompanyCancellations','CompanyId','Companies','Companies ||--o| CompanyCancellations','۱ : ۰..۱','✓','Cascade','لغو قرارداد'),
 ('CompanyCancellations','ReasonId','Reasons','Reasons ||--o{ CompanyCancellations','۱ : N','✓','Restrict','دلیل لغو (نوع ۱)'),
 ('CompanyCancellations','LetterFileId','Files','Files ||--o{ CompanyCancellations','۱ : N','✓','Restrict','نامهٔ لغو'),
 ('BalanceDocuments','CompanyId','Companies','Companies ||--o{ BalanceDocuments','۱ : N','✓','Restrict','مستندات میانگین'),
 ('BalanceDocuments','DocumentTypeId','Reasons','Reasons ||--o{ BalanceDocuments','۱ : N','✓','Restrict','نوع مستند (نوع ۶)'),
 ('BalanceDocuments','FileId','Files','Files ||--o{ BalanceDocuments','۱ : N','✓','Restrict','فایل مستند'),
 ('Personnel','CompanyId','Companies','Companies ||--o{ Personnel','۱ : N','✓','Restrict','پرسنل شرکت'),
 ('Personnel','ImportBatchId','PersonnelImports','PersonnelImports |o--o{ Personnel','۰..۱ : N','—','Restrict','فردی که از فایل اکسل آمده'),
 ('Personnel','DeleteFileId','Files','Files |o--o{ Personnel','۰..۱ : N','—','Restrict','فایل مستند حذف'),
 ('PersonnelHistory','PersonnelId','Personnel','Personnel ||--|{ PersonnelHistory','۱ : N','✓','Cascade','تاریخچهٔ وضعیت'),
 ('PersonnelImports','CompanyId','Companies','Companies ||--o{ PersonnelImports','۱ : N','✓','Restrict','بارگذاری‌های گروهی'),
 ('LoanBatches','CompanyId','Companies','Companies ||--o{ LoanBatches','۱ : N','✓','Restrict','ثبت‌های تخصیص شرکت'),
 ('LoanBatches','PlanId','SchemePlans','SchemePlans ||--o{ LoanBatches','۱ : N','✓','Restrict','هر ثبت یک طرح'),
 ('LoanRequests','BatchId','LoanBatches','LoanBatches ||--|{ LoanRequests','۱ : N','✓','Cascade','یک درخواست برای هر نفر'),
 ('LoanRequests','PersonnelId','Personnel','Personnel ||--o{ LoanRequests','۱ : N','✓','Restrict','وام‌های یک نفر (حداکثر یک درخواست باز)'),
 ('LoanRequests','CompanyId','Companies','Companies ||--o{ LoanRequests','۱ : N','✓','Restrict','کپی شرکت ثبت'),
 ('LoanRequests','PlanId','SchemePlans','SchemePlans ||--o{ LoanRequests','۱ : N','✓','Restrict','کپی طرح ثبت'),
 ('LoanRequestHistory','RequestId','LoanRequests','LoanRequests ||--|{ LoanRequestHistory','۱ : N','✓','Cascade','تاریخچهٔ تصمیم‌ها'),
 ('LoanRequestDocuments','RequestId','LoanRequests','LoanRequests ||--o{ LoanRequestDocuments','۱ : N','✓','Cascade','پیوست‌های تصمیم'),
 ('LoanRequestDocuments','FileId','Files','Files ||--o{ LoanRequestDocuments','۱ : N','✓','Restrict','یک فایل برای چند درخواست گروهی'),
 ('ChangeLogs','CompanyId','Companies','Companies |o--o{ ChangeLogs','۰..۱ : N','—','Restrict','گزارش تغییرات شرکت'),
]
LOGICAL = [
 ('LoanRequests.BranchCode / ChangeLogs.BranchCode','Companies.BranchCode','کپی عمدی؛ شعبهٔ شرکت عوض نمی‌شود و فیلتر دامنهٔ شعبه بدون Join اعمال می‌شود.'),
 ('LoanRequests.CompanyId / PlanId','LoanBatches.CompanyId / PlanId','کپی از ثبت.'),
 ('ChangeLogs.UserId و همهٔ Registrar / By / EditedBy','PanelUser در Identity','سرویس دیگر؛ FK ندارد. کاربر به‌صورت عکس فوری در لحظهٔ عملیات ذخیره می‌شود.'),
 ('ScopeId دامنهٔ «شرکت» در Identity','Companies.Id','نقش‌های مدیر شرکت و منابع انسانی به همین شناسه محدود می‌شوند.'),
 ('ScopeId دامنهٔ «شعبه» در Identity','Companies.BranchCode','کاربر شعبه فقط شرکت‌های همین کد شعبه را می‌بیند.'),
 ('CompanyCancellations.ReasonTitle، PersonnelHistory.Reason، LoanRequestHistory.Reason','Reasons.Title','عنوان دلیل در لحظهٔ عملیات کپی می‌شود؛ دلیل‌ها فقط غیرفعال می‌شوند، پس سوابق قدیمی سالم می‌مانند.'),
]
RULES = [
 'هر نفر حداکثر یک درخواست باز دارد (وضعیت ۱، ۳ یا ۵).',
 'فردی که در درخواست وامِ لغونشده آمده، قابل ویرایش و حذف نیست.',
 'طرحی که درخواست فعال دارد، از تفاهم‌نامهٔ شرکت حذف نمی‌شود.',
 'شرکتی که درخواست تأییدشده دارد، حذف نمی‌شود.',
 '«اعتبار ایجادشده» و «مانده» ذخیره نمی‌شوند؛ هر بار از میانگین‌ها، طرح‌ها و درخواست‌های ردنشده محاسبه می‌شوند (CreditRules).',
 'تعداد طرح‌های هر شرکت بین ۱ و MaxPlansPerCompany است.',
]

def mtype(t):
    return t.split('(')[0].replace('nvarchar','string').replace('varchar','string').replace('datetime2','datetime').replace('tinyint','byte').replace('bigint','long').replace('bit','bool')
def mkey(k):
    ks=[]
    if 'PK' in k: ks.append('PK')
    if 'FK' in k: ks.append('FK')
    if 'UK' in k and 'PK' not in k: ks.append('UK')
    return ','.join(ks)
def mcomment(s):
    s=s.replace('"',"'")
    return s if len(s)<=48 else s[:46]+'…'

mer=['erDiagram']
for rel in R:
    mer.append(f'  {rel[3]} : "{rel[1]}"')
for name,g,fa,d,cols in T:
    mer.append(f'  {name} {{')
    for c in cols:
        k=mkey(c[2])
        mer.append(f'    {mtype(c[1])} {c[0]}{" "+k if k else ""} "{mcomment(c[4])}"')
    mer.append('  }')
mermaid='\n'.join(mer)

def esc(s): return html.escape(s)
nav=''.join(f'<a href="#{n}" class="chip g-{g}">{n}</a>' for n,g,_,_,_ in T)
cards=[]
for gk,(gfa,gdesc) in G.items():
    items=[t for t in T if t[1]==gk]
    out=[f'<section class="group" id="grp-{gk}"><h2><span class="dot g-{gk}"></span>{gfa}</h2><p class="lede">{gdesc}</p><div class="cards">']
    for name,g,fa,d,cols in items:
        incoming=[r for r in R if r[2]==name]; outgoing=[r for r in R if r[0]==name]
        rows=''.join(
            f'<tr><td class="f"><code>{c[0]}</code></td><td class="t"><code>{esc(c[1])}</code></td>'
            f'<td class="k">{"".join(f"<span class=\"key {kk.strip()[:2].lower()}\">{esc(kk.strip())}</span>" for kk in c[2].split(",") if kk.strip())}</td>'
            f'<td class="n">{"✓" if c[3] else ""}</td><td class="d">{esc(c[4])}</td></tr>' for c in cols)
        rel=''
        if outgoing: rel+='<p class="rel"><b>مرجع:</b> '+'، '.join(f'<code>{r[1]}</code> → <a href="#{r[2]}">{r[2]}</a>' for r in outgoing)+'</p>'
        if incoming: rel+='<p class="rel"><b>ارجاع‌دهنده:</b> '+'، '.join(f'<a href="#{r[0]}">{r[0]}</a>' for r in incoming)+'</p>'
        out.append(f'<article class="card" id="{name}"><header><h3 dir="ltr">{name}</h3><span class="fa">{fa}</span></header><p class="desc">{esc(d)}</p>'
                   f'<div class="tw"><table><thead><tr><th>فیلد</th><th>نوع SQL</th><th>کلید</th><th>Null</th><th>توضیح</th></tr></thead><tbody>{rows}</tbody></table></div>{rel}</article>')
    out.append('</div></section>')
    cards.append(''.join(out))

fk_rows=''.join(f'<tr><td><a href="#{r[0]}">{r[0]}</a>.<code>{r[1]}</code></td><td><a href="#{r[2]}">{r[2]}</a></td><td class="c">{r[4]}</td><td class="c">{r[5]}</td><td><span class="del {r[6].lower()}">{r[6]}</span></td><td>{esc(r[7])}</td></tr>' for r in R)
logical=''.join(f'<tr><td><code>{esc(a)}</code></td><td><code>{esc(b)}</code></td><td>{esc(c)}</td></tr>' for a,b,c in LOGICAL)
rules=''.join(f'<li>{esc(x)}</li>' for x in RULES)
ncols=sum(len(t[4]) for t in T)

page=open(sys.argv[1],encoding='utf-8').read()
page=(page.replace('{{MERMAID}}',esc(mermaid)).replace('{{NAV}}',nav).replace('{{CARDS}}',''.join(cards))
      .replace('{{FK}}',fk_rows).replace('{{LOGICAL}}',logical).replace('{{RULES}}',rules)
      .replace('{{NT}}',str(len(T))).replace('{{NC}}',str(ncols)).replace('{{NR}}',str(len(R))))
if 'Docs' in sys.argv[2]:
    # نسخهٔ ریپو مستقل باز می‌شود: اسکلت سند و کتابخانهٔ mermaid (نمایشگر Artifact خودش mermaid دارد)
    page = ('<!doctype html>\n<html lang="fa" dir="rtl">\n<head>\n<meta charset="utf-8">\n'
            '<meta name="viewport" content="width=device-width, initial-scale=1">\n'
            + page.replace('</style>', 'body{margin:0}\n</style>\n</head>\n<body>', 1)
            + '\n<script src="https://cdn.jsdelivr.net/npm/mermaid@11.4.1/dist/mermaid.min.js"></script>\n'
            '<script>mermaid.initialize({startOnLoad:true, theme: matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "default"});</script>\n'
            '</body>\n</html>\n')
open(sys.argv[2],'w',encoding='utf-8').write(page)
print(len(T),ncols,len(R))

# ── نسخهٔ Markdown برای Docs/ (GitHub نمودار mermaid را رندر می‌کند) ──
if len(sys.argv) > 3:
    md = ['# نقشهٔ دادهٔ پنل نگین میثاق (Facility)', '',
          f'همهٔ {len(T)} جدول سرویس Facility (اسکیمای `panel`) با {ncols} فیلد و {len(R)} کلید خارجی؛ برگرفته از مدل EF و Migration `InitialFacilityPanel`.',
          'نسخهٔ HTML همین سند: [`Facility-ER.html`](Facility-ER.html). تولید دوباره: `python3 tools/generate-facility-er.py`.', '',
          '**قراردادها:** مبلغ‌ها ریال؛ تاریخ‌ها میلادی ذخیره و شمسی نمایش؛ نرخ و درصد به درصد (۴ یعنی ۴٪). ستون‌های Registrar / By / EditedBy عکس فوری کاربر در لحظهٔ عملیات‌اند (JSON).', '',
          '## نمودار کامل (ER)', '', '```mermaid', mermaid, '```', '']
    for gk,(gfa,gdesc) in G.items():
        md += [f'## {gfa}', '', gdesc, '']
        for name,g,fa,d,cols in [t for t in T if t[1]==gk]:
            md += [f'### `{name}` — {fa}', '', d, '', '| فیلد | نوع SQL | کلید | Null | توضیح |', '|---|---|---|---|---|']
            md += [f'| `{c[0]}` | `{c[1]}` | {c[2]} | {c[3]} | {c[4].replace("|","/")} |' for c in cols]
            out=[r for r in R if r[0]==name]; inc=[r for r in R if r[2]==name]
            if out: md += ['', '**مرجع:** ' + '، '.join(f'`{r[1]}` → `{r[2]}`' for r in out)]
            if inc: md += ['', '**ارجاع‌دهنده:** ' + '، '.join(f'`{r[0]}`' for r in inc)]
            md += ['']
    md += ['## همهٔ کلیدهای خارجی', '', '**Cascade**: فرزند با والد حذف می‌شود. **Restrict**: والد تا فرزند دارد حذف نمی‌شود (شرکت و پرسنل حذف نرم می‌شوند).', '',
           '| ستون فرزند | جدول والد | نسبت | اجباری | حذف | معنی |', '|---|---|---|---|---|---|']
    md += [f'| `{r[0]}.{r[1]}` | `{r[2]}` | {r[4]} | {r[5]} | {r[6]} | {r[7]} |' for r in R]
    md += ['', '## رابطه‌های بدون کلید خارجی', '', '| ستون | به | چرا |', '|---|---|---|']
    md += [f'| `{a}` | `{b}` | {c} |' for a,b,c in LOGICAL]
    md += ['', '## قواعدی که در Domain کنترل می‌شوند', ''] + [f'- {x}' for x in RULES] + ['']
    open(sys.argv[3],'w',encoding='utf-8').write('\n'.join(md))
