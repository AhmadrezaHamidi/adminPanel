// DEV-ONLY fake Identity for local runs and tests without the real Identity (never deploy).
// Same JSON shapes as the real Identity Admin.Api; the JWT is a fake string "<user>-token".
//   GET  /Authentication/Generate         captcha (devValue is returned so the login page shows "quick login")
//   POST /Authentication/Login            { username, password, captchaToken, captchaValue } -> { data: { token } }; password = user name
//   GET  /Authentication/Logout           ok
//   GET  /Panel/Profile (and /Panel/Me)   Authorization: Bearer <token> -> keys + scope of the user
//   POST /Internal/Authorization/Resolve  X-Api-Key + { token } -> grants (what Facility calls on every uncached request)
//   GET  /_stats                          number of Resolve calls (to check Facility caching)
// Run: node scripts/dev-fake-identity.js   (PORT, INTERNAL_KEY can be set; defaults 5005 / dev-internal-key-change-me)
// Users (password = user name): admin, digital, branch, manager, hr, nobody.
// Company ids match facilitymanagement/Database/02_test_data.sql: 1 = Alfa (branch 150002), 3 = Gamma (branch 150003).
const http = require('http');
const KEY = process.env.INTERNAL_KEY || 'dev-internal-key-change-me';
const PORT = Number(process.env.PORT || 5005);
const f = (k) => 'facility.' + k;
const ALL = [
  'basic-info.view', 'basic-info.edit', 'companies.view', 'companies.create', 'companies.edit', 'companies.delete', 'companies.balance.edit',
  'companies.documents.view', 'companies.documents.upload', 'companies.documents.delete', 'companies.contract.cancel', 'personnel.view',
  'personnel.create', 'personnel.edit', 'personnel.delete', 'personnel.upload', 'loans.view', 'loans.credit.view', 'loans.create', 'loans.members.edit',
  'loans.cancel', 'manager-approval.view', 'manager-approval.approve', 'manager-approval.reject', 'credit-approval.view', 'credit-approval.approve',
  'credit-approval.reject', 'credit-approval.stage', 'dashboard.view', 'dashboard.export', 'audit.view', 'audit.export', 'audit.restore',
].map(f);
const PERSONNEL = ['personnel.view', 'personnel.create', 'personnel.edit', 'personnel.delete', 'personnel.upload'];
const ROLE = {
  admin: ALL,
  digital: ['companies.view', 'companies.documents.view', 'personnel.view', 'loans.view', 'loans.credit.view', 'manager-approval.view',
    'credit-approval.view', 'dashboard.view', 'dashboard.export', 'audit.view', 'audit.export'].map(f),
  branch: ['companies.view', 'companies.create', 'companies.edit', 'companies.balance.edit', 'companies.documents.view', 'companies.documents.upload',
    'companies.contract.cancel', 'loans.view', 'loans.credit.view', 'credit-approval.view', 'credit-approval.approve', 'credit-approval.reject',
    'credit-approval.stage', 'dashboard.view', 'dashboard.export', 'audit.view', 'audit.export'].map(f),
  manager: [...PERSONNEL, 'loans.view', 'loans.credit.view', 'loans.create', 'loans.members.edit', 'loans.cancel', 'manager-approval.view',
    'manager-approval.approve', 'manager-approval.reject', 'dashboard.view', 'dashboard.export', 'audit.view', 'audit.export'].map(f),
  hr: [...PERSONNEL, 'loans.view', 'loans.credit.view', 'loans.create', 'loans.members.edit'].map(f),
  nobody: [f('dashboard.view')],
};
// scopeType: 0 global, 1 branch, 2 company
const USERS = {
  admin:   { id: 1, fullName: 'Admin',                 branchCode: '150000', branchName: 'HQ',    scopeType: 0, scopeId: null },
  digital: { id: 2, fullName: 'Digital branch',        branchCode: '150001', branchName: 'Digital', scopeType: 0, scopeId: null },
  branch:  { id: 3, fullName: 'Branch user (Bazar)',   branchCode: '150002', branchName: 'Bazar', scopeType: 1, scopeId: '150002' },
  manager: { id: 5, fullName: 'Manager of Alfa',       branchCode: '150002', branchName: 'Bazar', scopeType: 2, scopeId: '1' },
  hr:      { id: 6, fullName: 'HR of Alfa',            branchCode: '150002', branchName: 'Bazar', scopeType: 2, scopeId: '1' },
  nobody:  { id: 9, fullName: 'User with one key',     branchCode: '150002', branchName: 'Bazar', scopeType: 1, scopeId: '150002' },
};
let resolveCalls = 0;
const send = (res, code, obj) => { res.writeHead(code, { 'Content-Type': 'application/json' }); res.end(JSON.stringify(obj)); };
const bearer = (req) => { const h = req.headers.authorization || ''; return /^bearer /i.test(h) ? h.slice(7).trim() : ''; };
const userOf = (token) => { const name = String(token || '').replace(/-token$/, ''); return USERS[name] ? { name, ...USERS[name] } : null; };
const captchaSvg = '<svg xmlns="http://www.w3.org/2000/svg" width="120" height="40"><rect width="120" height="40" fill="#eee"/><text x="14" y="28" font-size="24">1234</text></svg>';

