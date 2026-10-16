#!/usr/bin/env python3
"""
Docs/Database-Tables.md — همهٔ جدول‌های دو سرویس: دلیل ایجاد، فیلدها، روابط و آدرس سولوشن.
 - Facility: از facilityservice/docs/Facility-ER.md (ساخته‌شده از مدل EF؛ اول `dotnet run --project facilityservice/tools/FacilityErDoc`)
 - Identity: از دیتابیس زندهٔ IdentityDev روی .\\SQLEXPRESS (نیاز به sqlcmd)؛ توضیح فیلدها از همین فایل.
اجرا از ریشهٔ ریپو:  python3 tools/build-db-doc.py
"""
import os, re, subprocess, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
os.chdir(ROOT)
SERVER, DB = os.environ.get('IDENTITY_SQL_SERVER', r'.\SQLEXPRESS'), os.environ.get('IDENTITY_SQL_DB', 'IdentityDev')

# ───────────────────────── Identity: دلیل ایجاد و توضیح فیلدها ─────────────────────────
ID_TABLES = {
 'PanelUser': dict(
    title='کاربر پنل', origin='موجود (توسعه در 02 و 06)',
    reason='کاربران پنل مدیریت از کاربران بانکی جدا هستند. جدول موجود برای این پنل گسترش یافت: نام و کد کاربری و شعبه (ثبت‌کننده)، '
           '`PermissionVersion` تا هر تغییر دسترسی همهٔ نشست‌های کاربر را باطل کند، `RowVersion` برای ویرایش هم‌زمان، و زمان آخرین ورود.',
    cols={'Id': 'شناسهٔ کاربر پنل', 'PersonId': 'شخص حداقلی (Person)؛ تصمیم D3', 'UserName': 'نام کاربری یکتا (۴ تا ۳۰ حرف لاتین)',
          'PasswordHash': 'هش رمز (ذخیرهٔ رمز خام ممنوع)', 'Email': 'ایمیل (اختیاری؛ در فرم سند نیست)', 'IsActive': 'غیرفعال ← ورود و نشست‌ها بسته می‌شود',
          'CreationTime': 'زمان ساخت', 'FullName': 'نام و نام خانوادگی', 'UserCode': 'کد کاربری (یکتا، اختیاری)',
          'BranchCode': 'کد شعبهٔ کاربر (پروفایل و «ثبت‌کننده»؛ دامنهٔ دسترسی از PanelUserRole می‌آید)', 'BranchName': 'نام شعبه',
          'PermissionVersion': 'با هر تغییر نقش/مجوز +۱ می‌شود؛ نشست با نسخهٔ قدیمی 401 می‌گیرد',
          'LastPermissionChangeAt': 'زمان آخرین تغییر دسترسی', 'LastLoginAt': 'زمان آخرین ورود موفق', 'UpdatedAt': 'زمان آخرین ویرایش',
          'UpdatedByPanelUserId': 'ویرایش‌کننده', 'RowVersion': 'نسخهٔ هم‌زمانی (در API: rowVersion)'}),
 'Role': dict(
    title='نقش و گروه', origin='موجود (توسعه در 02)',
    reason='نقش‌ها (ادمین، شعبهٔ دیجیتال، کاربر شعبه، مدیر شرکت، منابع انسانی) و گروه‌ها در یک جدول با `Kind`. '
           '`AllowedScopeType` می‌گوید نقش را در کدام دامنه می‌شود داد (سراسری/شعبه/شرکت)؛ نقش سیستمی قابل غیرفعال‌سازی نیست.',
    cols={'Id': 'شناسهٔ نقش', 'Title': 'عنوان لاتین (یکتا به‌ازای Kind)', 'PersianTitle': 'عنوان فارسی', 'IsActive': 'فعال؟',
          'Description': 'توضیح', 'CreatedAt': 'زمان ساخت', 'CreatedByPanelUserId': 'سازنده', 'Kind': '۰ نقش، ۱ گروه',
          'AllowedScopeType': 'دامنهٔ مجاز انتساب: ۰ سراسری، ۱ شعبه، ۲ شرکت', 'IsSystem': 'نقش سیستمی (غیرقابل حذف/غیرفعال)',
          'UpdatedAt': 'زمان ویرایش', 'UpdatedByPanelUserId': 'ویرایش‌کننده', 'RowVersion': 'نسخهٔ هم‌زمانی'}),
 'PanelUserRole': dict(
    title='انتساب نقش به کاربر', origin='موجود (توسعه در 02)',
    reason='یک کاربر می‌تواند یک نقش را در چند دامنه داشته باشد (مثلاً دو شعبه)، پس انتساب «همراه دامنه» ذخیره می‌شود. '
           'ایندکس یکتای قدیمی (کاربر، نقش) برای همین حذف و به (کاربر، نقش، دامنه) تبدیل شد.',
    cols={'Id': 'شناسه', 'PanelUserId': 'کاربر', 'RoleId': 'نقش', 'ScopeType': '۰ سراسری، ۱ شعبه، ۲ شرکت',
          'ScopeId': 'کد شعبه یا شناسهٔ شرکت؛ برای سراسری خالی (CHECK)', 'CreatedAt': 'زمان انتساب', 'CreatedByPanelUserId': 'انتساب‌دهنده'}),
 'Permission': dict(
    title='کاتالوگ مجوزها', origin='جدید (03)',
    reason='مجوزها قبلاً از روی منو حدس زده می‌شدند. حالا هر دکمه/عملیات یک «کلید» مستقل از منو دارد (مثل `facility.companies.create`) '
           'تا دسترسی در سرور اعمال شود و فرانت دکمه را فقط با کلید نشان دهد. Facility و Identity هر دو از همین کاتالوگ می‌خوانند.',
    cols={'Id': 'شناسه', 'Key': 'کلید یکتا، حروف کوچک (مثلاً `admin.users.write`)', 'ServiceName': 'سرویس مالک: admin یا facility',
          'ParentId': 'والد در درخت چک‌باکس', 'Kind': '۰ گروه، ۱ مشاهده، ۲ عملیات', 'Title': 'عنوان فارسی', 'Description': 'توضیح',
          'SortOrder': 'ترتیب نمایش', 'IsActive': 'مجوز غیرفعال قابل انتخاب نیست', 'CreatedAt': 'زمان ساخت'}),
 'RolePermission': dict(
    title='مجوزهای نقش', origin='جدید (03)',
    reason='چک‌باکس‌های هر نقش (جایگزین RolePanelMenu). با تغییر آن، `PermissionVersion` همهٔ کاربران آن نقش بالا می‌رود.',
    cols={'Id': 'شناسه', 'RoleId': 'نقش', 'PermissionId': 'مجوز', 'CreatedAt': 'زمان', 'CreatedByPanelUserId': 'تغییردهنده'}),
 'PanelUserPermission': dict(
    title='استثنای مجوز کاربر', origin='جدید (03)',
    reason='گاهی یک کاربر باید یک دسترسی بیشتر یا کمتر از نقشش داشته باشد (US-A3). اینجا «اعطا» یا «سلب» دامنه‌دار ذخیره می‌شود؛ سلب بر نقش غلبه می‌کند.',
    cols={'Id': 'شناسه', 'PanelUserId': 'کاربر', 'PermissionId': 'مجوز', 'Effect': '۱ اعطا، ۲ سلب', 'ScopeType': '۰ سراسری، ۱ شعبه، ۲ شرکت',
          'ScopeId': 'کد شعبه/شناسهٔ شرکت؛ برای سراسری خالی', 'CreatedAt': 'زمان', 'CreatedByPanelUserId': 'ثبت‌کننده'}),
 'PanelMenu': dict(
    title='منوی پنل', origin='موجود (توسعه در 02)',
    reason='تب‌های پنل. حالا فقط برای نمایش است و هر منو با `RequiredPermissionId` به یک مجوز وصل می‌شود؛ `MainMenu` فقط منوهای مجاز کاربر را برمی‌گرداند.',
    cols={'Id': 'شناسه', 'ParentId': 'منوی والد', 'Title': 'عنوان فارسی', 'EnTitle': 'عنوان انگلیسی', 'Url': 'آدرس صفحه (مثلاً /companies)',
          'IconName': 'نام آیکون', 'ActionName': 'قدیمی', 'ControllerName': 'قدیمی', 'IsRootMenu': 'منوی ریشه؟', 'IsInternalMenu': 'منوی داخلی؟',
          'CreationTime': 'زمان ساخت', 'IsActive': 'فعال؟', 'Description': 'توضیح', 'RequiredPermissionId': 'مجوز لازم برای دیدن منو',
          'SortOrder': 'ترتیب نمایش'}),
 'RolePanelMenu': dict(
    title='نقش ← منو (قدیمی)', origin='موجود، جایگزین‌شده',
    reason='مدل قدیمی دسترسی بر پایهٔ منو. با `RolePermission` جایگزین شد و فقط برای سازگاری و Claimهای توکن باقی است.',
    cols={'Id': 'شناسه', 'RoleId': 'نقش', 'PanelMenuId': 'منو'}),
 'ActiveToken': dict(
    title='توکن‌های فعال', origin='موجود (توسعه در 02)',
    reason='نشست هر ورود. ستون‌های جدید نشست را به کاربر پنل و نسخهٔ مجوز او وصل می‌کنند تا «تغییر دسترسی ← 401 فوری»، «غیرفعال‌سازی» و «خروج اجباری» ممکن شود.',
    cols={'Id': 'شناسه', 'Token': 'توکن JWT', 'MobileNumber': 'موبایل (کاربران قدیمی)', 'DeviceInfo': 'اطلاعات دستگاه', 'Version': 'نسخهٔ برنامه',
          'Ip': 'آدرس IP', 'TimeStamp': 'زمان انقضا (میلی‌ثانیه یونیکس)', 'PanelUserId': 'کاربر پنل', 'SessionId': 'شناسهٔ نشست',
          'PermissionVersion': 'نسخهٔ مجوز هنگام ورود؛ ناهمخوان ← نشست باطل', 'RevokedAt': 'زمان ابطال', 'RevokeReason': 'علت ابطال (خروج، تغییر دسترسی، غیرفعال‌سازی…)'}),
 'PanelSecurityAuditLog': dict(
    title='لاگ امنیتی', origin='جدید (03)',
    reason='گزارش تغییرات کاربران و دسترسی‌ها (R10): ورود موفق/ناموفق، ساخت و ویرایش کاربر، تغییر نقش و مجوز، بازنشانی رمز. '
           'فقط INSERT (بدون ویرایش/حذف)، با JSON قبل و بعد.',
    cols={'Id': 'شناسه', 'EventId': 'شناسهٔ یکتای رویداد', 'Action': 'نوع رویداد (مثل `User.Created`، `Login.Succeeded`)',
          'ActorPanelUserId': 'انجام‌دهنده', 'TargetType': 'نوع هدف (PanelUser، Role…)', 'TargetId': 'شناسهٔ هدف',
          'BeforeJson': 'وضعیت قبل (JSON)', 'AfterJson': 'وضعیت بعد (JSON)', 'Ip': 'آدرس IP', 'UserAgent': 'مرورگر/کلاینت', 'CreatedAt': 'زمان رویداد'}),
 'OutboxMessage': dict(
    title='صف رویداد (Outbox)', origin='جدید (03)',
    reason='رویدادهای Identity (مثل تغییر دسترسی) برای مصرف سرویس‌های دیگر داخل همان تراکنش ذخیره می‌شوند. ⚠ Worker صف هنوز نوشته نشده.',
    cols={'Id': 'شناسه', 'EventId': 'شناسهٔ یکتای رویداد', 'Type': 'نوع رویداد', 'Payload': 'محتوا (JSON)', 'OccurredAt': 'زمان وقوع',
          'ProcessedAt': 'زمان پردازش (خالی = در انتظار)', 'Attempts': 'تعداد تلاش', 'LastError': 'آخرین خطا'}),
 'Person': dict(
    title='شخص', origin='موجود',
    reason='هویت حداقلی که هر کاربر پنل به آن وصل است (تصمیم D3: آیا کاربر پنل باید Person داشته باشد).',
    cols={'Id': 'شناسه', 'FirstName': 'نام', 'LastName': 'نام خانوادگی', 'MobileNumber': 'موبایل', 'CreationTime': 'زمان ساخت'}),
}
ID_ORDER = ['PanelUser', 'Role', 'PanelUserRole', 'Permission', 'RolePermission', 'PanelUserPermission', 'PanelMenu', 'RolePanelMenu', 'ActiveToken', 'PanelSecurityAuditLog', 'OutboxMessage', 'Person']

