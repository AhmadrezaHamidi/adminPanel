import { screen, waitFor, within } from '@testing-library/react';
import { createSeed } from '../mock/state';
import { apiAs, openPanelAs, openTab, TODAY, USERS } from '../test/utils';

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

  // ماتریس سند: «مدیریت کاربران — ویرایش/ افزودن/ غیرفعالسازی» برای شعبهٔ دیجیتال (بر US-C4 «فقط مشاهده» مقدم است)
  it('ماتریس سند: کاربران و ماتریس دسترسی را ویرایش می‌کند', async () => {
    const { user } = await openPanelAs(USERS.digital);
    await openTab(user, 'مدیریت کاربران');
    expect(await screen.findByRole('table', { name: 'کاربران' })).toHaveTextContent('admin');
    expect(screen.getByRole('button', { name: 'افزودن کاربر' })).toBeInTheDocument();
    expect(screen.getAllByRole('button', { name: /ویرایش / }).length).toBeGreaterThan(0);
    const matrix = await screen.findByRole('table', { name: 'ماتریس دسترسی نقش‌ها' });
    await waitFor(() => within(matrix).getAllByRole('checkbox').forEach((c) => expect(c).toBeEnabled()));
    expect(screen.getByRole('button', { name: 'ذخیره دسترسی نقش‌ها' })).toBeInTheDocument();
  });

  it('حالت واقعی (Identity): تعریف/ویرایش/رمز/خروج اجباری هست؛ دسترسی جدای کاربر و لاگ امنیتی نیست', async () => {
    const { user } = await openPanelAs(USERS.admin, { fullAdmin: false });
    await openTab(user, 'مدیریت کاربران');
    expect(await screen.findByRole('table', { name: 'کاربران' })).toHaveTextContent('admin');
    expect(screen.getAllByRole('button', { name: /^(غیرفعال‌سازی|فعال‌سازی) / }).length).toBeGreaterThan(0);
    expect(screen.getByRole('button', { name: 'افزودن کاربر' })).toBeInTheDocument();
    for (const name of [/^ویرایش /, /^بازنشانی رمز /, /^خروج اجباری /])
      expect(screen.getAllByRole('button', { name }).length).toBeGreaterThan(0);
    expect(screen.queryByRole('button', { name: /^دسترسی‌های / })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'ذخیره دسترسی نقش‌ها' })).toBeInTheDocument();

    await openTab(user, 'گزارش تغییرات');
    const kind = await screen.findByRole('combobox', { name: 'نوع عملیات' });
    expect(within(kind).queryByRole('option', { name: 'مربوط به کاربران' })).not.toBeInTheDocument();
  });

  it('بدون admin.roles.write دکمه‌های نوشتن مخفی و ماتریس فقط‌خواندنی است', async () => {
    const state = createSeed(TODAY);
    const admin = await apiAs(state, USERS.admin);
    const matrix = await admin.users.accessMatrix();
    const role = matrix.roles.find((r) => r.persianTitle.includes('دیجیتال'))!;
    const writes = new Set(matrix.permissions.filter((p) => p.key === 'admin.users.write' || p.key === 'admin.roles.write').map((p) => p.id));
    await admin.users.saveAccessMatrix([{ roleId: role.roleId, rowVersion: role.rowVersion, permissionIds: role.permissionIds.filter((id) => !writes.has(id)) }]);

    const { user } = await openPanelAs(USERS.digital, { state });
    await openTab(user, 'مدیریت کاربران');
    expect(await screen.findByRole('table', { name: 'کاربران' })).toHaveTextContent('admin');
    expect(screen.queryByRole('button', { name: 'افزودن کاربر' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /ویرایش / })).not.toBeInTheDocument();
    const grid = await screen.findByRole('table', { name: 'ماتریس دسترسی نقش‌ها' });
    await waitFor(() => within(grid).getAllByRole('checkbox').forEach((c) => expect(c).toBeDisabled()));
    expect(screen.queryByRole('button', { name: 'ذخیره دسترسی نقش‌ها' })).not.toBeInTheDocument();
  });
});
