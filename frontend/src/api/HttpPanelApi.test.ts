import { ApiError } from './PanelApi';
import { vi } from 'vitest';
import { createHttpPanelApi, errorMessage, getAuthToken, setAuthToken, unwrap } from './HttpPanelApi';

const json = (status: number, body: unknown, type = 'application/json') =>
  new Response(JSON.stringify(body), { status, headers: { 'content-type': type } });

describe('HttpPanelApi.unwrap', () => {
  it('returns data of a successful response', async () => {
    expect(await unwrap(json(200, { isSuccess: true, statusCode: 200, data: { a: 1 } }))).toEqual({ a: 1 });
  });

  it('shows ASP.NET validation messages (ProblemDetails) instead of a generic error', async () => {
    const res = json(400, { title: 'One or more validation errors occurred.', status: 400, errors: { PageSize: ['The field PageSize must be between 1 and 100.'] } },
      'application/problem+json; charset=utf-8');
    await expect(unwrap(res)).rejects.toEqual(new ApiError('The field PageSize must be between 1 and 100.', 400));
  });

  it('turns Identity status codes into Persian messages', () => {
    expect(errorMessage({ isSuccess: false, statusCode: 1, message: 'InvalidPassword' })).toBe('نام کاربری یا رمز عبور نادرست است.');
    expect(errorMessage({ message: 'کد امنیتی اشتباه یا منقضی است.' })).toBe('کد امنیتی اشتباه یا منقضی است.');
    expect(errorMessage(null)).toBe('خطای سرور');
  });

  it('keeps the HTTP status of a failed rule (400) from Facility', async () => {
    await expect(unwrap(json(400, { statusCode: 400, message: 'قرارداد این شرکت فعال نیست.', isSuccess: false })))
      .rejects.toEqual(new ApiError('قرارداد این شرکت فعال نیست.', 400));
  });
});

describe('HttpPanelApi — نگاشت قرارداد Identity', () => {
  afterEach(() => vi.unstubAllGlobals());

  const panelMe = {
    panelUserId: 3, userName: 'branch.test', fullName: 'شعبه', userCode: 'T003', branchCode: '150002', branchName: 'بازار', scopeType: 1, scopeId: '150002',
    keys: ['facility.companies.view', 'facility.companies.create', 'admin.users.read'],
  };

  it('Panel/Profile: کلیدها با دامنهٔ کاربر به Me و منوی تب‌ها تبدیل می‌شوند', async () => {
    const fetch = vi.fn(async (_url: string, _init?: RequestInit) => json(200, { isSuccess: true, statusCode: 200, data: panelMe }));
    vi.stubGlobal('fetch', fetch);
    const api = createHttpPanelApi();
    const me = await api.auth.me();
    expect(me).toMatchObject({ id: 3, userName: 'branch.test', branchCode: '150002' });
    expect(me.permissions).toContainEqual({ key: 'facility.companies.create', scopes: [{ scopeType: 1, scopeId: '150002' }] });
    expect((await api.auth.menu()).map((m) => [m.url, m.requiredPermission])).toEqual([
      ['/companies', 'facility.companies.view'], ['/user-management', 'admin.users.read'],
    ]);
    expect(fetch.mock.calls.every((c) => c[0] === '/api/admin/Panel/Profile')).toBe(true);
  });

  it('UserManagement: PagedResult و فعال/غیرفعال به مسیرهای Identity نگاشت می‌شوند', async () => {
    const fetch = vi.fn(async (_url: string, _init?: RequestInit) => json(200, { isSuccess: true, data: { items: [
      { id: 5, userName: 'hr.test', email: null, personId: 9, isActive: true, creationTime: '2026-10-01T00:00:00' },
    ], total: 1, page: 1, pageSize: 20 } }));
    vi.stubGlobal('fetch', fetch);
    const api = createHttpPanelApi();
    const r = await api.users.search({ term: 'hr' });
    expect(r).toMatchObject({ totalCount: 1, items: [{ id: 5, userName: 'hr.test', isActive: true, roles: [] }] });
    await api.users.setActive(5, false);
    expect(fetch.mock.calls.map((c) => [c[1]?.method, c[0]])).toEqual([
      ['GET', '/api/admin/UserManagement/PanelUsers?term=hr&page=1&pageSize=20'],
      ['PUT', '/api/admin/UserManagement/PanelUsers/5/Active?isActive=false'],
    ]);
    await api.users.resetPassword(5, 'Aa123456');
    await api.users.revokeSessions(5);
    expect(fetch.mock.calls.slice(2).map((c) => [c[1]?.method, c[0], c[1]?.body])).toEqual([
      ['POST', '/api/admin/UserManagement/PanelUsers/5/ResetPassword', JSON.stringify({ newPassword: 'Aa123456' })],
      ['POST', '/api/admin/UserManagement/PanelUsers/5/RevokeSessions', undefined],
    ]);
    // نسخهٔ API: UserManagement و Authentication ← x-api-version: 2؛ Panel/Profile و Facility بدون هدر
    expect(fetch.mock.calls.every((c) => (c[1]?.headers as Record<string, string>)['x-api-version'] === '2')).toBe(true);
    await expect(api.users.updateOverrides(5, [], '')).rejects.toMatchObject({ status: 501 });
  });

  it('تعریف کاربر: POST PanelUsers با roleIds و شرکت نقش شرکت، بعد جزئیات با دامنهٔ نقش', async () => {
    const detail = {
      id: 12, userName: 'alfa.hr', email: 'alfa.hr@panel.local', personId: 30, isActive: true, creationTime: '2026-10-22T00:00:00',
      fullName: 'منابع انسانی آلفا', userCode: 'U12', branchCode: '150002', branchName: 'بازار', companyId: '1',
      roles: [{ roleId: 5, persianTitle: 'منابع انسانی شرکت', allowedScopeType: 2 }],
    };
    const fetch = vi.fn(async (url: string, _init?: RequestInit) =>
      json(200, { isSuccess: true, data: url.endsWith('/PanelUsers') ? 12 : detail }));
    vi.stubGlobal('fetch', fetch);
    const api = createHttpPanelApi();
    const created = await api.users.create({
      userName: 'alfa.hr', password: 'Aa123456', fullName: 'منابع انسانی آلفا', userCode: 'U12', branchCode: '150002', branchName: 'بازار',
      assignments: [{ roleId: 5, scope: { scopeType: 2, scopeId: '1' } }],
    });
    expect(JSON.parse(fetch.mock.calls[0][1]?.body as string)).toMatchObject({ userName: 'alfa.hr', roleIds: [5], companyId: '1', branchCode: '150002' });
    expect(fetch.mock.calls.map((c) => [c[1]?.method, c[0]])).toEqual([
      ['POST', '/api/admin/UserManagement/PanelUsers'], ['GET', '/api/admin/UserManagement/PanelUsers/12'],
    ]);
    expect(created.roles).toEqual([{ roleId: 5, roleTitle: 'منابع انسانی شرکت', scopeType: 2, scopeId: '1' }]);
    expect(created).toMatchObject({ fullName: 'منابع انسانی آلفا', userCode: 'U12', branchCode: '150002' });
  });

  it('ورود و کپچا با x-api-version: 2؛ Panel/Profile بدون هدر', async () => {
    const fetch = vi.fn(async (_url: string, _init?: RequestInit) => json(200, { isSuccess: true, data: {} }));
    vi.stubGlobal('fetch', fetch);
    const api = createHttpPanelApi();
    await api.auth.captcha();
    await api.auth.me().catch(() => undefined);
    const headers = fetch.mock.calls.map((c) => [c[0], (c[1]?.headers as Record<string, string>)['x-api-version']]);
    expect(headers).toEqual([['/api/admin/Authentication/Generate', '2'], ['/api/admin/Panel/Profile', undefined]]);
  });

  it('صف و تصمیم شعبهٔ دیجیتال به Endpointهای DigitalApprovals می‌روند', async () => {
    const fetch = vi.fn(async (_url: string, _init?: RequestInit) => json(200, { isSuccess: true, data: { items: [], totalCount: 0, page: 1, pageSize: 100 } }));
    vi.stubGlobal('fetch', fetch);
    const api = createHttpPanelApi();
    await api.approvals.digitalQueue({ companyId: 3 });
    await api.approvals.digitalDecide({ requestIds: [1], decision: 1 });
    expect(fetch.mock.calls.map((c) => [c[1]?.method, c[0]])).toEqual([
      ['GET', '/api/facility/DigitalApprovals?pageSize=100&companyId=3'],
      ['POST', '/api/facility/DigitalApprovals/Decisions'],
    ]);
  });
});