# ───────────────────────── Facility: دلیل ایجاد ─────────────────────────
FAC_REASON = {
 'Schemes': 'پنل برای چند طرح کلان (نگین میثاق، شجره طیبه، هم‌پیمان، …) ساخته شده؛ شرکت‌ها و تنظیمات زیر یک طرح قرار می‌گیرند.',
 'SchemeSettings': 'فرم «اطلاعات پایهٔ طرح» (US-A2): نرخ‌ها، ضریب حقوق سپه، مدت قرارداد، سقف طرح، مهلت‌ها. فرمول اعتبار و قواعد وام از اینجا می‌آید؛ نسخه‌دار تا ویرایش هم‌زمان ادمین‌ها رد شود.',
 'SchemePlans': '«جدول درصد قابل استفاده» (نوع عقد × نرخ × مدت)؛ ۳۰ طرح که شرکت از بین آن‌ها انتخاب می‌کند و اعتبار هر ماه از درصدشان محاسبه می‌شود.',
 'Companies': 'شرکت‌های طرف تفاهم‌نامه (US-B1..B6). دامنهٔ دسترسی کاربر شعبه با `BranchCode` و نقش‌های شرکت با `Id` اعمال می‌شود؛ حذف نرم تا ردپا بماند.',
 'CompanyPlans': 'هر شرکت چند طرح (تا سقف «حداکثر طرح هر شرکت») انتخاب می‌کند؛ رابطهٔ چند-به-چند شرکت ↔ طرح.',
 'MonthlyBalances': 'میانگین موجودی حساب جاری ۱۲ ماه سال جاری قرارداد (US-B4)؛ مبنای محاسبهٔ اعتبار هر ماه.',
 'CompanyCancellations': 'لغو قرارداد با مدال الزامی (تاریخ، دلیل، توضیح، نامه) — US-A5 و US-B6؛ برای هر شرکت حداکثر یکی.',
 'BalanceDocuments': 'مستندات پیوست میانگین موجودی (US-B5)؛ حذف فقط ادمین.',
 'Personnel': 'پرسنل معرفی‌شدهٔ شرکت (US-E1..E3، D1) با وضعیت تأیید مدیر شرکت؛ بعد از استفاده در وام قفل می‌شود.',
 'PersonnelHistory': 'تاریخچهٔ وضعیت هر فرد با علت رد (US-E3) تا منابع انسانی ببیند چرا رد شده و دوباره ارسال کند.',
 'PersonnelImports': 'نتیجهٔ هر فایل اکسل/CSV بارگذاری گروهی (US-E2) با خطای هر ردیف.',
 'LoanBatches': 'چند درخواست هم‌طرح که با هم ثبت شدند (US-D3)؛ برای افزودن/حذف عضو و لغو یکجا.',
 'LoanRequests': 'درخواست وام یک نفر؛ جریان چندمرحله‌ای: مدیر شرکت ← اعتبارات ← (اختیاری) شعبهٔ دیجیتال ← تأیید. دامنهٔ شعبه/شرکت روی آن اعمال می‌شود.',
 'LoanRequestHistory': 'تاریخچهٔ تصمیم‌های هر درخواست (چه کسی، چه زمانی، با چه دلیلی).',
 'LoanRequestDocuments': 'پیوست تصمیم (نامه یا مستند تأیید/رد) برای هر درخواست.',
 'Reasons': 'دلایل داینامیک (لغو قرارداد، رد، حذف پرسنل، نوع مستند، عدم اعطا…) که ادمین در «اطلاعات پایه» ویرایش می‌کند (US-A2)؛ حذف نرم.',
 'Files': 'فایل‌های آپلودی (تفاهم‌نامه، مستندات، نامه‌ها). خود فایل در Minio/دیسک است و اینجا فقط مشخصات و مسیر ذخیره می‌شود.',
 'ChangeLogs': 'گزارش تغییرات شرکت/پرسنل/وام برای ادمین و بازگردانی عملیات (US-A4، Q16)؛ فقط افزودنی.',
}

