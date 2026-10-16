#!/usr/bin/env python3
"""
همهٔ فایل‌های *.md ریپو ← PDF (پوشهٔ pdf/ با همان ساختار پوشه‌ها).
 - HTML راست‌به‌چپ + چاپ با Edge/Chrome بدون‌رابط (حروف فارسی درست چسبیده می‌شوند).
 - مسیرهای `VERB /route` با نشان رنگی متد؛ زیر هر Flow جدول «ترتیب فراخوانی» با آدرس کامل (آدرس پایه + مسیر)،
   Command/Query و مجوز، از روی کنترلرها (همان منبع Docs/API-Catalog.md).
 - نمودار mermaid (Facility-ER) با mermaid@10.9.1 از CDN رندر می‌شود (نیاز به اینترنت هنگام ساخت).
اجرا از ریشهٔ ریپو:  python3 tools/build-pdfs.py [فایل.md ...]
نیاز: pip install markdown ؛ مرورگر Edge یا Chrome.
"""
import glob, html, importlib.util, os, re, subprocess, sys, tempfile
import markdown

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
os.chdir(ROOT)
OUT = 'pdf'
BROWSERS = [r'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe', r'C:\Program Files\Microsoft\Edge\Application\msedge.exe',
            r'C:\Program Files\Google\Chrome\Application\chrome.exe', '/usr/bin/google-chrome', '/usr/bin/chromium']
BROWSER = next((b for b in BROWSERS if os.path.exists(b)), None)

spec = importlib.util.spec_from_file_location('catalog', os.path.join('tools', 'generate-api-catalog.py'))
catalog = importlib.util.module_from_spec(spec); spec.loader.exec_module(catalog)

VERBS = 'GET|POST|PUT|DELETE|PATCH'
SERVICES = {  # آدرس پایه و کنترلرها
    'Identity': dict(base='http://localhost:5079', pattern='identityservice/Admin.Api/Controllers/*.cs'),
    'Facility': dict(base='http://localhost:5089', pattern='facilityservice/src/FacilityService.Api/Controllers/**/*Controller.cs'),
}
FLOW_DOCS = {'Docs/AdminPanel-Flows.md': 'Identity', 'facilityservice/docs/Facility-Flows.md': 'Facility'}

def norm(p):
    return re.sub(r'\{[^}]*\}', '{}', p.split('?')[0].strip().strip('/')).lower()

def load_routes():
    idx = {}
    for name, svc in SERVICES.items():
        for f in glob.glob(svc['pattern'], recursive=True):
            for verb, path, req, access, summary in catalog.parse(f):
                idx.setdefault((verb, norm(path)), (name, path, req, access, summary))
    return idx
ROUTES = load_routes()

def find(verb, path, prefer):
    hit = ROUTES.get((verb, norm(path)))
    return hit

# ───────────────────────── Flow: جدول ترتیب فراخوانی ─────────────────────────
SPAN = re.compile(r'`((?:%s)(?:\|(?:%s))*)\s+(/[^`\s]+)' % (VERBS, VERBS))

def flow_tables(text, own):
    parts = re.split(r'(?m)^(?=### )', text)
    out = [parts[0]]
    for sec in parts[1:]:
        calls, seen = [], set()
        for m in SPAN.finditer(sec):
            for v in m.group(1).split('|'):
                key = (v, m.group(2))
                if key in seen: continue
                seen.add(key); calls.append(key)
        if calls:
            rows = ['', '**ترتیب فراخوانی (آدرس کامل):**', '', '| # | متد | آدرس کامل | Command / Query | مجوز |', '|---|---|---|---|---|']
            for n, (v, path) in enumerate(calls, 1):
                hit = find(v, path, own)
                if hit:
                    svc, full, req, access, _ = hit
                    url = SERVICES[svc]['base'] + full
                    rows.append(f"| {n} | `{v}` | `{url}` | {('`' + req + '`') if req and req not in ('string', 'int', 'long', 'bool', 'Guid') else '—'} | {access or '—'} |")
                else:   # مسیر خارج از کنترلرها (مثل Internal) یا ناشناخته: علامت بزن
                    rows.append(f"| {n} | `{v}` | `{path}` | — | ⚠ در کنترلرها پیدا نشد |")
            sec = sec.rstrip('\n') + '\n' + '\n'.join(rows) + '\n\n'
        out.append(sec)
    return ''.join(out)

