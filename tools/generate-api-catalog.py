#!/usr/bin/env python3
"""Endpoint tables for Docs/API-Catalog.md, generated from controllers (run from repo root):  python3 tools/generate-api-catalog.py"""
import re, glob, sys

KEYS = {}
for f in ['identityservice/src/IdentityService.Domain/Authorization/AdminPermissionKeys.cs', 'facilityservice/src/FacilityService.Application/Authorization/FacilityPermissionKeys.cs']:
    for name, val in re.findall(r'public const string (\w+) = "([^"]+)"', open(f, encoding='utf-8').read()):
        KEYS.setdefault(name, val)

def keys(attr):
    names = re.findall(r'(?:AdminPermissionKeys|K)\.(\w+)', attr)
    return ', '.join(f'`{KEYS.get(n, n)}`' for n in names)

def parse(path):
    src = open(path, encoding='utf-8').read()
    prefix = (re.search(r'^\[Route\("([^"]*)"\)\]', src, re.M) or [None, ''])[1]
    cls_attrs = src[:src.find(' class ')]
    cls_perm = re.search(r'\[(RequirePermission|RequireFacilityPermission)\(([^\]]*)\)\]', cls_attrs)
    cls_extra = 'API Key' if 'InternalApiKey' in cls_attrs else ''
    rows = []
    for block in re.split(r'\n(?=    \[Http)', src)[1:]:
        m = re.match(r'    \[Http(\w+)(?:\("([^"]*)"\))?\]', block)
        if not m: continue
        verb, route = m.group(1).upper(), m.group(2) or ''
        full = '/'.join(x for x in [prefix, route] if x)
        perm = re.search(r'\[(RequirePermission|RequireFacilityPermission|RequirePanelSession)(?:\(([^\]]*)\))?\]', block)
        if perm and perm.group(1) == 'RequirePanelSession': access = 'نشست معتبر'
        elif perm and perm.group(2): access = keys(perm.group(2))
        elif perm: access = 'نشست معتبر'
        elif cls_perm: access = keys(cls_perm.group(2))
        elif '[Anonymous]' in block or cls_extra: access = cls_extra or 'Anonymous'
        else: access = 'نشست معتبر'
        if cls_extra and access != cls_extra: access = cls_extra
        summary = (re.search(r'Summary = "([^"]*)"', block) or [None, ''])[1]
        sig = re.search(r'public async Task<IActionResult> \w+\(([^)]*)\)', block)
        req = ''
        if sig:
            t = re.search(r'\[From(?:Body|Query|Form)\] (\w+)', sig.group(1))
            if t: req = t.group(1)
        if not req:
            n = re.search(r'new (\w+(?:Query|Command))\b', block)
            req = n.group(1) if n else ''
        rows.append((verb, '/' + full.replace(':int', '').replace(':long', ''), req, access, summary))
    return rows

FACILITY_ORDER = ['BasicInfo', 'Companies', 'Personnel', 'Loans', 'Approvals', 'Dashboard', 'ChangeLogs', 'InternalCompanies']

def ordered(files):
    def rank(f):
        name = f.replace('\\', '/').split('/')[-1].replace('Controller.cs', '')
        return (FACILITY_ORDER.index(name) if name in FACILITY_ORDER else -1, f)
    return sorted(files, key=rank)

def table(pattern):
    out = ['| متد | مسیر | Command / Query | مجوز | شرح |', '|---|---|---|---|---|']
    for f in ordered(glob.glob(pattern, recursive=True)):
        for r in parse(f):
            out.append('| {} | `{}` | `{}` | {} | {} |'.format(r[0], r[1], r[2] or '—', r[3] or '—', r[4]))
    return '\n'.join(out), len(out) - 2

START, END = '<!-- generated:endpoints:start -->', '<!-- generated:endpoints:end -->'

def render():
    parts = []
    for title, pattern in [('Admin.Api (IdentityService)', 'identityservice/Admin.Api/Controllers/*.cs'), ('FacilityPanel.Api', 'facilityservice/src/FacilityService.Api/Controllers/**/*Controller.cs')]:
        t, n = table(pattern)
        parts.append(f'### {title} — {n} Endpoint\n\n{t}\n')
    return '\n'.join(parts)

if __name__ == '__main__':
    if '--write' in sys.argv:
        doc = 'Docs/API-Catalog.md'
        text = open(doc, encoding='utf-8').read()
        a, b = text.index(START) + len(START), text.index(END)
        open(doc, 'w', encoding='utf-8').write(text[:a] + '\n' + render() + text[b:])
        print('updated', doc)
    else:
        print(render())