def first(text):
    """جملهٔ اول (نقطهٔ «..» در شناسهٔ داستان‌ها جمله را نمی‌شکند)."""
    return re.split(r'؛|\.\s|\.$', text)[0]

def sqlcmd(q):
    r = subprocess.run(['sqlcmd', '-S', SERVER, '-E', '-C', '-d', DB, '-h', '-1', '-W', '-s', '|', '-Q', 'SET NOCOUNT ON;' + q],
                       capture_output=True, text=True, encoding='utf-8')
    if r.returncode != 0: sys.exit('sqlcmd failed: ' + r.stdout + r.stderr)
    return [l.split('|') for l in r.stdout.strip().split('\n') if l.strip()]

def identity_schema():
    cols = sqlcmd("""SELECT t.name, c.column_id, c.name,
      ty.name+CASE WHEN ty.name IN ('nvarchar','varchar','varbinary') THEN '('+CASE c.max_length WHEN -1 THEN 'max' ELSE CAST(CASE WHEN ty.name='nvarchar' THEN c.max_length/2 ELSE c.max_length END AS varchar) END+')' ELSE '' END,
      c.is_nullable, c.is_identity, ISNULL(dc.definition,'')
      FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id JOIN sys.types ty ON ty.user_type_id=c.user_type_id
      LEFT JOIN sys.default_constraints dc ON dc.parent_object_id=c.object_id AND dc.parent_column_id=c.column_id ORDER BY t.name,c.column_id""")
    pks = {(r[0], r[1]) for r in sqlcmd("""SELECT t.name, c.name FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
      JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id JOIN sys.tables t ON t.object_id=i.object_id WHERE i.is_primary_key=1""")}
    fks = sqlcmd("""SELECT pt.name, pc.name, rt.name, rc.name, fk.delete_referential_action_desc FROM sys.foreign_key_columns fkc
      JOIN sys.foreign_keys fk ON fk.object_id=fkc.constraint_object_id JOIN sys.tables pt ON pt.object_id=fkc.parent_object_id
      JOIN sys.columns pc ON pc.object_id=fkc.parent_object_id AND pc.column_id=fkc.parent_column_id
      JOIN sys.tables rt ON rt.object_id=fkc.referenced_object_id JOIN sys.columns rc ON rc.object_id=fkc.referenced_object_id AND rc.column_id=fkc.referenced_column_id""")
    uniq = {(r[0], r[1]) for r in sqlcmd("""SELECT t.name, c.name FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
      JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id JOIN sys.tables t ON t.object_id=i.object_id
      WHERE i.is_unique=1 AND i.is_primary_key=0 AND ic.key_ordinal=1
      AND (SELECT COUNT(*) FROM sys.index_columns x WHERE x.object_id=i.object_id AND x.index_id=i.index_id AND x.is_included_column=0)=1""")}
    return cols, pks, fks, uniq

