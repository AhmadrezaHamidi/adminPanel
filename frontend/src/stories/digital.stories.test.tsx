import { screen, waitFor, within } from '@testing-library/react';
import { createSeed } from '../mock/state';
import { apiAs, openPanelAs, openTab, row, tableText, TODAY, USERS } from '../test/utils';

// ۴.۲ داستان‌های کاربری شعبهٔ دیجیتال

describe('شعبهٔ دیجیتال', () => {
  it('US-C1: همهٔ شرکت‌ها و شعب را می‌بیند ولی دکمهٔ عملیاتی ندارد', async () => {
    const { user } = await openPanelAs(USERS.digital);
    await openTab(user, 'مدیریت شرکت‌ها');
    expect(await screen.findByText(/۳ شرکت فعال از ۳/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: '+ ثبت شرکت جدید' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /لغو قرارداد/ })).not.toBeInTheDocument();

    await openTab(user, 'تأیید اعتبارات');
    await screen.findByRole('table', { name: 'صف تأیید' });
    expect(await screen.findByRole('cell', { name: 'شرکت گاما' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /^تأیید / })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'تأیید گروهی' })).not.toBeInTheDocument();
  });

  it('US-C2: اگر ادمین دسترسی تأیید را به کاربر بدهد، دکمهٔ تأیید ظاهر می‌شود', async () => {
    const state = createSeed(TODAY);
    const admin = await apiAs(state, USERS.admin);
    const matrix = await admin.users.accessMatrix();
    const approve = matrix.permissions.find((p) => p.key === 'facility.credit-approval.approve')!;
    const digital = (await admin.users.search({ term: 'digital' })).items[0];
    await admin.users.updateOverrides(digital.id, [{ permissionId: approve.id, effect: 1, scope: { scopeType: 0 } }], (await admin.users.get(digital.id)).rowVersion);

    const { user } = await openPanelAs(USERS.digital, { state });
    await openTab(user, 'تأیید اعتبارات');
    expect(await screen.findByRole('button', { name: 'تأیید زهرا احمدی' })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'رد زهرا احمدی' })).not.toBeInTheDocument();
  });

  it('US-C3: داشبورد کامل با خروجی، گزارش تغییرات بدون بازگردانی', async () => {
    const state = createSeed(TODAY);
    const branch = await apiAs(state, USERS.branch);
    const bal = await branch.companies.balances(1);
    await branch.companies.saveBalances(1, [{ month: bal.months[0].month, averageBalance: 8_000_000_000 }], bal.rowVersion);

    const { user } = await openPanelAs(USERS.digital, { state });
    await openTab(user, 'داشبورد مدیریتی');
    expect(await screen.findByTestId('kpi-active')).toHaveTextContent('۳');
    expect(screen.getByRole('button', { name: 'خروجی شرکت‌ها' })).toBeInTheDocument();
    expect(screen.getByLabelText('اعتبار در برابر تخصیص').textContent).toContain('شعبه 150002');

    await openTab(user, 'گزارش تغییرات');
    expect(await screen.findByRole('row', { name: /ثبت میانگین موجودی/ })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /بازگردانی/ })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'خروجی اکسل گزارش' })).toBeInTheDocument();
  });

  it('US-C4: ماتریس دسترسی و فهرست کاربران را فقط می‌بیند', async () => {
    const { user } = await openPanelAs(USERS.digital);
    await openTab(user, 'مدیریت کاربران');
    expect(await screen.findByRole('table', { name: 'کاربران' })).toHaveTextContent('admin');
    expect(screen.queryByRole('button', { name: 'افزودن کاربر' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /ویرایش / })).not.toBeInTheDocument();
    const matrix = await screen.findByRole('table', { name: 'ماتریس دسترسی نقش‌ها' });
    await waitFor(() => within(matrix).getAllByRole('checkbox').forEach((c) => expect(c).toBeDisabled()));
    expect(screen.queryByRole('button', { name: 'ذخیره دسترسی نقش‌ها' })).not.toBeInTheDocument();
  });

  /** مرحلهٔ دیجیتال روشن؛ ۱۰۰۲ (آلفا، زهرا احمدی) و ۱۰۰۳ (گاما، امیر نوری) در تأیید اعتبارات تأیید شده‌اند. */
  async function pendingDigitalSeed() {
    const state = createSeed(TODAY);
    state.basicInfo.digitalApprovalEnabled = true;
    await (await apiAs(state, USERS.branch)).approvals.creditDecide({ requestIds: [1002], decision: 1 });
    await (await apiAs(state, USERS.branch2)).approvals.creditDecide({ requestIds: [1003], decision: 1 });
    return state;
  }

  it('US-C5: با روشن بودن مرحله، تأیید اعتبارات به صف دیجیتال می‌رود و کاربر شعبه دیگر دکمه ندارد', async () => {
    const state = await pendingDigitalSeed();
    expect(state.loans.find((l) => l.id === 1002)!.status).toBe(5);

    const { user } = await openPanelAs(USERS.branch, { state });
    await openTab(user, 'تأیید اعتبارات');
    await screen.findByText('زهرا احمدی');
    expect(row('صف تأیید', 'زهرا احمدی')).toHaveTextContent('در انتظار تأیید شعبهٔ دیجیتال');
    expect(screen.queryByRole('button', { name: 'تأیید زهرا احمدی' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: /^تأیید شعبهٔ دیجیتال/ })).not.toBeInTheDocument();
  });

  it('US-C5: شعبهٔ دیجیتال صف همهٔ شعب را با عدد روی تب می‌بیند و تکی تأیید می‌کند', async () => {
    const { user, backend } = await openPanelAs(USERS.digital, { state: await pendingDigitalSeed() });
    expect(await screen.findByRole('link', { name: /^تأیید شعبهٔ دیجیتال/ })).toHaveTextContent('۲');
    await openTab(user, 'تأیید شعبهٔ دیجیتال');
    await screen.findByText('امیر نوری');
    expect(tableText('صف تأیید')).toContain('زهرا احمدی');
    expect(tableText('صف تأیید')).not.toContain('علی محمدی'); // هنوز در انتظار مدیر شرکت

    await user.click(screen.getByRole('button', { name: 'تأیید زهرا احمدی' }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'ثبت تأیید' }));
    await waitFor(() => expect(backend.state.loans.find((l) => l.id === 1002)!.status).toBe(7));
    expect(await screen.findByText(/۱ درخواست ثبت شد/)).toBeInTheDocument();
    await waitFor(() => expect(tableText('صف تأیید')).not.toContain('زهرا احمدی'));
  });

  it('US-C6: رد گروهی دیجیتال بدون دلیل و توضیح ممکن نیست؛ با دلیل همه رد می‌شوند', async () => {
    const { user, backend } = await openPanelAs(USERS.digital, { state: await pendingDigitalSeed() });
    await openTab(user, 'تأیید شعبهٔ دیجیتال');
    await user.click(await screen.findByRole('checkbox', { name: 'انتخاب همه' }));
    await user.click(screen.getByRole('button', { name: 'رد گروهی' }));
    const d = screen.getByRole('dialog');
    await user.click(within(d).getByRole('button', { name: 'ثبت رد' }));
    expect(within(d).getByRole('alert')).toHaveTextContent('دلیل رد');
    await user.selectOptions(within(d).getByLabelText('دلیل رد'), 'پایین بودن رتبه اعتباری');
    await user.type(within(d).getByLabelText('توضیحات (الزامی)'), 'کنترل نهایی');
    await user.click(within(d).getByRole('button', { name: 'ثبت رد' }));
    await waitFor(() => expect(backend.state.loans.filter((l) => l.id === 1002 || l.id === 1003).map((l) => l.status)).toEqual([6, 6]));
    expect(backend.state.loans.find((l) => l.id === 1002)!.description).toBe('پایین بودن رتبه اعتباری — کنترل نهایی');
  });

  it('US-C7: با خاموش بودن مرحله، تأیید اعتبارات نهایی است و صف دیجیتال خالی است', async () => {
    const state = createSeed(TODAY);
    await (await apiAs(state, USERS.branch)).approvals.creditDecide({ requestIds: [1002], decision: 1 });
    expect(state.loans.find((l) => l.id === 1002)!.status).toBe(7);

    const { user } = await openPanelAs(USERS.digital, { state });
    await openTab(user, 'تأیید شعبهٔ دیجیتال');
    expect(await screen.findByText('درخواستی وجود ندارد.')).toBeInTheDocument();
    expect(screen.queryByRole('checkbox', { name: 'انتخاب همه' })).not.toBeInTheDocument();
  });
});
