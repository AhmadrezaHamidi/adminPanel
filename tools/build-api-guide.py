#!/usr/bin/env python3
"""
راهنمای API (صفحهٔ /guide هر دو سرویس) را از روی Docs/*-Flows.md و کنترلرها می‌سازد.
خروجی: identityservice/Admin.Api/Swagger/guide.html و FacilityPanel.Api/Swagger/guide.html (EmbeddedResource؛ سرویس آن را روی /guide می‌دهد).
اجرا از ریشهٔ ریپو:  python3 tools/build-api-guide.py
"""
import glob, html, importlib.util, os, re

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
os.chdir(ROOT)
spec = importlib.util.spec_from_file_location('catalog', os.path.join('tools', 'generate-api-catalog.py'))
catalog = importlib.util.module_from_spec(spec); spec.loader.exec_module(catalog)

METHODS = ('GET', 'POST', 'PUT', 'DELETE', 'PATCH')
esc = html.escape

# ───────────────────────── مسیر کلی (ترتیب کار) ─────────────────────────
ADMIN_JOURNEY = [
    ('همه', 'ورود و بارگذاری پنل', 'کپچا ← ورود ← Me ← منو', ['F1', 'F2', 'F3']),
    ('ادمین', 'تعریف نقش و چک‌باکس مجوزها', 'ساخت نقش، ویرایش مجوزها، ماتریس، غیرفعال‌سازی', ['F4', 'F5', 'F5b', 'F6']),
    ('ادمین', 'تعریف کاربر', 'کاربر شعبه یا شرکت، با نقش و دامنه', ['F7', 'F8']),
    ('ادمین', 'ویرایش کاربر و دسترسی‌هایش', 'اطلاعات، نقش/دامنه، استثنای مجوز', ['F9', 'F10', 'F11']),
    ('ادمین', 'عملیات امنیتی', 'غیرفعال‌سازی، بازنشانی رمز، خروج اجباری', ['F12', 'F13']),
    ('شعبهٔ دیجیتال', 'مشاهدهٔ ماتریس و کاربران', 'فقط مشاهده', ['F14']),
    ('ادمین', 'گزارش تغییرات کاربران', 'لاگ امنیتی با فیلتر', ['F15']),
    ('سرویس', 'ارتباط با Facility', 'Facility مجوز هر درخواست را از Identity می‌گیرد', ['F16']),
]
FACILITY_JOURNEY = [
    ('ادمین', 'اطلاعات پایه طرح', 'پارامترها، نرخ‌ها، دلایل لغو/رد', ['G1']),
    ('کاربر شعبه / ادمین', 'ثبت شرکت', 'تفاهم‌نامه و طرح‌های شرکت', ['G2']),
    ('کاربر شعبه / ادمین', 'میانگین موجودی و مستندات', 'تعیین اعتبار هر ماه', ['G3']),
    ('کاربر شعبه / ادمین', 'لغو قرارداد (در صورت نیاز)', 'مدال با دلیل و نامه', ['G4']),
    ('منابع انسانی / مدیر شرکت', 'معرفی پرسنل', 'دستی یا با فایل اکسل', ['G5']),
    ('مدیر شرکت', 'تأیید افراد معرفی‌شده', 'تکی یا گروهی', ['G6']),
    ('منابع انسانی / مدیر شرکت', 'ثبت درخواست وام', 'بنر اعتبار ← هینت زنده ← ثبت', ['G7']),
    ('مدیر شرکت', 'تأیید درخواست وام', 'تأیید ← صف اعتبارات', ['G8']),
    ('کاربر شعبه / ادمین', 'تأیید اعتبارات', 'تأیید/رد گروهی، مرحلهٔ پس از تأیید، شعبهٔ دیجیتال (اختیاری)', ['G9']),
    ('همه (در دامنهٔ خود)', 'داشبورد و گزارش تغییرات', 'KPI، خروجی CSV، بازگردانی (ادمین)', ['G10', 'G11']),
]
LOAN_STATUS_PATH = [
    ('در انتظار تأیید مدیر شرکت', 'pending'), ('در انتظار تأیید اعتبارات', 'pending'),
    ('در انتظار شعبهٔ دیجیتال (اختیاری)', 'optional'), ('تأیید شده', 'ok'),
]