def id_section():
    cols, pks, fks, uniq = identity_schema()
    by = {}
    for t, _, n, ty, null, ident, default in cols: by.setdefault(t, []).append((n, ty, null == '1', ident == '1', default))
    fk_of = {(a, b): (c, d, e) for a, b, c, d, e in fks}
    out = []
    for t in ID_ORDER:
        info = ID_TABLES[t]
        if t not in by: continue
        out.append(f"### `{t}` — {info['title']}\n")
        out.append(f"**منشأ:** {info['origin']}\n")
        out.append(f"**دلیل ایجاد:** {info['reason']}\n")
        out.append('| فیلد | نوع SQL | کلید | Null | پیش‌فرض | توضیح |\n|---|---|---|---|---|---|')
        for n, ty, null, ident, default in by[t]:
            key = ', '.join(k for k in [('PK' if (t, n) in pks else ''), ('FK' if (t, n) in fk_of else ''), ('UQ' if (t, n) in uniq else '')] if k)
            d = default.replace('((', '').replace('))', '').replace('(', '').replace(')', '')
            out.append(f"| `{n}` | `{ty}` | {key} | {'✓' if null else ''} | {('Identity' if ident else d)} | {info['cols'].get(n, '')} |")
        refs = [f"`{a}` → `{fk_of[(t, a)][0]}.{fk_of[(t, a)][1]}`" + (' (Cascade)' if fk_of[(t, a)][2] == 'CASCADE' else '') for _, a, *_ in [(t, n) for n, *_ in by[t]] if (t, a) in fk_of]
        if refs: out.append('\n**کلید خارجی:** ' + '، '.join(refs))
        incoming = sorted({a for (a, b), v in fk_of.items() if v[0] == t})
        if incoming: out.append('\n**ارجاع‌دهنده:** ' + '، '.join(f'`{x}`' for x in incoming))
        out.append('')
    return '\n'.join(out), len(by), sum(len(v) for v in by.values())