# ───────────────────────── Markdown → HTML ─────────────────────────
CSS = """
@page { size: A4; margin: 16mm 14mm }
*{box-sizing:border-box} html{font-size:12.5px}
body{font-family:"Vazirmatn","Segoe UI",Tahoma,Arial,sans-serif;direction:rtl;color:#0f172a;line-height:1.85;margin:0}
h1{font-size:22px;border-bottom:3px solid #c99a2e;padding-bottom:8px;margin:0 0 14px;color:#12304f}
h2{font-size:17px;margin:26px 0 8px;color:#12304f;border-right:5px solid #c99a2e;padding-right:10px;page-break-after:avoid}
h3{font-size:14.5px;margin:20px 0 6px;color:#1c4a73;page-break-after:avoid}h4{font-size:13px;margin:14px 0 4px}
p{margin:6px 0}a{color:#1c4a73;text-decoration:none}
code{font-family:Consolas,"Cascadia Mono",monospace;font-size:11px;background:#eef2f7;border-radius:4px;padding:1px 5px;direction:ltr;unicode-bidi:embed}
pre{direction:ltr;text-align:left;background:#0f172a;color:#e6ebf4;border-radius:8px;padding:10px 12px;overflow:hidden;white-space:pre-wrap;word-break:break-word;font-size:10.5px;line-height:1.55;page-break-inside:avoid}
pre code{background:none;color:inherit;padding:0;font-size:inherit}
table{width:100%;border-collapse:collapse;margin:10px 0;font-size:11.5px;page-break-inside:auto}
tr{page-break-inside:avoid}th,td{border:1px solid #d5dce6;padding:5px 8px;text-align:right;vertical-align:top}
thead th{background:#12304f;color:#fff;font-weight:700}tbody tr:nth-child(even){background:#f6f8fb}
td code,th code{white-space:normal;word-break:break-all}
table.calls{table-layout:fixed}table.calls th:nth-child(1){width:26px}table.calls th:nth-child(2){width:50px}table.calls th:nth-child(3){width:36%}table.calls td:nth-child(2) code{white-space:nowrap;word-break:normal}
blockquote{margin:8px 0;padding:6px 14px;border-right:4px solid #c99a2e;background:#fdf6e3;color:#4a3a10}
ul,ol{padding-right:22px;padding-left:0;margin:6px 0}li{margin:3px 0}
hr{border:0;border-top:1px solid #d5dce6;margin:16px 0}
.m{display:inline-block;min-width:46px;text-align:center;border-radius:5px;padding:0 7px;font:700 10.5px Consolas,monospace;direction:ltr;margin-left:5px;vertical-align:1px;color:#fff}
.m.get{background:#0e7c4a}.m.post{background:#1d4f91}.m.put,.m.patch{background:#a35a07}.m.delete{background:#b91c1c}
code.route{background:#eef2f7;border:1px solid #d5dce6;font-weight:600}
@page diagram{size:A3 landscape;margin:10mm}
pre.mermaid,.mermaid{page:diagram;direction:ltr;text-align:center;margin:0;background:#fff;color:#0f172a;border:0;padding:0;overflow:visible;page-break-before:always;page-break-after:always}
.mermaid svg{width:100%!important;max-width:none!important;height:auto}
.foot{margin-top:28px;border-top:1px solid #d5dce6;padding-top:6px;color:#64748b;font-size:10px;direction:ltr;text-align:left}
"""

def badge_routes(h):
    def one(m):
        verbs, path = m.group(1), m.group(2)
        badges = ''.join(f'<span class="m {v.lower()}">{v}</span>' for v in verbs.split('|'))
        return f'{badges}<code class="route">{path}</code>'
    return re.sub(r'<code>((?:%s)(?:\|(?:%s))*) (/[^<]*)</code>' % (VERBS, VERBS), one, h)

def to_html(path, text, title):
    if path in FLOW_DOCS: text = flow_tables(text, FLOW_DOCS[path])
    text = re.sub(r'(?m)^```mermaid\n(.*?)\n```', lambda m: '<pre class="mermaid">' + html.escape(m.group(1)) + '</pre>', text, flags=re.S)
    body = markdown.markdown(text, extensions=['tables', 'fenced_code', 'sane_lists', 'attr_list'])
    body = badge_routes(body)
    body = re.sub(r'<table>(\s*<thead>\s*<tr>\s*<th>#</th>\s*<th>متد</th>)', lambda m: '<table class="calls">' + m.group(1), body)
    has_mermaid = 'class="mermaid"' in body
    script = ('<script src="https://cdn.jsdelivr.net/npm/mermaid@10.9.1/dist/mermaid.min.js"></script>'
              '<script>mermaid.initialize({startOnLoad:true,securityLevel:"loose",theme:"neutral",er:{useMaxWidth:true}});</script>') if has_mermaid else ''
    return (f'<!doctype html><html lang="fa" dir="rtl"><head><meta charset="utf-8"><title>{html.escape(title)}</title><style>{CSS}</style></head>'
            f'<body>{body}<div class="foot">{html.escape(path)}</div>{script}</body></html>')

def to_pdf(src_html, out_pdf, mermaid):
    os.makedirs(os.path.dirname(out_pdf) or '.', exist_ok=True)
    cmd = [BROWSER, '--headless=new', '--disable-gpu', '--no-pdf-header-footer', f'--print-to-pdf={os.path.abspath(out_pdf)}',
           '--virtual-time-budget=' + ('25000' if mermaid else '4000'), 'file:///' + os.path.abspath(src_html).replace('\\', '/')]
    r = subprocess.run(cmd, capture_output=True, text=True, timeout=180)
    return os.path.exists(out_pdf) and os.path.getsize(out_pdf) > 1000

def main():
    if not BROWSER: sys.exit('Edge/Chrome پیدا نشد.')
    files = [f for f in sys.argv[1:]] or subprocess.run(['git', 'ls-files', '*.md'], capture_output=True, text=True, encoding='utf-8').stdout.split()
    files = [f for f in files if f.endswith('.md') and 'node_modules' not in f]
    tmp = tempfile.mkdtemp(prefix='mdpdf_')
    ok = 0
    for f in files:
        text = open(f, encoding='utf-8-sig').read().replace('\r\n', '\n')
        title = (re.search(r'(?m)^#\s+(.*)$', text) or [None, os.path.basename(f)])[1]
        h = to_html(f, text, title)
        hp = os.path.join(tmp, f.replace('/', '_') + '.html')
        open(hp, 'w', encoding='utf-8').write(h)
        out = os.path.join(OUT, f[:-3] + '.pdf')
        good = to_pdf(hp, out, 'class="mermaid"' in h)
        ok += good
        print(('OK  ' if good else 'FAIL'), f, '->', out, f'{os.path.getsize(out) // 1024} KB' if good else '')
    print(f'{ok}/{len(files)} PDF در {OUT}/')

if __name__ == '__main__':
    main()