SERVICES = [
    dict(key='admin', title='Admin Panel API', subtitle='مدیریت کاربران، نقش‌ها و دسترسی (Identity)', flows='Docs/AdminPanel-Flows.md',
         controllers='identityservice/Admin.Api/Controllers/*.cs', out='identityservice/Admin.Api/Swagger/guide.html', journey=ADMIN_JOURNEY, other=('Facility', ':5089')),
    dict(key='facility', title='Facility Panel API', subtitle='تسهیلات سازمانی — طرح نگین میثاق', flows='facilityservice/docs/Facility-Flows.md',
         controllers='facilityservice/src/FacilityService.Api/Controllers/**/*Controller.cs', out='facilityservice/src/FacilityService.Api/Swagger/guide.html', journey=FACILITY_JOURNEY, other=('Identity', ':5079')),
]

# ───────────────────────── Markdown کوچک ─────────────────────────
def inline(t):
    t = esc(t)
    t = re.sub(r'`([^`]+)`', lambda m: f'<code>{m.group(1)}</code>', t)
    t = re.sub(r'\*\*([^*]+)\*\*', r'<strong>\1</strong>', t)
    return t

VERB_RE = re.compile(r'^(GET|POST|PUT|DELETE|PATCH)((?:\|(?:GET|POST|PUT|DELETE|PATCH))*)\s+(.*)$')

def step_html(text):
    """«`GET /path` ← توضیح» ← نشان متد + مسیر + توضیح."""
    m = re.match(r'^`([^`]+)`(.*)$', text.strip())
    if not m: return inline(text)
    code, rest = m.group(1), m.group(2)
    v = VERB_RE.match(code)
    if not v: return inline(text)
    verbs = [v.group(1)] + [x for x in v.group(2).split('|') if x]
    badges = ''.join(f'<span class="m {x.lower()}">{x}</span>' for x in verbs)
    desc = rest.strip()
    desc = re.sub(r'^(←|→|—|-)\s*', '', desc)
    extra = f'<span class="desc">{inline(desc)}</span>' if desc else ''
    return f'{badges}<code class="path">{esc(v.group(3))}</code>{extra}'

def render_md(lines):
    out, i = [], 0
    while i < len(lines):
        l = lines[i]
        if not l.strip(): i += 1; continue
        if l.startswith('```'):
            j = i + 1; buf = []
            while j < len(lines) and not lines[j].startswith('```'): buf.append(lines[j]); j += 1
            out.append(f'<pre dir="ltr"><code>{esc(chr(10).join(buf))}</code></pre>'); i = j + 1; continue
        if l.strip() == '---': i += 1; continue
        if l.startswith('|'):
            rows = []
            while i < len(lines) and lines[i].startswith('|'):
                rows.append([c.strip() for c in lines[i].strip().strip('|').split('|')]); i += 1
            head, body = rows[0], [r for r in rows[2:]] if len(rows) > 1 and set(''.join(rows[1])) <= set('-: ') else rows[1:]
            out.append('<div class="tbl"><table><thead><tr>' + ''.join(f'<th>{inline(c)}</th>' for c in head) + '</tr></thead><tbody>'
                       + ''.join('<tr>' + ''.join(f'<td>{inline(c)}</td>' for c in r) + '</tr>' for r in body) + '</tbody></table></div>')
            continue
        m = re.match(r'^(\d+)\.\s+(.*)$', l)
        if m:
            items = []
            while i < len(lines) and re.match(r'^\d+\.\s+', lines[i]):
                items.append(re.sub(r'^\d+\.\s+', '', lines[i])); i += 1
                while i < len(lines) and lines[i].startswith('   ') and lines[i].strip():   # ادامهٔ همان گام
                    items[-1] += ' ' + lines[i].strip(); i += 1
            out.append('<ol class="steps">' + ''.join(f'<li>{step_html(it)}</li>' for it in items) + '</ol>'); continue
        if l.lstrip().startswith('- '):
            items = []
            while i < len(lines) and lines[i].lstrip().startswith('- '):
                items.append(lines[i].lstrip()[2:]); i += 1
            out.append('<ul>' + ''.join(f'<li>{inline(it)}</li>' for it in items) + '</ul>'); continue
        buf = []
        while i < len(lines) and lines[i].strip() and not lines[i].startswith(('|', '```', '- ')) and not re.match(r'^\d+\.\s', lines[i]) and lines[i].strip() != '---':
            buf.append(lines[i].strip()); i += 1
        out.append(f'<p>{inline(" ".join(buf))}</p>')
    return '\n'.join(out)

