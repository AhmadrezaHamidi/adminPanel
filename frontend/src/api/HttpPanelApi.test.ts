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

  it('SecurityAudit: createdAt / beforeJson / afterJson به نام‌های فرانت تبدیل می‌شوند', async () => {
    const fetch = vi.fn(async (_url: string, _init?: RequestInit) => json(200, { isSuccess: true, data: { items: [
      { id: 7, action: 'Login.Succeeded', actorPanelUserId: 1, actorName: 'مدیر', targetType: 'PanelUser', targetId: '1', beforeJson: null, afterJson: '{"a":1}', ip: '::1', createdAt: '2026-10-12T08:00:00Z' },
    ], totalCount: 1, page: 1, pageSize: 50 } }));
    vi.stubGlobal('fetch', fetch);
    const r = await createHttpPanelApi().users.securityAudit({ page: 1, pageSize: 50 });
    expect(r.items[0]).toEqual({ id: 7, at: '2026-10-12T08:00:00Z', action: 'Login.Succeeded', actorName: 'مدیر', targetType: 'PanelUser', targetId: '1', before: null, after: '{"a":1}' });
    expect(fetch.mock.calls[0][0]).toBe('/api/admin/PanelUserManagement/SecurityAudit?page=1&pageSize=50');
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
