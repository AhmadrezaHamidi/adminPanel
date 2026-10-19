import { screen, waitFor, within } from '@testing-library/react';
import { createSeed } from '../mock/state';
import { apiAs, openPanelAs, openTab, row, tableText, TODAY, USERS } from '../test/utils';

// ۴.۵ داستان‌های کاربری مدیر شرکت (شرکت آلفا)

describe('مدیر شرکت', () => {
  it('US-D1: افراد معرفی‌شده را گروهی تأیید می‌کند', async () => {
    const { user, backend } = await openPanelAs(USERS.manager);
    await openTab(user, 'پرسنل شرکت');
    await user.click(await screen.findByRole('button', { name: 'انتخاب همهٔ در انتظار' }));
    await user.click(screen.getByRole('button', { name: 'تأیید گروهی' }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'ثبت تأیید' }));
    await waitFor(() => expect(row('پرسنل', 'حسین رضایی')).toHaveTextContent('تأییدشده'));
    expect(backend.state.personnel.find((p) => p.fullName === 'حسین رضایی')!.history.at(-1)!.to).toBe(2);
  });

  it('US-D1: رد فرد با دلیل؛ منابع انسانی علت را می‌بیند', async () => {
    const state = createSeed(TODAY);
    const { user } = await openPanelAs(USERS.manager, { state });
    await openTab(user, 'پرسنل شرکت');
    await user.click(await screen.findByRole('checkbox', { name: 'انتخاب حسین رضایی' }));
    await user.click(screen.getByRole('button', { name: 'رد گروهی' }));
    const d = screen.getByRole('dialog');
    await waitFor(() => expect(within(d).getAllByRole('option').length).toBeGreaterThan(1));
    await user.selectOptions(within(d).getByLabelText(/^دلیل رد/), 'عدم احراز شرایط');
    await user.type(within(d).getByLabelText('توضیحات (اختیاری)'), 'سابقهٔ کار کافی نیست');
    await user.click(within(d).getByRole('button', { name: 'ثبت رد' }));
    await waitFor(() => expect(row('پرسنل', 'حسین رضایی')).toHaveTextContent('علت رد: عدم احراز شرایط'));
    const hr = await apiAs(state, USERS.hr);
    expect((await hr.personnel.search({ companyId: 1 })).items.find((p) => p.fullName === 'حسین رضایی')!.rejectReason).toBe('عدم احراز شرایط');
  });

  it('US-D2 و US-D3: بنر و اعتبار را می‌بیند و برای دو نفر با مبلغ متفاوت درخواست ثبت می‌کند', async () => {
    const { user, backend } = await openPanelAs(USERS.manager);
    await openTab(user, 'تخصیص وام');
    expect(await screen.findByText('شرکت مجاز به ثبت درخواست وام در این ماه است.')).toBeInTheDocument();
    await user.click(screen.getByRole('radio', { name: 'مبلغ متفاوت برای هرکس' }));
    await user.click(await screen.findByRole('checkbox', { name: 'انتخاب رضا کریمی' }));
    await user.click(screen.getByRole('checkbox', { name: 'انتخاب مریم حسینی' }));
    const hints = screen.getByTestId('loan-hints');
    await waitFor(() => expect(hints).toHaveTextContent('برای همه پرسنل انتخاب‌شده، مبلغ وام را'));
    await user.type(screen.getByLabelText('مبلغ رضا کریمی'), '30000000');
    await user.type(screen.getByLabelText('مبلغ مریم حسینی'), '45000000');
    await waitFor(() => expect(hints).toHaveTextContent('مجموع مبالغ ۲ نفر'));
    await user.click(screen.getByRole('button', { name: 'ثبت درخواست برای پرسنل انتخاب‌شده' }));
    expect(await screen.findByText(/درخواست ثبت شد/)).toBeInTheDocument();
    const created = backend.state.loans.filter((l) => [103, 104].includes(l.personnelId));
    expect(created.map((l) => l.amount).sort()).toEqual([30_000_000, 45_000_000]);
    // درخواستی که خود مدیر ثبت می‌کند به صف تأیید خودش نمی‌رود و مستقیم در «تأیید اعتبارات» است.
    expect(created.every((l) => l.status === 3)).toBe(true);
  });

  it('US-D4: فرد را قبل از تصمیم از درخواست حذف می‌کند', async () => {
    const { user, backend } = await openPanelAs(USERS.manager);
    await openTab(user, 'تخصیص وام');
    await user.click(await screen.findByRole('button', { name: 'حذف علی محمدی از درخواست' }));
    await waitFor(() => expect(backend.state.loans.find((l) => l.id === 1001)!.status).toBe(8));
  });

  it('US-D5: درخواست را قبل از تأیید اعتبارات با دلیل لغو می‌کند؛ بعد از تأیید دکمه نیست', async () => {
    const state = createSeed(TODAY);
    const { user } = await openPanelAs(USERS.manager, { state });
    await openTab(user, 'تخصیص وام');
    await user.click(await screen.findByRole('button', { name: 'لغو درخواست زهرا احمدی' }));
    const d = screen.getByRole('dialog');
    await waitFor(() => expect(within(d).getAllByRole('option').length).toBeGreaterThan(1));
    await user.selectOptions(within(d).getByLabelText('دلیل لغو'), 'انصراف متقاضی');
    await user.type(within(d).getByLabelText('توضیحات'), 'انصراف کتبی همکار');
    await user.click(within(d).getByRole('button', { name: 'ثبت لغو' }));
    await waitFor(() => expect(row('درخواست‌های وام', 'زهرا احمدی')).toHaveTextContent('لغوشده'));
    expect(screen.queryByRole('button', { name: 'لغو درخواست زهرا احمدی' })).not.toBeInTheDocument();

    state.loans.find((l) => l.id === 1001)!.status = 7; // تأییدشده
    const api = await apiAs(state, USERS.manager);
    await expect(api.loans.cancel(1001, 31, 'دیگر دیر است')).rejects.toThrow(/لغو ممکن نیست/);
  });

  it('US-D6: هینت «حداکثر تا N نفر با این مبلغ قابل پوشش است»', async () => {
    const { user } = await openPanelAs(USERS.manager);
    await openTab(user, 'تخصیص وام');
    await user.type(await screen.findByLabelText('مبلغ وام برای هر نفر (ریال)'), '200000000');
    await user.click(await screen.findByRole('checkbox', { name: 'انتخاب رضا کریمی' }));
    await waitFor(() => expect(screen.getByTestId('loan-hints')).toHaveTextContent('حداکثر تا ۳ نفر با این مبلغ قابل پوشش است'));
  });

  it('US-D7: داشبورد و گزارش تغییرات فقط شرکت خودش', async () => {
    const { user } = await openPanelAs(USERS.manager);
    await openTab(user, 'داشبورد مدیریتی');
    expect(await screen.findByTestId('kpi-active')).toHaveTextContent('۱');
    expect(screen.getByLabelText('اعتبار در برابر تخصیص')).toHaveTextContent('شرکت آلفا');
    expect(screen.getByLabelText('اعتبار در برابر تخصیص')).not.toHaveTextContent('شرکت بتا');
  });

  it('تب «تأیید مدیر شرکت»: تأیید ← درخواست به صف «تأیید اعتبارات» کاربر شعبه می‌رود', async () => {
    const state = createSeed(TODAY);
    const { user } = await openPanelAs(USERS.manager, { state });
    await openTab(user, 'تأیید مدیر شرکت');
    await user.click(await screen.findByRole('button', { name: 'تأیید علی محمدی' }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'ثبت تأیید' }));
    await waitFor(() => expect(tableText('صف تأیید')).not.toContain('علی محمدی'));

    const branch = await apiAs(state, USERS.branch);
    expect((await branch.approvals.creditQueue({})).items.map((r) => r.personnelName)).toContain('علی محمدی');
  });
});