def fac_sections():
    text = open('facilityservice/docs/Facility-ER.md', encoding='utf-8').read().replace('\r\n', '\n')
    start, end = text.index('\n## اطلاعات پایه'), text.index('\n## همهٔ کلیدهای خارجی')
    body = text[start:end]
    parts = re.split(r'\n(?=### `)', body)
    groups = []   # (گروه, [(name, section)])
    cur = None
    out, count, cols = [], 0, 0
    header = parts[0]
    pieces = re.split(r'\n(?=## |### `)', body)
    for p in pieces:
        p = p.strip('\n')
        if not p: continue
        if p.startswith('## '):
            out.append('\n' + p.replace('## ', '#### گروه: ', 1) + '\n'); continue
        m = re.match(r'### `(\w+)` — (.*)', p)
        if not m: continue
        name = m.group(1); count += 1
        lines = p.split('\n')
        orig = lines[2] if len(lines) > 2 and lines[2] and not lines[2].startswith('|') else ''
        rest = '\n'.join(lines[3:] if orig else lines[2:]).lstrip('\n')
        cols += rest.count('\n| `')
        out.append(f'### `{name}` — {m.group(2)}\n\n**دلیل ایجاد:** {FAC_REASON.get(name, orig)}\n' + (f'\n**خلاصه در مدل:** {orig}\n' if orig and FAC_REASON.get(name) else '') + '\n' + rest + '\n')
    return '\n'.join(out), count, cols

