import { ApiError } from './PanelApi';
import { errorMessage, unwrap } from './HttpPanelApi';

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
