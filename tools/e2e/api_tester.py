"""
End-to-end API tester for the panel (Identity Admin.Api + FacilityService.Api through the Vite proxy).

- Logs in as every development user (password = username, dev captcha value).
- Phase A: calls every read endpoint for every user and checks 2xx vs 403 against the user's own permissions.
- Phase B: runs the business flows (basic info, companies, balances, personnel, loans, approvals, users,
  cancellation, delete, logout) and traces every write: database snapshot before/after, row-level diff,
  plus assertions on what must have changed.
- Writes a Markdown report and a JSONL log of every request/response.

Usage:  python tools/e2e/api_tester.py --out <dir>
Needs:  the three dev servers running (5173 frontend proxy, 5079 Identity, 5089 Facility) and sqlcmd on PATH.
"""
import argparse, base64, datetime as dt, io, json, os, random, sqlite3, subprocess, sys, time, traceback

import requests

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
FAC_DB = os.path.join(ROOT, 'facilityservice', 'src', 'FacilityService.Api', 'facility-panel.db')
ID_SERVER, ID_DB = r'.\SQLEXPRESS', 'IdentityDev'
ID_TABLES = ['PanelUser', 'PanelUserRole', 'PanelUserPermission', 'PanelSecurityAuditLog', 'Role', 'RolePermission', 'Person']
USERS = ['admin', 'digital', 'branch', 'branch2', 'manager', 'manager3', 'hr.alfa']
ADMIN, FAC = '/api/admin', '/api/facility'
TODAY = dt.date.today().isoformat()
RUN = dt.datetime.now().strftime('%H%M%S')
FA_RUN = RUN.translate(str.maketrans('0123456789', '۰۱۲۳۴۵۶۷۸۹'))  # names accept Persian letters/digits only

# ───────────────────────────── logging / results ─────────────────────────────

LOG, CHECKS, TRACES = [], [], []


def check(flow, name, ok, detail=''):
    CHECKS.append({'flow': flow, 'name': name, 'ok': bool(ok), 'detail': str(detail)[:600]})
    return ok


def short(v, n=1500):
    s = v if isinstance(v, str) else json.dumps(v, ensure_ascii=False, default=str)
    return s if len(s) <= n else s[:n] + f' …(+{len(s) - n})'


class Client:
    def __init__(self, base, user):
        self.base, self.user, self.s = base, user, requests.Session()
        self.s.headers['X-Panel-Csrf'] = '1'  # هدر ضد CSRF؛ مثل فرانت
        self.me = None

    DIRECT = None  # {'/api/admin': 'http://localhost:5079', '/api/facility': 'http://localhost:5089'} when --direct

    def url(self, path):
        for prefix, target in (self.DIRECT or {}).items():
            if path.startswith(prefix):
                return target + path[len(prefix):]
        return self.base + path

    def call(self, method, path, json_body=None, data=None, files=None, label=None, raw=False):
        url = self.url(path)
        t = time.perf_counter()
        try:
            r = self.s.request(method, url, json=json_body, data=data, files=files, timeout=60)
        except requests.RequestException as e:
            LOG.append({'user': self.user, 'label': label, 'method': method, 'path': path, 'status': 0, 'error': str(e)})
            return 0, None, None
        ms = round((time.perf_counter() - t) * 1000)
        ctype = r.headers.get('content-type', '')
        body = None
        if 'json' in ctype:
            try:
                body = r.json()
            except ValueError:
                body = r.text
        elif not raw:
            body = r.text[:500]
        req = json_body if json_body is not None else ({k: v for k, v in (data.items() if isinstance(data, dict) else (data or []))} if data else None)
        if files:
            req = {'form': req, 'files': {k: (f[0], len(f[1])) for k, f in (files.items() if isinstance(files, dict) else files)}}
        LOG.append({'user': self.user, 'label': label, 'method': method, 'path': path, 'status': r.status_code, 'ms': ms,
                    'request': req, 'response': body if not raw else f'<{ctype} {len(r.content)} bytes>'})
        return r.status_code, body, r

    def data(self, body):
        return body.get('data') if isinstance(body, dict) and 'data' in body else body

    def ok(self, status, body):
        return 200 <= status < 300 and (not isinstance(body, dict) or body.get('isSuccess', True))

    def login(self, username=None, password=None):
        username = username or self.user
        st, cap, _ = self.call('GET', f'{ADMIN}/Authentication/Generate', label='captcha')
        cap = self.data(cap) or {}
        st, body, _ = self.call('POST', f'{ADMIN}/Authentication/Login', {
            'username': username, 'password': password or username,
            'captchaToken': cap.get('token', ''), 'captchaValue': cap.get('devValue', '')}, label='login')
        if not self.ok(st, body):
            return False
        st, me, _ = self.call('GET', f'{ADMIN}/Authentication/Me', label='me')
        self.me = self.data(me) if self.ok(st, me) else None
        return self.me is not None

    def perms(self):
        return {p['key'] for p in (self.me or {}).get('permissions', [])}


# ───────────────────────────── database snapshots ─────────────────────────────

def fac_snapshot():
    c = sqlite3.connect(f'file:{FAC_DB}?mode=ro', uri=True)
    c.row_factory = sqlite3.Row
    snap = {}
    for (t,) in c.execute("select name from sqlite_master where type='table' and name not like 'sqlite%' and name not like '__EF%'"):
        rows = {}
        for r in c.execute(f'select rowid as __rid, * from "{t}"'):
            d = dict(r)
            key = d.get('Id', d.pop('__rid'))
            d.pop('__rid', None)
            rows[key] = {k: (base64.b64encode(v).decode() if isinstance(v, bytes) else v) for k, v in d.items()}
        snap['fac.' + t] = rows
    c.close()
    return snap


def id_snapshot():
    snap = {}
    for t in ID_TABLES:
        # sqlcmd's console encoding mangles Persian text ("????"), so ship the JSON as hex of its UTF-16 bytes
        q = (f"SET NOCOUNT ON; SELECT CONVERT(varchar(max), CAST((SELECT * FROM dbo.[{t}] FOR JSON PATH, INCLUDE_NULL_VALUES) "
             f"AS varbinary(max)), 2)")
        out = subprocess.run(['sqlcmd', '-S', ID_SERVER, '-E', '-C', '-d', ID_DB, '-y', '0', '-Q', q], capture_output=True, timeout=60)
        if out.returncode != 0:
            raise RuntimeError(f'sqlcmd failed for {t}: {out.stderr.decode(errors="replace")}')
        hexs = ''.join(out.stdout.decode('ascii', 'replace').split())
        if hexs in ('', 'NULL'):
            hexs = ''
        txt = bytes.fromhex(hexs).decode('utf-16-le') if hexs else ''
        rows = json.loads(txt) if txt else []
        snap['id.' + t] = {r.get('Id', i): r for i, r in enumerate(rows)}
    return snap