def parse_flows(path):
    text = open(path, encoding='utf-8').read().replace('\r\n', '\n')
    parts = re.split(r'^###\s+', text, flags=re.M)
    intro = [l for l in parts[0].split('\n') if not l.startswith('## ')]
    flows = []
    for p in parts[1:]:
        head, _, body = p.partition('\n')
        m = re.match(r'^(\w+)\s+—\s+(.*)$', head.strip())
        fid, title = (m.group(1), m.group(2)) if m else (re.sub(r'\W+', '-', head), head.strip())
        flows.append(dict(id=fid, title=title, body=body.split('\n')))
    return intro, flows

# ───────────────────────── صفحه ─────────────────────────
CSS = """
:root{--bg:#f3f5f8;--s:#fff;--s2:#f8fafc;--line:#e2e8f0;--ink:#0f172a;--soft:#475569;--primary:#1c4a73;--accent:#c99a2e;--ring:#2f6fb3;
--get:#0e7c4a;--post:#1d4f91;--put:#92400e;--delete:#b91c1c;--getbg:#dcfce7;--postbg:#e0ecfb;--putbg:#fef3c7;--deletebg:#fee2e2;--code:#eef2f7}
@media(prefers-color-scheme:dark){:root{--bg:#0a111f;--s:#111a2b;--s2:#15203a;--line:#243049;--ink:#e6ebf4;--soft:#a9b6cb;--primary:#6fb0ec;--accent:#e0b04a;
--get:#6ee7a0;--post:#9cc7f5;--put:#fcd34d;--delete:#fca5a5;--getbg:#12301f;--postbg:#14284a;--putbg:#3b2d0a;--deletebg:#3f1515;--code:#1b2845}}
*{box-sizing:border-box}html{scroll-behavior:smooth;scroll-padding-top:76px}
body{margin:0;background:var(--bg);color:var(--ink);font:14px/1.75 Vazirmatn,"Segoe UI",Tahoma,sans-serif}
a{color:var(--primary)}code{font-family:ui-monospace,Consolas,monospace;font-size:12.5px;background:var(--code);padding:1px 6px;border-radius:5px;direction:ltr;unicode-bidi:embed}
header.top{position:sticky;top:0;z-index:20;display:flex;align-items:center;gap:14px;padding:12px 24px;background:color-mix(in srgb,var(--s) 92%,transparent);backdrop-filter:blur(8px);border-bottom:1px solid var(--line)}
header.top h1{margin:0;font-size:17px}header.top .sub{color:var(--soft);font-size:12.5px}header.top .sp{flex:1}
.btn{display:inline-flex;align-items:center;gap:6px;padding:7px 14px;border-radius:8px;border:1px solid var(--line);background:var(--s);color:var(--ink);text-decoration:none;font-weight:600;font-size:13px}
.btn.primary{background:var(--primary);border-color:var(--primary);color:#fff}@media(prefers-color-scheme:dark){.btn.primary{color:#0a111f}}
.layout{display:grid;grid-template-columns:260px minmax(0,1fr);gap:24px;max-width:1280px;margin:0 auto;padding:24px}
nav.toc{position:sticky;top:76px;align-self:start;max-height:calc(100vh - 100px);overflow:auto;background:var(--s);border:1px solid var(--line);border-radius:12px;padding:12px}
nav.toc h2{font-size:12px;color:var(--soft);margin:10px 8px 4px;letter-spacing:.02em}nav.toc a{display:block;padding:5px 10px;border-radius:7px;color:var(--ink);text-decoration:none;font-size:13px}
nav.toc a:hover{background:var(--s2)}nav.toc a.on{background:var(--s2);font-weight:700;box-shadow:inset -3px 0 var(--accent)}
nav.toc .id{display:inline-block;min-width:34px;color:var(--soft);font-size:11.5px;font-family:ui-monospace,Consolas,monospace;direction:ltr}
main section{background:var(--s);border:1px solid var(--line);border-radius:14px;padding:22px 24px;margin-bottom:18px}
main h2{font-size:17px;margin:0 0 14px}main h3{font-size:15px;margin:0 0 12px;display:flex;gap:10px;align-items:center}
.fid{font:700 12px ui-monospace,Consolas,monospace;background:var(--primary);color:#fff;border-radius:6px;padding:2px 9px;direction:ltr}@media(prefers-color-scheme:dark){.fid{color:#0a111f}}
.tbl{overflow:auto;border:1px solid var(--line);border-radius:10px;margin:10px 0}table{width:100%;border-collapse:collapse;font-size:13px}
th,td{padding:8px 12px;border-bottom:1px solid var(--line);text-align:right;vertical-align:top}thead th{background:var(--s2);font-size:12px;color:var(--soft)}tbody tr:last-child td{border-bottom:0}
ul{padding-inline-start:20px}pre{background:var(--code);border-radius:10px;padding:12px 14px;overflow:auto;font-size:12.5px}pre code{background:none;padding:0}
ol.steps{list-style:none;margin:6px 0;padding:0;counter-reset:s;display:grid;gap:0}
ol.steps li{counter-increment:s;position:relative;display:flex;flex-wrap:wrap;gap:8px;align-items:center;padding:9px 46px 9px 8px;border-bottom:1px dashed var(--line)}
ol.steps li:last-child{border-bottom:0}
ol.steps li::before{content:counter(s);position:absolute;inset-inline-start:auto;right:6px;top:50%;transform:translateY(-50%);width:26px;height:26px;border-radius:50%;background:var(--s2);border:1px solid var(--line);display:grid;place-items:center;font-size:12px;font-weight:700;color:var(--soft)}
.m{display:inline-block;min-width:54px;text-align:center;border-radius:6px;padding:1px 8px;font:700 11.5px ui-monospace,Consolas,monospace;direction:ltr}
.m.get{background:var(--getbg);color:var(--get)}.m.post{background:var(--postbg);color:var(--post)}.m.put,.m.patch{background:var(--putbg);color:var(--put)}.m.delete{background:var(--deletebg);color:var(--delete)}
code.path{background:transparent;font-size:13px;padding:0;cursor:pointer}.desc{color:var(--soft)}
.journey{display:grid;gap:0;counter-reset:j}
.jstep{display:grid;grid-template-columns:34px 1fr auto;gap:12px;align-items:start;padding:12px 0;border-bottom:1px solid var(--line);position:relative}
.jstep:last-child{border-bottom:0}.jnum{width:30px;height:30px;border-radius:50%;background:var(--primary);color:#fff;display:grid;place-items:center;font-weight:700;font-size:13px}
@media(prefers-color-scheme:dark){.jnum{color:#0a111f}}
.jtitle{font-weight:700}.jdesc{color:var(--soft);font-size:13px}.role{display:inline-block;font-size:11.5px;background:var(--s2);border:1px solid var(--line);border-radius:999px;padding:0 10px;margin-inline-start:8px;color:var(--soft);font-weight:500}
.jlinks{display:flex;gap:6px;flex-wrap:wrap}.jlinks a{font:700 12px ui-monospace,Consolas,monospace;background:var(--s2);border:1px solid var(--line);border-radius:6px;padding:1px 8px;text-decoration:none;direction:ltr}
.path-flow{display:flex;gap:6px;align-items:center;flex-wrap:wrap;margin:8px 0}.pf{border-radius:999px;padding:3px 14px;font-size:12.5px;font-weight:600;background:var(--putbg);color:var(--put)}.pf.ok{background:var(--getbg);color:var(--get)}.pf.optional{background:var(--s2);color:var(--soft);border:1px dashed var(--line)}.arrow{color:var(--soft)}
.tools{display:flex;gap:8px;flex-wrap:wrap;align-items:center;margin-bottom:12px}.tools input{flex:1;min-width:200px;padding:8px 12px;border:1px solid var(--line);border-radius:8px;background:var(--s);color:var(--ink);font:inherit}
.chip{cursor:pointer;border:1px solid var(--line);background:var(--s);color:var(--ink);border-radius:999px;padding:3px 12px;font:600 12px ui-monospace,Consolas,monospace}.chip.on{background:var(--primary);border-color:var(--primary);color:#fff}
@media(prefers-color-scheme:dark){.chip.on{color:#0a111f}}
.group{margin-top:16px}.group h4{margin:0 0 6px;font-size:13px;color:var(--soft)}.hide{display:none!important}
.toast{position:fixed;bottom:20px;inset-inline:0;margin:auto;width:max-content;background:var(--ink);color:var(--bg);padding:6px 16px;border-radius:999px;font-size:12.5px;opacity:0;transition:opacity .2s;pointer-events:none}.toast.show{opacity:1}
:focus-visible{outline:2px solid var(--ring);outline-offset:2px;border-radius:6px}
@media(max-width:900px){.layout{grid-template-columns:1fr;padding:14px}nav.toc{position:static;max-height:none}.jstep{grid-template-columns:34px 1fr}.jlinks{grid-column:2}}
@media print{header.top,nav.toc,.tools{display:none}.layout{display:block}main section{break-inside:avoid}}
@media(prefers-reduced-motion:reduce){*{transition:none!important;scroll-behavior:auto!important}}
"""