describe('HttpPanelApi — JWT در هدر Bearer (بدون کوکی)', () => {
  afterEach(() => { vi.unstubAllGlobals(); setAuthToken(null); });

  const ok = (data: unknown) => json(200, { isSuccess: true, statusCode: 200, data });
  const sentHeaders = (fetch: ReturnType<typeof vi.fn>, call: number) => (fetch.mock.calls[call][1] as RequestInit).headers as Record<string, string>;

  it('بعد از ورود، توکن در هدر Authorization: Bearer می‌رود و کوکی فرستاده نمی‌شود', async () => {
    const fetch = vi.fn(async (url: string, _init?: RequestInit) => (String(url).endsWith('/Authentication/Login') ? ok({ token: 'jwt-abc' }) : ok([])));
    vi.stubGlobal('fetch', fetch);
    const api = createHttpPanelApi();

    await api.auth.login({ username: 'u', password: 'p', captchaToken: 't', captchaValue: 'v' });
    expect(getAuthToken()).toBe('jwt-abc');

    await api.auth.me().catch(() => undefined);
    expect(sentHeaders(fetch, 1).Authorization).toBe('Bearer jwt-abc');
    expect((fetch.mock.calls[1][1] as RequestInit).credentials).toBe('omit');
  });

  it('درخواست ورود هنوز توکنی ندارد و با خروج توکن پاک می‌شود', async () => {
    const fetch = vi.fn(async () => ok({ token: 'jwt-xyz' }));
    vi.stubGlobal('fetch', fetch);
    const api = createHttpPanelApi();

    await api.auth.login({ username: 'u', password: 'p', captchaToken: 't', captchaValue: 'v' });
    expect(sentHeaders(fetch, 0).Authorization).toBeUndefined();

    await api.auth.logout();
    expect(getAuthToken()).toBeNull();
    expect(sessionStorage.getItem('panel.token')).toBeNull();
  });

  it('پاسخ ۴۰۱ توکن را پاک می‌کند تا ورود دوباره خواسته شود', async () => {
    setAuthToken('expired-jwt');
    vi.stubGlobal('fetch', vi.fn(async () => json(401, { isSuccess: false })));
    await expect(createHttpPanelApi().auth.me()).rejects.toMatchObject({ status: 401 });
    expect(getAuthToken()).toBeNull();
  });
});