def snapshot():
    s = fac_snapshot()
    s.update(id_snapshot())
    return s


IGNORE_COLS = {'RowVersion', 'LastLoginAt', 'ConcurrencyStamp'}


def diff(a, b):
    out = []
    for t in sorted(set(a) | set(b)):
        ra, rb = a.get(t, {}), b.get(t, {})
        for k in rb.keys() - ra.keys():
            out.append({'table': t, 'op': 'INSERT', 'key': k, 'row': rb[k]})
        for k in ra.keys() - rb.keys():
            out.append({'table': t, 'op': 'DELETE', 'key': k, 'row': ra[k]})
        for k in ra.keys() & rb.keys():
            ch = {c: [ra[k].get(c), rb[k].get(c)] for c in set(ra[k]) | set(rb[k]) if ra[k].get(c) != rb[k].get(c)}
            if ch:
                out.append({'table': t, 'op': 'UPDATE', 'key': k, 'changes': ch})
    return out


def traced(flow, title, fn, expect=None):
    """Runs fn() between two DB snapshots; `expect(diff, result)` returns a list of (name, ok, detail)."""
    before = snapshot()
    start = len(LOG)
    try:
        result = fn()
        err = None
    except Exception as e:  # noqa: BLE001 — a crashed step is itself a finding
        result, err = None, traceback.format_exc(limit=3)
    d = diff(before, snapshot())
    entry = {'flow': flow, 'title': title, 'calls': LOG[start:], 'diff': d, 'error': err}
    TRACES.append(entry)
    if err:
        check(flow, f'{title}: step crashed', False, err)
    elif expect:
        for name, ok, detail in expect(d, result):
            check(flow, f'{title}: {name}', ok, detail)
    return result


def rows(d, table, op=None):
    return [x for x in d if x['table'] == table and (op is None or x['op'] == op)]


def changed(d, table, col):
    return [x for x in rows(d, table, 'UPDATE') if col in x['changes']]


# ───────────────────────────── Phase A: read matrix ─────────────────────────────

READS = [
    # (label, path template, any-of permission keys; empty = any signed-in user)
    ('Me', f'{ADMIN}/Authentication/Me', []),
    ('MainMenu', f'{ADMIN}/Authentication/MainMenu', []),
    ('Lookups/Roles', f'{ADMIN}/Lookups/Roles', ['admin.users.write', 'admin.users.assign']),
    ('Lookups/Branches', f'{ADMIN}/Lookups/Branches', ['admin.users.write', 'admin.users.assign']),
    ('Lookups/Companies', f'{ADMIN}/Lookups/Companies', ['admin.users.write', 'admin.users.assign']),
    ('Accesses', f'{ADMIN}/UserManagement/Accesses', ['admin.permissions.read']),
    ('Accesses/Tree', f'{ADMIN}/UserManagement/Accesses/Tree', ['admin.permissions.read', 'admin.roles.read', 'admin.users.read']),
    ('Roles', f'{ADMIN}/UserManagement/Roles', ['admin.roles.read']),
    ('Groups', f'{ADMIN}/UserManagement/Groups', ['admin.groups.read']),
    ('AccessMatrix', f'{ADMIN}/UserManagement/AccessMatrix?kind=0', ['admin.roles.read', 'admin.groups.read']),
    ('PanelUsers', f'{ADMIN}/UserManagement/PanelUsers', ['admin.users.read']),
    ('SecurityAudit', f'{ADMIN}/UserManagement/SecurityAudit', ['admin.audit.read']),
    ('BasicInfo/Schemes', f'{FAC}/BasicInfo/Schemes', ['facility.basic-info.view', 'facility.companies.view', 'facility.loans.credit.view']),
    ('BasicInfo/1', f'{FAC}/BasicInfo/1', ['facility.basic-info.view', 'facility.companies.create', 'facility.companies.edit', 'facility.loans.credit.view']),
    ('BasicInfo/1/Plans', f'{FAC}/BasicInfo/1/Plans', ['facility.basic-info.view', 'facility.companies.view', 'facility.loans.credit.view']),
    ('Companies', f'{FAC}/Companies?pageSize=100', ['facility.companies.view']),
    ('Companies/Lookup', f'{FAC}/Companies/Lookup', ['facility.companies.view', 'facility.personnel.view', 'facility.loans.view', 'facility.manager-approval.view', 'facility.credit-approval.view']),
    ('Companies/{c}', f'{FAC}/Companies/{{c}}', ['facility.companies.view']),
    ('Companies/{c}/Balances', f'{FAC}/Companies/{{c}}/Balances', ['facility.companies.view']),
    ('Companies/{c}/Balances/Documents', f'{FAC}/Companies/{{c}}/Balances/Documents', ['facility.companies.documents.view']),
    ('Companies/{c}/Personnel', f'{FAC}/Companies/{{c}}/Personnel?pageSize=100', ['facility.personnel.view', 'facility.loans.create']),
    ('Companies/{c}/Credit', f'{FAC}/Companies/{{c}}/Credit', ['facility.loans.credit.view']),
    ('LoanRequests', f'{FAC}/LoanRequests?pageSize=100', ['facility.loans.view']),
    ('ManagerApprovals', f'{FAC}/ManagerApprovals?pageSize=100', ['facility.manager-approval.view']),
    ('CreditApprovals', f'{FAC}/CreditApprovals?pageSize=100', ['facility.credit-approval.view']),
    ('DigitalApprovals', f'{FAC}/DigitalApprovals?pageSize=100', ['facility.digital-approval.decide', 'facility.credit-approval.view']),
    ('Approvals/PendingCounts', f'{FAC}/Approvals/PendingCounts', []),
    ('Dashboard', f'{FAC}/Dashboard', ['facility.dashboard.view']),
    ('Dashboard/CompanyRanking', f'{FAC}/Dashboard/CompanyRanking', ['facility.dashboard.view']),
    ('ChangeLogs', f'{FAC}/ChangeLogs?pageSize=100', ['facility.audit.view']),
    ('Personnel/Import/Template', f'{FAC}/Personnel/Import/Template', ['facility.personnel.upload']),
]
EXPORTS = ['Companies', 'Personnel', 'LoanRequests', 'MonthlyAverages', 'RemovedCompanies']
MATRIX = {}