JS = """
const $=(s,r=document)=>r.querySelector(s),$$=(s,r=document)=>[...r.querySelectorAll(s)];
const toast=$('.toast');function say(t){toast.textContent=t;toast.classList.add('show');setTimeout(()=>toast.classList.remove('show'),1200)}
$$('code.path').forEach(c=>c.addEventListener('click',()=>{navigator.clipboard?.writeText(c.textContent).then(()=>say('مسیر کپی شد'),()=>{})}));
const q=$('#q'),chips=$$('.chip'),rows=$$('#eps tbody tr');let verb='';
function apply(){const t=(q.value||'').trim().toLowerCase();let n=0;rows.forEach(r=>{const ok=(!verb||r.dataset.verb===verb)&&(!t||r.textContent.toLowerCase().includes(t));r.classList.toggle('hide',!ok);if(ok)n++});
$$('.group').forEach(g=>g.classList.toggle('hide',!$$('tbody tr:not(.hide)',g).length));$('#count').textContent=n}
q.addEventListener('input',apply);chips.forEach(c=>c.addEventListener('click',()=>{verb=c.dataset.v===verb?'':c.dataset.v;chips.forEach(x=>x.classList.toggle('on',x.dataset.v===verb));apply()}));apply();
const links=$$('nav.toc a'),secs=links.map(a=>$(a.getAttribute('href'))).filter(Boolean);
const io=new IntersectionObserver(es=>{es.forEach(e=>{if(e.isIntersecting){links.forEach(a=>a.classList.toggle('on',a.getAttribute('href')==='#'+e.target.id))}})},{rootMargin:'-80px 0px -70% 0px'});secs.forEach(s=>io.observe(s));
"""