def main():
    idt, id_n, id_c = id_section()
    fac, fac_n, fac_c = fac_sections()
    head = f"""# جدول‌های دیتابیس — دلیل ایجاد، فیلدها و آدرس سولوشن

دو دیتابیس جدا: **Identity** (ورود، نقش، دسترسی؛ SQL Server، اسکیمای `dbo`) و **Facility** (شرکت، پرسنل، وام؛ اسکیمای `panel`).
جمعاً **{id_n + fac_n} جدول** و **{id_c + fac_c} فیلد**.
این سند با `python3 tools/build-db-doc.py` ساخته می‌شود (Facility از مدل EF، Identity از دیتابیس زندهٔ `IdentityDev`).

## ۱. آدرس سولوشن و اسکریپت هر سرویس

| | Identity (کاربر، نقش، دسترسی) | Facility (شرکت، پرسنل، وام) |
|---|---|---|
| **سولوشن** | [`identityservice/IdentityService.sln`](../identityservice/IdentityService.sln) (فقط Identity) — و `AdminPanel.sln` | [`facilityservice/FacilityService.sln`](../facilityservice/FacilityService.sln) (فقط Facility) — و `AdminPanel.sln` |
| پروژهٔ API | `identityservice/Admin.Api/Admin.Api.csproj` | `facilityservice/src/FacilityService.Api/FacilityService.Api.csproj` |
| لایهٔ داده | `identityservice/src/IdentityService.Domain` ، `identityservice/src/IdentityService.Infrastructure` (Configurations) | `facilityservice/src/FacilityService.Domain` ، `FacilityService.Infrastructure` (`Configuration/<Context>`) |
| ساخت جدول‌ها | اسکریپت‌های `identityservice/Database/02` → `03` → `04` → `05` → `06` (`01` در صورت نیاز، `07` اختیاری) | EF Migration: `facilityservice/src/FacilityService.Infrastructure/Migrations` |
| اسکریپت DBA | `identityservice/Database/*.sql` (idempotent) | `facilityservice/Database/facility_panel_migrations.sql` (idempotent) |
| دیتابیس محلی | SQL Server Express `.\\SQLEXPRESS` ← `IdentityDev` | SQLite `facility-panel.db` کنار API (یا SQL Server با `ConnectionStrings:FacilityPanel`) |
| سند ER از مدل | — | [`facilityservice/docs/Facility-ER.md`](../facilityservice/docs/Facility-ER.md) و `.html` |

ارتباط دو دیتابیس فقط با «کلید دامنه» است، نه کلید خارجی: `PanelUserRole.ScopeId` (نوع شعبه) = `Companies.BranchCode` و (نوع شرکت) = `Companies.Id`.
Facility مجوز را از Identity می‌پرسد (`POST Internal/Authorization/Resolve`)، پس دیتابیس Identity را مستقیم نمی‌خواند.

## ۲. فهرست جدول‌ها

| سرویس | جدول | دلیل ایجاد (خلاصه) |
|---|---|---|
"""
    for t in ID_ORDER:
        head += f"| Identity | `{t}` | {ID_TABLES[t]['title']} — {first(ID_TABLES[t]['reason']).replace(chr(96), '')} |\n"
    for t, r in FAC_REASON.items():
        head += f"| Facility | `{t}` | {first(r)} |\n"
    out = head + f"\n## ۳. Identity — جدول‌های `dbo` ({id_n} جدول)\n\n**منشأ:** «موجود» یعنی جدول از قبل در پروژهٔ identityservice بوده و برای پنل گسترش یافته؛ «جدید» یعنی برای پنل ساخته شده.\n"
    out += "نوع‌ها از دیتابیس محلی (ساخته‌شده با مدل EF و اسکریپت‌های 02..06) خوانده شده؛ در دیتابیس واقعی ممکن است طول ستون‌های موجود فرق کند.\n\n" + idt
    out += f"\n## ۴. Facility — جدول‌های `panel` ({fac_n} جدول)\n\nنمودار ER کامل، همهٔ کلیدهای خارجی و قواعد Domain: [`Facility-ER.md`](../facilityservice/docs/Facility-ER.md).\n" + fac
    open('Docs/Database-Tables.md', 'w', encoding='utf-8').write(out)
    print(f'Docs/Database-Tables.md — {id_n + fac_n} جدول، {id_c + fac_c} فیلد (Identity {id_n}/{id_c}، Facility {fac_n}/{fac_c})')

if __name__ == '__main__':
    main()