http.createServer((req, res) => {
  let body = '';
  req.on('data', (c) => (body += c));
  req.on('end', () => {
    const url = req.url.split('?')[0];
    let json = {};
    try { json = body ? JSON.parse(body) : {}; } catch { /* ignore */ }

    if (url === '/Authentication/Generate') {
      return send(res, 200, { isSuccess: true, statusCode: 200, data: { token: 'captcha', image: 'data:image/svg+xml;utf8,' + encodeURIComponent(captchaSvg), devValue: '1234' } });
    }
    if (url === '/Authentication/Login' && req.method === 'POST') {
      const name = json.username || json.userName;
      if (!USERS[name] || json.password !== name) return send(res, 401, { isSuccess: false, statusCode: 401, message: 'InvalidPassword' });
      return send(res, 200, { isSuccess: true, statusCode: 200, data: { token: name + '-token' } });
    }
    if (url === '/Authentication/Logout') return send(res, 200, { isSuccess: true, statusCode: 200, data: null });
    if (url === '/Panel/Profile' || url === '/Panel/Me') {
      const u = userOf(bearer(req));
      if (!u) return send(res, 401, { isSuccess: false, statusCode: 401, message: 'Unauthorized' });
      return send(res, 200, { isSuccess: true, statusCode: 200, data: {
        panelUserId: u.id, userName: u.name, fullName: u.fullName, userCode: 'T' + u.id, branchCode: u.branchCode, branchName: u.branchName,
        scopeType: u.scopeType, scopeId: u.scopeId, keys: ROLE[u.name] } });
    }
    if (url === '/Internal/Authorization/Resolve' && req.method === 'POST') {
      if (req.headers['x-api-key'] !== KEY) return send(res, 401, { isSuccess: false });
      resolveCalls++;
      const u = userOf(json.token);
      if (!u) return send(res, 200, { isSuccess: false, statusCode: 401, message: 'SessionRevoked' });
      return send(res, 200, { isSuccess: true, statusCode: 0, message: 'ok', data: {
        panelUserId: u.id, userName: u.name, fullName: u.fullName, userCode: 'T' + u.id, branchCode: u.branchCode, branchName: u.branchName,
        permissionVersion: 1, grants: ROLE[u.name].map((key) => ({ key, effect: 1, scopeType: u.scopeType, scopeId: u.scopeId })) } });
    }
    if (url === '/_stats') return send(res, 200, { resolveCalls });
    send(res, 404, { isSuccess: false, message: 'not found ' + url });
  });
}).listen(PORT, () => console.log('fake identity on ' + PORT));