def build(svc):
    intro, flows = parse_flows(svc['flows'])
    rows_by_group = []
    for f in catalog.ordered(sorted(glob.glob(svc['controllers'], recursive=True))):
        r = catalog.parse(f)
        if r: rows_by_group.append((os.path.basename(f).replace('Controller.cs', '').replace('Api.cs', ''), r))
    total = sum(len(r) for _, r in rows_by_group)
    anchor = {f['id']: f for f in flows}

    toc = ['<h2>شروع</h2><a href="#rules">قواعد عمومی</a><a href="#journey">مسیر کلی (ترتیب کار)</a>']
    if svc['key'] == 'facility': toc.append('<a href="#status">مسیر وضعیت درخواست وام</a>')
    toc.append('<h2>Flowها</h2>')
    toc += [f'<a href="#{f["id"]}"><span class="id">{esc(f["id"])}</span>{esc(f["title"])}</a>' for f in flows]
    toc.append(f'<h2>مرجع</h2><a href="#endpoints">فهرست Endpointها ({total})</a>')

    journey = []
    for n, (role, title, desc, ids) in enumerate(svc['journey'], 1):
        links = ''.join(f'<a href="#{i}">{i}</a>' for i in ids if i in anchor)
        journey.append(f'<div class="jstep"><span class="jnum">{n}</span><div><div class="jtitle">{esc(title)}<span class="role">{esc(role)}</span></div><div class="jdesc">{esc(desc)}</div></div><div class="jlinks">{links}</div></div>')

    status = ''
    if svc['key'] == 'facility':
        flow = '<span class="arrow">←</span>'.join(f'<span class="pf {c}">{esc(t)}</span>' for t, c in LOAN_STATUS_PATH)
        status = ('<section id="status"><h2>مسیر وضعیت یک درخواست وام</h2>'
                  f'<div class="path-flow">{flow}</div>'
                  '<p>رد در هر مرحله (مدیر شرکت، اعتبارات، شعبهٔ دیجیتال) درخواست را می‌بندد؛ «لغو» فقط تا پیش از تأیید اعتبارات ممکن است. '
                  'مرحلهٔ دیجیتال فقط وقتی هست که ادمین در اطلاعات پایه فعالش کرده باشد. بعد از تأیید، «مرحلهٔ پس از تأیید» ثبت می‌شود (G9).</p></section>')

    flow_html = []
    for f in flows:
        flow_html.append(f'<section id="{esc(f["id"])}"><h3><span class="fid">{esc(f["id"])}</span>{esc(f["title"])}</h3>{render_md(f["body"])}</section>')

    groups = []
    for name, rows in rows_by_group:
        trs = ''.join(
            f'<tr data-verb="{v}"><td><span class="m {v.lower()}">{v}</span></td><td><code class="path">{esc(p)}</code></td>'
            f'<td>{inline(req) if req else "—"}</td><td>{access}</td><td>{esc(s) or "—"}</td></tr>'
            for v, p, req, access, s in rows)
        trs = trs.replace('<td>', '<td>', 1)
        groups.append(f'<div class="group"><h4>{esc(name)} — {len(rows)}</h4><div class="tbl"><table><thead><tr><th>متد</th><th>مسیر</th><th>Command / Query</th><th>مجوز</th><th>شرح</th></tr></thead><tbody>{trs}</tbody></table></div></div>')
    # access column contains markdown backticks → render
    groups = [re.sub(r'`([^`]+)`', r'<code>\1</code>', g) for g in groups]
    chips = ''.join(f'<button type="button" class="chip" data-v="{v}">{v}</button>' for v in METHODS[:4])

    return f'''<!doctype html><html lang="fa" dir="rtl"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>راهنمای {esc(svc["title"])}</title><style>{CSS}</style></head><body>
<header class="top"><div><h1>{esc(svc["title"])} — راهنما</h1><div class="sub">{esc(svc["subtitle"])}</div></div><div class="sp"></div>
<a class="btn primary" href="/swagger">Swagger (امتحان Endpointها)</a></header>
<div class="layout"><nav class="toc" aria-label="فهرست">{"".join(toc)}</nav><main>
<section id="rules"><h2>قواعد عمومی</h2>{render_md(intro)}</section>
<section id="journey"><h2>مسیر کلی — به چه ترتیبی کار می‌کنیم</h2><div class="journey">{"".join(journey)}</div></section>
{status}
{"".join(flow_html)}
<section id="endpoints"><h2>فهرست Endpointها <small class="desc">(<span id="count">{total}</span> از {total})</small></h2>
<div class="tools"><input id="q" type="search" placeholder="جستجو در مسیر، مجوز یا شرح…" aria-label="جستجو در Endpointها">{chips}</div>
<div id="eps">{"".join(groups)}</div></section>
</main></div><div class="toast" role="status" aria-live="polite"></div>
<script>{JS}</script></body></html>'''

def main():
    for svc in SERVICES:
        page = build(svc)
        # جدول‌ها در #eps با یک tbody → برای فیلتر، همهٔ جدول‌ها داخل #eps هستند
        os.makedirs(os.path.dirname(svc['out']), exist_ok=True)
        open(svc['out'], 'w', encoding='utf-8').write(page)
        print('written', svc['out'], f'{len(page)//1024} KB')

if __name__ == '__main__':
    main()
