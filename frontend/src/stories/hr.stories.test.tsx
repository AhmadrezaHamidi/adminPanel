import { screen, waitFor, within } from '@testing-library/react';
import { createSeed, jalaliAddMonths } from '../mock/state';
import { apiAs, file, openPanelAs, openTab, row, tableText, TODAY, USERS } from '../test/utils';

// ۴.۴ داستان‌های کاربری منابع انسانی شرکت (شرکت آلفا)

describe('منابع انسانی شرکت', () => {
  it('US-E1: فقط پرسنل شرکت خودش را می‌بیند؛ انتخاب شرکت قفل است', async () => {
    const { user } = await openPanelAs(USERS.hr);
    await openTab(user, 'پرسنل شرکت');
    const picker = await screen.findByLabelText('انتخاب شرکت');
    await waitFor(() => expect(picker).toHaveDisplayValue('شرکت آلفا'));
    expect(picker).toBeDisabled();
    await screen.findByRole('table', { name: 'پرسنل' });
    expect(tableText('پرسنل')).toContain('علی محمدی');
    expect(tableText('پرسنل')).not.toContain('امیر نوری'); // شرکت گاما
  });

  it('US-E2: پرسنل را دستی معرفی می‌کند ← «در انتظار تأیید مدیر شرکت»', async () => {
    const { user } = await openPanelAs(USERS.hr);
    await openTab(user, 'پرسنل شرکت');
    await user.click(await screen.findByRole('button', { name: 'افزودن پرسنل' }));
    const d = screen.getByRole('dialog');
    await user.type(within(d).getByLabelText('نام و نام خانوادگی'), 'کامران صادقی');
    await user.type(within(d).getByLabelText('کد ملی'), '0012345678');
    await user.type(within(d).getByLabelText('شماره موبایل'), '0912000');
    await user.type(within(d).getByLabelText('کد پرسنلی'), 'P900');
    await user.type(within(d).getByLabelText('تاریخ استخدام (شمسی)'), '1402/01/15');
    await user.click(within(d).getByRole('button', { name: 'ثبت پرسنل' }));
    expect(await within(d).findByRole('alert')).toHaveTextContent('موبایل');
    await user.type(within(d).getByLabelText('شماره موبایل'), '1234');
    await user.click(within(d).getByRole('button', { name: 'ثبت پرسنل' }));
    await waitFor(() => expect(row('پرسنل', 'کامران صادقی')).toHaveTextContent('در انتظار تأیید مدیر شرکت'));
  });

  it('US-E2: بارگذاری گروهی با فایل نمونه؛ ردیف نامعتبر گزارش می‌شود', async () => {
    const { user } = await openPanelAs(USERS.hr);
    await openTab(user, 'پرسنل شرکت');
    expect(await screen.findByRole('button', { name: 'دانلود نمونه فایل' })).toBeInTheDocument();
    const csv = 'نام و نام خانوادگی,کد ملی,موبایل,کد پرسنلی,تاریخ استخدام,اولویت تخصیص\nلیلا امینی,0098765432,09351112233,P501,1401/05/10,7\nبدون کد,123,0912,P502,1401/05/10,8\n';
    await user.upload(screen.getByLabelText('آپلود فایل اکسل پرسنل'), file('staff.csv', csv, 'text/csv'));
    const result = await screen.findByRole('status');
    expect(result).toHaveTextContent('۱ نفر از ۲ ردیف ثبت شد');
    expect(result).toHaveTextContent('ردیف ۳: کد ملی باید ۱۰ رقم باشد');
    expect(row('پرسنل', 'لیلا امینی')).toHaveTextContent('در انتظار تأیید مدیر شرکت');
  });

  it('US-E3: علت رد را می‌بیند و فرد ردشده را اصلاح و دوباره ارسال می‌کند', async () => {
    const { user } = await openPanelAs(USERS.hr);
    await openTab(user, 'پرسنل شرکت');
    await screen.findByRole('table', { name: 'پرسنل' });
    expect(row('پرسنل', 'نرگس موسوی')).toHaveTextContent('علت رد: اطلاعات نادرست');
    await user.click(screen.getByRole('button', { name: 'اصلاح و ارسال دوباره نرگس موسوی' }));
    const d = await screen.findByRole('dialog');
    const mobile = within(d).getByLabelText('شماره موبایل');
    await user.clear(mobile);
    await user.type(mobile, '09129998877');
    await user.click(within(d).getByRole('button', { name: 'ثبت پرسنل' }));
    await waitFor(() => expect(row('پرسنل', 'نرگس موسوی')).toHaveTextContent('در انتظار تأیید مدیر شرکت'));
  });

  it('US-E3: فرد استفاده‌شده در وام قابل ویرایش و حذف نیست', async () => {
    const { user } = await openPanelAs(USERS.hr);
    await openTab(user, 'پرسنل شرکت');
    await screen.findByRole('table', { name: 'پرسنل' });
    expect(row('پرسنل', 'علی محمدی')).toHaveTextContent('در درخواست وام استفاده شده');
    expect(screen.queryByRole('button', { name: 'حذف علی محمدی' })).not.toBeInTheDocument();
  });

  it('US-E4: بنر وضعیت و اعتبار هر طرح را قبل از ثبت می‌بیند', async () => {
    const { user } = await openPanelAs(USERS.hr);
    await openTab(user, 'تخصیص وام');
    expect(await screen.findByText('شرکت مجاز به ثبت درخواست وام در این ماه است.')).toBeInTheDocument();
    expect(screen.getByRole('table', { name: 'اعتبار طرح‌ها' })).toHaveTextContent('قرض‌الحسنه');
  });

  it('US-E4: روزی غیر از روز افتتاح حساب ← بنر هشدار و ثبت بسته است', async () => {
    const state = createSeed(TODAY);
    state.companies[0].accountOpeningDate = jalaliAddMonths(TODAY, -3, 5);
    const { user } = await openPanelAs(USERS.hr, { state });
    await openTab(user, 'تخصیص وام');
    expect(await screen.findByText(/امروز روز مجاز انتقال اعتبار نیست.*روز «۵»/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'ثبت درخواست برای پرسنل انتخاب‌شده' })).toBeDisabled();
  });

  it('US-E5: هینت زنده — مبلغ به حروف، مجاز/غیرمجاز بودن مجموع و تعداد انتخاب‌شده', async () => {
    const { user } = await openPanelAs(USERS.hr);
    await openTab(user, 'تخصیص وام');
    const hints = await screen.findByTestId('loan-hints');
    await waitFor(() => expect(hints).toHaveTextContent('اعتبار قابل استفاده این طرح در این ماه'));

    await user.type(screen.getByLabelText('مبلغ وام برای هر نفر (ریال)'), '100000000');
    expect(screen.getByText('ده میلیون تومان')).toBeInTheDocument();
    await waitFor(() => expect(hints).toHaveTextContent('حداکثر می‌توانید به ۷ نفر'));

    await user.click(await screen.findByRole('checkbox', { name: 'انتخاب رضا کریمی' }));
    expect(screen.getByText(/(۱ نفر انتخاب‌شده)/)).toBeInTheDocument();
    await waitFor(() => expect(hints).toHaveTextContent('— مجاز است'));
    expect(screen.getByRole('button', { name: 'ثبت درخواست برای پرسنل انتخاب‌شده' })).toBeEnabled();

    const amount = screen.getByLabelText('مبلغ وام برای هر نفر (ریال)');
    await user.clear(amount);
    await user.type(amount, '900000000');
    await waitFor(() => expect(hints).toHaveTextContent('بیشتر از اعتبار باقی‌مانده این طرح است'));
    expect(screen.getByRole('button', { name: 'ثبت درخواست برای پرسنل انتخاب‌شده' })).toBeDisabled();
  });

  it('US-E2 (ثبت اولیه): منابع انسانی درخواست ثبت می‌کند ولی لغو و تأیید ندارد', async () => {
    const api = await apiAs(createSeed(TODAY), USERS.hr);
    const batch = await api.loans.create(1, { planId: 1, baseDate: TODAY, mode: 1, amount: 20_000_000, items: [{ personnelId: 103 }] });
    expect(batch.requests[0].status).toBe(1);
    expect(batch.requests[0].canCancel).toBe(false);
    await expect(api.approvals.managerDecide({ requestIds: [batch.requests[0].id], decision: 1 })).rejects.toMatchObject({ status: 403 });
  });
});
