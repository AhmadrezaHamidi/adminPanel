import { ApiError } from './PanelApi';
import { vi } from 'vitest';
import { createHttpPanelApi, errorMessage, unwrap } from './HttpPanelApi';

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

  it('Panel/Me: کلیدها با دامنهٔ کاربر به Me و منوی تب‌ها تبدیل می‌شوند', async () => {
    const fetch = vi.fn(async (_url: string, _init?: RequestInit) => json(200, { isSuccess: true, statusCode: 200, data: panelMe }));
    vi.stubGlobal('fetch', fetch);
    const api = createHttpPanelApi();
    const me = await api.auth.me();
    expect(me).toMatchObject({ id: 3, userName: 'branch.test', branchCode: '150002' });
    expect(me.permissions).toContainEqual({ key: 'facility.companies.create', scopes: [{ scopeType: 1, scopeId: '150002' }] });
    expect((await api.auth.menu()).map((m) => [m.url, m.requiredPermission])).toEqual([
      ['/companies', 'facility.companies.view'], ['/user-management', 'admin.users.read'],
    ]);
    expect(fetch.mock.calls.every((c) => c[0] === '/api/admin/Panel/Me')).toBe(true);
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
    await expect(api.users.resetPassword(5, 'x')).rejects.toMatchObject({ status: 501 });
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