def phase_a(clients):
    for u, c in clients.items():
        perms = c.perms()
        st, body, _ = c.call('GET', f'{FAC}/Companies/Lookup', label='lookup-for-matrix')
        comps = c.data(body) if c.ok(st, body) else []
        cid = comps[0]['id'] if comps else None
        for label, path, keys in READS:
            if '{c}' in path and cid is None:
                MATRIX[(u, label)] = 'skip'
                continue
            st, body, _ = c.call('GET', path.replace('{c}', str(cid)), label=f'A:{label}', raw=label.endswith('Template'))
            allowed = not keys or bool(perms & set(keys))
            MATRIX[(u, label)] = st
            if allowed:
                check('A-read-matrix', f'{u} {label} → 2xx', 200 <= st < 300 and (not isinstance(body, dict) or body.get('isSuccess', True)),
                      f'status {st} {short(body, 300)}')
            else:
                check('A-read-matrix', f'{u} {label} → 403 (no permission)', st == 403, f'status {st}')
        for rep in EXPORTS:
            st, body, r = c.call('GET', f'{FAC}/Dashboard/Exports/{rep}', label=f'A:Export {rep}', raw=True)
            allowed = 'facility.dashboard.export' in perms
            MATRIX[(u, f'Export {rep}')] = st
            check('A-read-matrix', f'{u} Export {rep} → {"2xx" if allowed else "403"}', (200 <= st < 300) if allowed else st == 403, f'status {st}')
        st, body, _ = c.call('GET', f'{FAC}/ChangeLogs/Export', label='A:ChangeLogs/Export', raw=True)
        allowed = 'facility.audit.export' in perms
        MATRIX[(u, 'ChangeLogs/Export')] = st
        check('A-read-matrix', f'{u} ChangeLogs/Export → {"2xx" if allowed else "403"}', (200 <= st < 300) if allowed else st == 403, f'status {st}')


# ───────────────────────────── Phase B: write flows ─────────────────────────────

PDF = (b'%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj 2 0 obj<</Type/Pages/Kids[]/Count 0>>endobj\n'
       + b'% padding: uploads must be at least 1 KB\n' * 60 + b'trailer<</Root 1 0 R>>\n%%EOF\n')


def national_id():
    return str(random.randint(10 ** 10, 10 ** 11 - 1))


def national_code():
    while True:
        d = [random.randint(0, 9) for _ in range(9)]
        s = sum(d[i] * (10 - i) for i in range(9)) % 11
        ck = s if s < 2 else 11 - s
        code = ''.join(map(str, d)) + str(ck)
        if len(set(code)) > 1:
            return code


def phase_b(cl):
    admin, branch, manager, hr, digital = cl['admin'], cl['branch'], cl['manager'], cl['hr.alfa'], cl['digital']
    ctx = {}

    # ── B1 basic info ──
    st, body, _ = admin.call('GET', f'{FAC}/BasicInfo/1', label='B1:get basic info')
    info = admin.data(body)
    if check('B1-basic-info', 'GET BasicInfo/1', admin.ok(st, body), st):
        payload = {k: v for k, v in info.items() if k != 'schemeId'}
        res = traced('B1-basic-info', 'Re-save basic info unchanged',
                     lambda: admin.call('PUT', f'{FAC}/BasicInfo/1', payload, label='B1:save basic info'),
                     lambda d, r: [('200', admin.ok(r[0], r[1]), r[0]),
                                   ('SchemeSettings version bumped', bool(changed(d, 'fac.SchemeSettings', 'Version')), short(rows(d, 'fac.SchemeSettings'))),
                                   ('ChangeLog written', bool(rows(d, 'fac.ChangeLogs', 'INSERT')), len(rows(d, 'fac.ChangeLogs', 'INSERT')))])
        st, body, _ = admin.call('PUT', f'{FAC}/BasicInfo/1', payload, label='B1:save with stale rowVersion')
        check('B1-basic-info', 'Stale rowVersion is rejected (409/400)', st in (400, 409) or (isinstance(body, dict) and body.get('isSuccess') is False), f'status {st} {short(body, 300)}')
    title = f'E2E دلیل تست {RUN}'
    r = traced('B1-basic-info', 'Create reason (type 2)',
               lambda: admin.call('POST', f'{FAC}/BasicInfo/Reasons', {'type': 2, 'title': title}, label='B1:create reason'),
               lambda d, r: [('200', admin.ok(r[0], r[1]), r[0]),
                             ('Reasons row inserted with same title/type', any(x['row'].get('Title') == title and x['row'].get('Type') == 2 for x in rows(d, 'fac.Reasons', 'INSERT')), short(rows(d, 'fac.Reasons')))])
    rid = (admin.data(r[1]) or {}).get('id') if r and admin.ok(r[0], r[1]) else None
    if rid:
        traced('B1-basic-info', 'Delete reason (soft)',
               lambda: admin.call('DELETE', f'{FAC}/BasicInfo/Reasons/{rid}', label='B1:delete reason'),
               lambda d, r: [('200', admin.ok(r[0], r[1]), r[0]),
                             ('Soft delete: IsActive 1→0, row kept', any(x['key'] == rid and x['changes'].get('IsActive', [None, None])[1] in (0, False) for x in rows(d, 'fac.Reasons', 'UPDATE')) and not rows(d, 'fac.Reasons', 'DELETE'), short(rows(d, 'fac.Reasons')))])
    st, body, _ = branch.call('POST', f'{FAC}/BasicInfo/Reasons', {'type': 2, 'title': 'x'}, label='B1:branch create reason')
    check('B1-basic-info', 'Branch user cannot edit basic info (403)', st == 403, st)

    # ── B2 companies ──
    st, body, _ = branch.call('GET', f'{FAC}/BasicInfo/1/Plans', label='B2:plans')
    plans = branch.data(body) or []
    ctx['plan'] = plans[0]['id'] if plans else None
    nid = national_id()
    form = [('schemeId', '1'), ('name', f'شرکت تست {FA_RUN}'), ('nationalId', nid), ('agreementNumber', f'E2E-{RUN}'),
            ('accountNumber', f'0{random.randint(10 ** 11, 10 ** 12 - 1)}'), ('contractDate', TODAY), ('accountOpeningDate', TODAY),
            ('salaryFromSepah', 'true'), ('planIds', str(ctx['plan']))]
    r = traced('B2-companies', 'Branch creates company (multipart + agreement file)',
               lambda: branch.call('POST', f'{FAC}/Companies', data=form, files={'agreementFile': ('agreement.pdf', PDF, 'application/pdf')}, label='B2:create company'),
               lambda d, r: [('200', branch.ok(r[0], r[1]), f'{r[0]} {short(r[1], 400)}'),
                             ('Companies +1 with input values', any(x['row'].get('NationalId') == nid and x['row'].get('BranchCode') for x in rows(d, 'fac.Companies', 'INSERT')), short(rows(d, 'fac.Companies'))),
                             ('CompanyPlans +1', len(rows(d, 'fac.CompanyPlans', 'INSERT')) == 1, len(rows(d, 'fac.CompanyPlans', 'INSERT'))),
                             ('Agreement file stored', len(rows(d, 'fac.Files', 'INSERT')) == 1, short(rows(d, 'fac.Files'))),
                             ('ChangeLog written', bool(rows(d, 'fac.ChangeLogs', 'INSERT')), '')])
    new = [x for x in TRACES[-1]['diff'] if x['table'] == 'fac.Companies' and x['op'] == 'INSERT']
    cid = ctx['company'] = new[0]['key'] if new else None
    if cid:
        st, body, _ = branch.call('GET', f'{FAC}/Companies/{cid}', label='B2:get company')
        det = branch.data(body) or {}
        check('B2-companies', 'GET company returns what was saved', det.get('nationalId') == nid and det.get('name') == f'شرکت تست {FA_RUN}' and [p['planId'] for p in det.get('plans', [])] == [ctx['plan']] and det.get('status') == 1,
              short(det, 500))
        st, _, r = branch.call('GET', f'{FAC}/Companies/{cid}/AgreementFile', label='B2:download agreement', raw=True)
        check('B2-companies', 'Agreement file downloads byte-identical', st == 200 and r is not None and r.content == PDF, f'status {st}')
        st, body, _ = branch.call('POST', f'{FAC}/Companies', data=form, files={'agreementFile': ('a.pdf', PDF, 'application/pdf')}, label='B2:duplicate nationalId')
        check('B2-companies', 'Duplicate nationalId rejected', not branch.ok(st, body), f'{st} {short(body, 300)}')
        bad = [x for x in form if x[0] != 'name']
        st, body, _ = branch.call('POST', f'{FAC}/Companies', data=bad, files={'agreementFile': ('a.pdf', PDF, 'application/pdf')}, label='B2:missing name')
        check('B2-companies', 'Missing name rejected with 400', st == 400, f'{st} {short(body, 300)}')
        st, body, _ = cl['branch2'].call('GET', f'{FAC}/Companies/{cid}', label='B2:other branch reads company')
        check('B2-companies', 'Other branch cannot read this company (scope)', st in (403, 404) or not cl['branch2'].ok(st, body), st)

        # balances
        st, body, _ = branch.call('GET', f'{FAC}/Companies/{cid}/Balances', label='B3:get balances')
        bal = branch.data(body) or {}
        months = bal.get('months') or []
        if check('B3-balances', 'GET balances has months', bool(months), short(bal, 300)):
            m = months[0]['month']
            r = traced('B3-balances', f'Save average balance for {m}',
                       lambda: branch.call('PUT', f'{FAC}/Companies/{cid}/Balances', {'months': [{'month': m, 'averageBalance': 5_000_000_000}], 'rowVersion': bal.get('rowVersion')}, label='B3:save balances'),
                       lambda d, r: [('200', branch.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                                     ('MonthlyBalances row = 5,000,000,000', any(x['row'].get('Amount') == 5_000_000_000 for x in rows(d, 'fac.MonthlyBalances', 'INSERT')) or any(x['changes'].get('Amount', [0, 0])[1] == 5_000_000_000 for x in rows(d, 'fac.MonthlyBalances', 'UPDATE')), short(rows(d, 'fac.MonthlyBalances')))])
            st, body, _ = branch.call('GET', f'{FAC}/BasicInfo/Reasons?type=6', label='B3:document types')
            dtypes = branch.data(body) or []
            if dtypes:
                r = traced('B3-balances', 'Upload balance document',
                           lambda: branch.call('POST', f'{FAC}/Companies/{cid}/Balances/Documents', data=[('month', m), ('documentTypeId', str(dtypes[0]['id'])), ('description', 'E2E')],
                                               files=[('files', ('bank.pdf', PDF, 'application/pdf'))], label='B3:upload document'),
                           lambda d, r: [('200', branch.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                                         ('BalanceDocuments +1 and Files +1', len(rows(d, 'fac.BalanceDocuments', 'INSERT')) == 1 and len(rows(d, 'fac.Files', 'INSERT')) == 1, short(d[:4]))])
                docs = branch.data(r[1]) if r else None
                did = docs[0]['id'] if docs else None
                if did:
                    st, _, rr = branch.call('GET', f'{FAC}/Companies/{cid}/Balances/Documents/{did}', label='B3:download document', raw=True)
                    check('B3-balances', 'Document downloads byte-identical', st == 200 and rr is not None and rr.content == PDF, st)
                    st, body, _ = branch.call('DELETE', f'{FAC}/Companies/{cid}/Balances/Documents/{did}', label='B3:branch delete document')
                    check('B3-balances', 'Branch cannot delete documents (403, admin only)', st == 403, st)
                    traced('B3-balances', 'Admin deletes document',
                           lambda: admin.call('DELETE', f'{FAC}/Companies/{cid}/Balances/Documents/{did}', label='B3:admin delete document'),
                           lambda d, r: [('200', admin.ok(r[0], r[1]), r[0]),
                                         ('BalanceDocuments row removed', bool(rows(d, 'fac.BalanceDocuments', 'DELETE')), short(d[:3]))])

    # ── B4 personnel (company of hr.alfa / manager) ──
    st, body, _ = hr.call('GET', f'{FAC}/Companies/Lookup', label='B4:hr lookup')
    hc = (hr.data(body) or [{}])[0].get('id')
    ctx['hrCompany'] = hc
    people = []
    for i in range(3):
        nc = national_code()
        p = {'fullName': f'پرسنل تست {FA_RUN} {"الف ب ج".split()[i]}', 'nationalCode': nc, 'mobile': f'0912{random.randint(1000000, 9999999)}',
             'personnelCode': f'E2E{RUN}{i}', 'hireDate': (dt.date.today() - dt.timedelta(days=400)).isoformat(), 'priority': 10 + i}
        r = traced('B4-personnel', f'HR adds personnel #{i}',
                   lambda: hr.call('POST', f'{FAC}/Companies/{hc}/Personnel', p, label=f'B4:create personnel {i}'),
                   lambda d, r: [('200', hr.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                                 ('Personnel +1, status PendingManager(1)', any(x['row'].get('NationalCode') == nc and x['row'].get('Status') == 1 for x in rows(d, 'fac.Personnel', 'INSERT')), short(rows(d, 'fac.Personnel'))),
                                 ('PersonnelHistory +1', len(rows(d, 'fac.PersonnelHistory', 'INSERT')) == 1, '')])
        pid = (hr.data(r[1]) or {}).get('id') if r and hr.ok(r[0], r[1]) else None
        people.append(pid)
    st, body, _ = hr.call('POST', f'{FAC}/Companies/{hc}/Personnel', {**p, 'nationalCode': '1234567890', 'personnelCode': 'BAD'}, label='B4:invalid national code')
    check('B4-personnel', 'Invalid national code rejected', not hr.ok(st, body), f'{st} {short(body, 300)}')
    st, body, _ = branch.call('POST', f'{FAC}/Companies/{hc}/Personnel', p, label='B4:branch creates personnel')
    check('B4-personnel', 'Branch user cannot add personnel (403)', st == 403, st)
    if people[0]:
        st, body, _ = hr.call('GET', f'{FAC}/Personnel/{people[0]}', label='B4:get personnel')
        pd = hr.data(body) or {}
        upd = {k: pd.get(k) for k in ('fullName', 'nationalCode', 'mobile', 'personnelCode', 'hireDate', 'priority')}
        upd['fullName'] += ' ویرایش'
        upd['rowVersion'] = pd.get('rowVersion')
        traced('B4-personnel', 'HR edits personnel name',
               lambda: hr.call('PUT', f'{FAC}/Personnel/{people[0]}', upd, label='B4:update personnel'),
               lambda d, r: [('200', hr.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                             ('FullName updated in DB', any(x['key'] == people[0] and 'FullName' in x['changes'] and x['changes']['FullName'][1] == upd['fullName'] for x in rows(d, 'fac.Personnel', 'UPDATE')), short(rows(d, 'fac.Personnel')))])
    ok_ids = [x for x in people[:2] if x]
    if ok_ids:
        traced('B4-personnel', 'Manager approves 2 personnel',
               lambda: manager.call('POST', f'{FAC}/Personnel/Decisions', {'personnelIds': ok_ids, 'decision': 1}, label='B4:approve personnel'),
               lambda d, r: [('200', manager.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                             ('Both → Approved(2)', sum(1 for x in rows(d, 'fac.Personnel', 'UPDATE') if x['key'] in ok_ids and x['changes'].get('Status', [0, 0])[1] == 2) == len(ok_ids), short(rows(d, 'fac.Personnel'))),
                             ('History +2', len(rows(d, 'fac.PersonnelHistory', 'INSERT')) == len(ok_ids), '')])
    st, body, _ = manager.call('GET', f'{FAC}/BasicInfo/Reasons?type=5', label='B4:reject reasons')
    rej = (manager.data(body) or [{}])[0].get('id') if manager.ok(st, body) else None
    if people[2]:
        traced('B4-personnel', 'Manager rejects 1 personnel with reason',
               lambda: manager.call('POST', f'{FAC}/Personnel/Decisions', {'personnelIds': [people[2]], 'decision': 2, 'reasonId': rej, 'description': 'E2E رد'}, label='B4:reject personnel'),
               lambda d, r: [('200', manager.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                             ('→ Rejected(3) with reason', any(x['key'] == people[2] and x['changes'].get('Status', [0, 0])[1] == 3 for x in rows(d, 'fac.Personnel', 'UPDATE')), short(rows(d, 'fac.Personnel')))])
    st, body, _ = hr.call('POST', f'{FAC}/Personnel/Decisions', {'personnelIds': ok_ids, 'decision': 1}, label='B4:hr approves')
    check('B4-personnel', 'HR cannot approve personnel (403)', st == 403, st)

    # ── B5 loans + approvals ──
    st, body, _ = manager.call('GET', f'{FAC}/Companies/{hc}/Credit', label='B5:credit')
    credit = manager.data(body) or {}
    check('B5-loans', 'GET credit', manager.ok(st, body), short(credit, 400))
    plan = (credit.get('plans') or [{}])[0].get('planId')
    if ok_ids and plan:
        req = {'planId': plan, 'baseDate': TODAY, 'mode': 1, 'amount': 10_000_000, 'items': [{'personnelId': x} for x in ok_ids], 'description': 'E2E'}
        st, body, _ = manager.call('POST', f'{FAC}/Companies/{hc}/LoanRequests/Preview', req, label='B5:preview')
        pv = manager.data(body) or {}
        check('B5-loans', 'Preview total = amount × people', manager.ok(st, body) and pv.get('total') == 10_000_000 * len(ok_ids), short(pv, 400))
        r = traced('B5-loans', 'Manager creates loan request for 2 people',
                   lambda: manager.call('POST', f'{FAC}/Companies/{hc}/LoanRequests', req, label='B5:create loan'),
                   lambda d, r: [('200 (or business rule refusal)', manager.ok(r[0], r[1]) or r[0] == 400, f'{r[0]} {short(r[1], 400)}'),
                                 ('If accepted: LoanBatches +1, LoanRequests +2 at PendingManager(1)', not manager.ok(r[0], r[1]) or (len(rows(d, 'fac.LoanBatches', 'INSERT')) == 1 and sum(1 for x in rows(d, 'fac.LoanRequests', 'INSERT') if x['row'].get('Status') == 1 and x['row'].get('Amount') == 10_000_000) == len(ok_ids)), short(d[:4]))])
        loan_ids = [x['key'] for x in rows(TRACES[-1]['diff'], 'fac.LoanRequests', 'INSERT')]
        ctx['loans'] = loan_ids
        if loan_ids:
            traced('B5-loans', 'Manager approves first request',
                   lambda: manager.call('POST', f'{FAC}/ManagerApprovals/Decisions', {'requestIds': loan_ids[:1], 'decision': 1}, label='B5:manager approve'),
                   lambda d, r: [('200', manager.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                                 ('1 → PendingCredit(3)', any(x['key'] == loan_ids[0] and x['changes'].get('Status', [0, 0])[1] == 3 for x in rows(d, 'fac.LoanRequests', 'UPDATE')), short(rows(d, 'fac.LoanRequests'))),
                                 ('LoanRequestHistory +1', len(rows(d, 'fac.LoanRequestHistory', 'INSERT')) == 1, '')])
            st, body, _ = manager.call('GET', f'{FAC}/BasicInfo/Reasons?type=4', label='B5:cancel reasons')
            cr = (manager.data(body) or [{}])[0].get('id')
            if len(loan_ids) > 1:
                traced('B5-loans', 'Manager cancels second request',
                       lambda: manager.call('POST', f'{FAC}/LoanRequests/{loan_ids[1]}/Cancel', {'reasonId': cr, 'description': 'E2E لغو'}, label='B5:cancel'),
                       lambda d, r: [('200', manager.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                                     ('→ Cancelled(8)', any(x['key'] == loan_ids[1] and x['changes'].get('Status', [0, 0])[1] == 8 for x in rows(d, 'fac.LoanRequests', 'UPDATE')), short(rows(d, 'fac.LoanRequests')))])
            company_branch = None
            for c in (branch, cl['branch2']):
                st, body, _ = c.call('GET', f'{FAC}/CreditApprovals?pageSize=100', label=f'B5:{c.user} credit queue')
                items = ((c.data(body) or {}).get('items') if isinstance(c.data(body), dict) else c.data(body)) or []
                if any(i.get('id') == loan_ids[0] for i in items):
                    company_branch = c
            check('B5-loans', 'Request appears in exactly one branch credit queue', company_branch is not None, '')

            def set_digital(enabled):
                st, body, _ = admin.call('GET', f'{FAC}/BasicInfo/1', label='B5:get basic info')
                cur = admin.data(body) or {}
                was = cur.get('digitalApprovalEnabled', False)
                payload = {k: v for k, v in cur.items() if k != 'schemeId'}
                payload['digitalApprovalEnabled'] = enabled
                st, body, _ = admin.call('PUT', f'{FAC}/BasicInfo/1', payload, label=f'B5:digital stage {"on" if enabled else "off"}')
                return was, admin.ok(st, body)

            digital_was, on = set_digital(True)  # exercise the optional digital step (Q14) and the Q9 rule
            check('B5-loans', 'Admin enables the digital approval stage', on, '')
            if company_branch:
                traced('B5-loans', f'{company_branch.user} credit-approves request',
                       lambda: company_branch.call('POST', f'{FAC}/CreditApprovals/Decisions', data=[('requestIds', str(loan_ids[0])), ('decision', '1'), ('description', 'E2E')],
                                                   files=[('attachment', ('approve.pdf', PDF, 'application/pdf'))], label='B5:credit approve'),
                       lambda d, r: [('200', company_branch.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                                     ('→ PendingDigital(5) (digital stage on)', any(x['key'] == loan_ids[0] and x['changes'].get('Status', [0, 0])[1] == 5 for x in rows(d, 'fac.LoanRequests', 'UPDATE')), short(rows(d, 'fac.LoanRequests'))),
                                     ('Attachment stored', len(rows(d, 'fac.LoanRequestDocuments', 'INSERT')) == 1, short(rows(d, 'fac.LoanRequestDocuments')))])
                c = sqlite3.connect(f'file:{FAC_DB}?mode=ro', uri=True)
                status = c.execute('select Status from LoanRequests where Id=?', (loan_ids[0],)).fetchone()[0]
                c.close()
                if status == 5:
                    st, body, _ = company_branch.call('POST', f'{FAC}/DigitalApprovals/Decisions', data=[('requestIds', str(loan_ids[0])), ('decision', '1')], files=[('attachment', ('a.pdf', PDF, 'application/pdf'))], label='B5:branch tries digital decision (Q9)')
                    check('B5-loans', 'Branch user cannot decide digital step (Q9 → 403)', st == 403, st)
                    traced('B5-loans', 'Digital branch approves',
                           lambda: digital.call('POST', f'{FAC}/DigitalApprovals/Decisions', data=[('requestIds', str(loan_ids[0])), ('decision', '1')], files=[('attachment', ('a.pdf', PDF, 'application/pdf'))], label='B5:digital approve'),
                           lambda d, r: [('200', digital.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                                         ('→ Approved(7)', any(x['changes'].get('Status', [0, 0])[1] == 7 for x in rows(d, 'fac.LoanRequests', 'UPDATE')), short(rows(d, 'fac.LoanRequests')))])
                traced('B5-loans', 'Branch sets post-approval stage = 1',
                       lambda: company_branch.call('PUT', f'{FAC}/CreditApprovals/{loan_ids[0]}/PostApprovalStage', {'stage': 1}, label='B5:post stage'),
                       lambda d, r: [('200', company_branch.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                                     ('PostStage = 1', any(x['changes'].get('PostStage', [0, 0])[1] == 1 for x in rows(d, 'fac.LoanRequests', 'UPDATE')), short(rows(d, 'fac.LoanRequests')))])
            _, off = set_digital(digital_was)
            check('B5-loans', 'Digital stage setting restored to its previous value', off, '')
        st, body, _ = digital.call('POST', f'{FAC}/CreditApprovals/Decisions', data=[('requestIds', '1'), ('decision', '1')], files=[('attachment', ('a.pdf', PDF, 'application/pdf'))], label='B5:digital tries credit approve')
        check('B5-loans', 'Digital branch cannot credit-approve (Q8 → 403)', st == 403, st)

    # ── B6 users (Identity) ──
    st, body, _ = admin.call('GET', f'{ADMIN}/Lookups/Roles', label='B6:roles')
    roles = admin.data(body) or []
    role = next((x for x in roles if x.get('allowedScopeType') == 0), roles[0] if roles else None)
    uname = f'e2e{RUN}'
    newu = {'userName': uname, 'password': 'E2e@Pass1234', 'fullName': f'کاربر تست {FA_RUN}', 'userCode': f'U{RUN}', 'branchCode': '150002',
            'branchName': 'شعبه تست', 'email': None, 'assignments': [{'roleId': role['id'], 'scope': {'scopeType': role.get('allowedScopeType', 0), 'scopeId': None}}] if role else []}
    r = traced('B6-users', 'Admin creates panel user',
               lambda: admin.call('POST', f'{ADMIN}/UserManagement/PanelUsers', newu, label='B6:create user'),
               lambda d, r: [('200', admin.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                             ('PanelUser +1 with same UserName', any(str(x['row'].get('UserName', '')).lower() == uname for x in rows(d, 'id.PanelUser', 'INSERT')), short(rows(d, 'id.PanelUser'))),
                             ('PanelUserRole +1', len(rows(d, 'id.PanelUserRole', 'INSERT')) == 1, short(rows(d, 'id.PanelUserRole'))),
                             # Stubs.cs (dev stand-in for OmidBank.Common) stores "H:"+password; production uses the real hasher
                             ('Password not stored in plain text (dev stub "H:" excluded)',
                              not any('E2e@Pass1234' in json.dumps(x, ensure_ascii=False).replace('H:E2e@Pass1234', '') for x in d), ''),
                             ('Security audit written', bool(rows(d, 'id.PanelSecurityAuditLog', 'INSERT')), '')])
    uid = [x['key'] for x in rows(TRACES[-1]['diff'], 'id.PanelUser', 'INSERT')]
    uid = uid[0] if uid else None
    if uid:
        st, body, _ = admin.call('GET', f'{ADMIN}/UserManagement/PanelUsers/{uid}', label='B6:get user')
        ud = admin.data(body) or {}
        check('B6-users', 'GET user matches input', ud.get('userName', '').lower() == uname and ud.get('fullName') == newu['fullName'], short(ud, 400))
        upd = {'fullName': newu['fullName'] + ' ویرایش', 'userCode': newu['userCode'], 'branchCode': '150002', 'branchName': 'شعبه تست', 'email': 'e2e@example.com', 'rowVersion': ud.get('rowVersion')}
        traced('B6-users', 'Admin edits user',
               lambda: admin.call('PUT', f'{ADMIN}/UserManagement/PanelUsers/{uid}', upd, label='B6:update user'),
               lambda d, r: [('200', admin.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                             ('FullName + Email updated', any(x['key'] == uid for x in rows(d, 'id.PanelUser', 'UPDATE')) or bool(rows(d, 'id.Person', 'UPDATE')), short(rows(d, 'id.PanelUser') + rows(d, 'id.Person')))])
        nc = Client(admin.base, uname)
        check('B6-users', 'New user can log in', nc.login(uname, 'E2e@Pass1234'), '')
        traced('B6-users', 'Admin revokes the user sessions',
               lambda: admin.call('POST', f'{ADMIN}/UserManagement/PanelUsers/{uid}/RevokeSessions', label='B6:revoke sessions'),
               lambda d, r: [('200', admin.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}')])
        st, body, _ = nc.call('GET', f'{ADMIN}/Authentication/Me', label='B6:revoked user Me')
        check('B6-users', 'Revoked session is rejected (401)', st == 401, st)
        traced('B6-users', 'Admin deactivates user',
               lambda: admin.call('PUT', f'{ADMIN}/UserManagement/PanelUsers/{uid}/Active', {'isActive': False}, label='B6:deactivate'),
               lambda d, r: [('200', admin.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                             ('IsActive → false', any(x['key'] == uid and 'IsActive' in x['changes'] for x in rows(d, 'id.PanelUser', 'UPDATE')), short(rows(d, 'id.PanelUser')))])
        nc2 = Client(admin.base, uname)
        check('B6-users', 'Inactive user cannot log in', not nc2.login(uname, 'E2e@Pass1234'), '')
    st, body, _ = digital.call('POST', f'{ADMIN}/UserManagement/PanelUsers', newu, label='B6:digital creates user')
    check('B6-users', 'Digital branch cannot create users (Q1 → 403)', st == 403, st)

    # ── B7 contract cancel + delete company ──
    if cid:
        st, body, _ = branch.call('GET', f'{FAC}/BasicInfo/Reasons?type=1', label='B7:cancel reasons')
        cr = (branch.data(body) or [{}])[0].get('id')
        traced('B7-company-lifecycle', 'Branch cancels contract',
               lambda: branch.call('POST', f'{FAC}/Companies/{cid}/Cancel', data=[('cancelDate', TODAY), ('reasonId', str(cr)), ('description', 'E2E لغو قرارداد')],
                                   files=[('letterFile', ('letter.pdf', PDF, 'application/pdf'))], label='B7:cancel contract'),
               lambda d, r: [('200', branch.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                             ('Company Status → Cancelled(2)', any(x['key'] == cid and x['changes'].get('Status', [0, 0])[1] == 2 for x in rows(d, 'fac.Companies', 'UPDATE')), short(rows(d, 'fac.Companies'))),
                             ('CompanyCancellations +1', len(rows(d, 'fac.CompanyCancellations', 'INSERT')) == 1, '')])
        st, body, _ = branch.call('DELETE', f'{FAC}/Companies/{cid}', {'description': 'x'}, label='B7:branch deletes company')
        check('B7-company-lifecycle', 'Branch cannot delete company (403)', st == 403, st)
        traced('B7-company-lifecycle', 'Admin deletes company (soft)',
               lambda: admin.call('DELETE', f'{FAC}/Companies/{cid}', {'description': 'E2E حذف'}, label='B7:admin delete company'),
               lambda d, r: [('200', admin.ok(r[0], r[1]), f'{r[0]} {short(r[1], 300)}'),
                             ('Status → Deleted(4), row kept', any(x['key'] == cid and x['changes'].get('Status', [0, 0])[1] == 4 for x in rows(d, 'fac.Companies', 'UPDATE')) and not rows(d, 'fac.Companies', 'DELETE'), short(rows(d, 'fac.Companies')))])

    # ── B8 change log reflects the run ──
    st, body, _ = admin.call('GET', f'{FAC}/ChangeLogs?pageSize=100', label='B8:change log')
    items = (admin.data(body) or {}).get('items', []) if isinstance(admin.data(body), dict) else (admin.data(body) or [])
    check('B8-audit', 'Change log lists today\'s E2E actions', sum(1 for i in items if RUN in json.dumps(i, ensure_ascii=False) or FA_RUN in json.dumps(i, ensure_ascii=False)) > 0, f'{len(items)} items')
    st, body, _ = admin.call('GET', f'{ADMIN}/UserManagement/SecurityAudit', label='B8:security audit')
    check('B8-audit', 'Security audit lists the E2E user', uname in json.dumps(body, ensure_ascii=False).lower(), '')

    # ── B9 logout ──
    lc = Client(admin.base, 'branch2')
    lc.login()
    st, body, _ = lc.call('POST', f'{ADMIN}/Authentication/Logout', label='B9:logout')
    st2, _, _ = lc.call('GET', f'{ADMIN}/Authentication/Me', label='B9:me after logout')
    check('B9-session', 'Token rejected after logout (401)', st2 == 401, st2)
    return ctx


# ───────────────────────────── report ─────────────────────────────

def report(out):
    os.makedirs(out, exist_ok=True)
    with io.open(os.path.join(out, 'requests.jsonl'), 'w', encoding='utf-8') as f:
        for e in LOG:
            f.write(json.dumps(e, ensure_ascii=False, default=str) + '\n')
    passed = sum(c['ok'] for c in CHECKS)
    L = [f'# E2E API test report — {dt.datetime.now():%Y-%m-%d %H:%M}', '',
         f'**{passed}/{len(CHECKS)} checks passed** · {len(LOG)} HTTP calls · {sum(1 for e in LOG if e.get("status", 0) >= 500 or e.get("status") == 0)} server errors (5xx/no response)', '']
    fails = [c for c in CHECKS if not c['ok']]
    if fails:
        L += ['## Failed checks', '', '| Flow | Check | Detail |', '|---|---|---|']
        L += [f"| {c['flow']} | {c['name']} | {c['detail'].replace('|', '/').replace(chr(10), ' ')[:300]} |" for c in fails]
        L.append('')
    errs = [e for e in LOG if e.get('status', 0) >= 500 or e.get('status') == 0]
    if errs:
        L += ['## Server errors', '']
        L += [f"- `{e['method']} {e['path']}` as **{e['user']}** → {e.get('status')} {short(e.get('response') or e.get('error'), 300)}" for e in errs]
        L.append('')
    L += ['## Read/permission matrix (HTTP status)', '']
    labels = [r[0] for r in READS] + [f'Export {x}' for x in EXPORTS] + ['ChangeLogs/Export']
    L += ['| Endpoint | ' + ' | '.join(USERS) + ' |', '|---|' + '---|' * len(USERS)]
    for lb in labels:
        L.append(f'| {lb} | ' + ' | '.join(str(MATRIX.get((u, lb), '')) for u in USERS) + ' |')
    L += ['', '## Write flows — request/response and database trace', '']
    for t in TRACES:
        mark = all(c['ok'] for c in CHECKS if c['name'].startswith(t['title'] + ':')) and not t['error']
        L += [f"### {'✅' if mark else '❌'} [{t['flow']}] {t['title']}", '']
        for c in CHECKS:
            if c['name'].startswith(t['title'] + ':'):
                L.append(f"- {'✅' if c['ok'] else '❌'} {c['name'][len(t['title']) + 2:]}" + (f" — `{c['detail'][:200]}`" if not c['ok'] else ''))
        for e in t['calls']:
            if e.get('label') in ('captcha', 'login', 'me'):
                continue
            L += ['', f"`{e['method']} {e['path']}` as **{e['user']}** → **{e.get('status')}** ({e.get('ms')} ms)", '',
                  '<details><summary>request / response</summary>', '', '```json', short(e.get('request'), 1200), '```', '```json', short(e.get('response'), 1500), '```', '</details>']
        L += ['', f"**DB changes ({len(t['diff'])})**", '']
        if t['diff']:
            L += ['| Table | Op | Key | Change |', '|---|---|---|---|']
            for x in t['diff'][:40]:
                ch = x.get('changes') or {k: v for k, v in (x.get('row') or {}).items() if v not in (None, '') and k not in IGNORE_COLS}
                L.append(f"| {x['table']} | {x['op']} | {x['key']} | {short(ch, 400).replace('|', '/')} |")
        else:
            L.append('_no rows changed_')
        if t['error']:
            L += ['', '```', t['error'], '```']
        L.append('')
    other = [c for c in CHECKS if not any(c['name'].startswith(t['title'] + ':') for t in TRACES) and c['flow'] != 'A-read-matrix']
    L += ['## Other checks', ''] + [f"- {'✅' if c['ok'] else '❌'} [{c['flow']}] {c['name']}" + ('' if c['ok'] else f" — `{c['detail'][:200]}`") for c in other]
    path = os.path.join(out, 'E2E-Report.md')
    io.open(path, 'w', encoding='utf-8').write('\n'.join(L) + '\n')
    return path, passed, len(CHECKS)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--base', default='http://localhost:5173')
    ap.add_argument('--out', default=os.path.join(ROOT, 'tools', 'e2e', 'out'))
    ap.add_argument('--reads-only', action='store_true')
    ap.add_argument('--direct', action='store_true', help='call Identity (5079) and Facility (5089) directly, without the Vite proxy')
    a = ap.parse_args()
    if a.direct:
        Client.DIRECT = {ADMIN: 'http://localhost:5079', FAC: 'http://localhost:5089'}
    random.seed()
    clients = {}
    for u in USERS:
        c = Client(a.base, u)
        if check('login', f'{u} logs in', c.login(), ''):
            clients[u] = c
    phase_a(clients)
    if not a.reads_only and all(u in clients for u in ('admin', 'branch', 'branch2', 'manager', 'hr.alfa', 'digital')):
        try:
            phase_b(clients)
        except Exception:  # noqa: BLE001
            check('B', 'phase B aborted', False, traceback.format_exc(limit=4))
    path, p, n = report(a.out)
    sys.stdout.reconfigure(encoding='utf-8')
    print(f'{p}/{n} checks passed — report: {path}')
    for c in CHECKS:
        if not c['ok']:
            print(f"FAIL [{c['flow']}] {c['name']} :: {c['detail'][:220]}")


if __name__ == '__main__':
    main()
