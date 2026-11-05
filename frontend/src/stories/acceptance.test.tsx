import { screen, waitFor } from '@testing-library/react';
import { createSeed } from '../mock/state';
import { apiAs, openPanelAs, openTab, TODAY, USERS, visibleTabs, visit } from '../test/utils';

// معیارهای پذیرش «دسترسی و شخصی‌سازی داده‌ها» (بخش ۵ سند)

describe('معیار ۱ — هر نقش فقط تب‌های مجاز را می‌بیند؛ بقیه کاملاً مخفی‌اند', () => {
  it.each([
    [USERS.admin, ['اطلاعات پایه طرح', 'مدیریت شرکت‌ها', 'پرسنل شرکت', 'تخصیص وام', 'تأیید مدیر شرکت', 'تأیید اعتبارات', 'داشبورد مدیریتی', 'مدیریت کاربران', 'گزارش تغییرات']],
    [USERS.digital, ['مدیریت شرکت‌ها', 'پرسنل شرکت', 'تخصیص وام', 'تأیید مدیر شرکت', 'تأیید اعتبارات', 'داشبورد مدیریتی', 'مدیریت کاربران', 'گزارش تغییرات']],
    [USERS.branch, ['مدیریت شرکت‌ها', 'تخصیص وام', 'تأیید اعتبارات', 'داشبورد مدیریتی', 'گزارش تغییرات']],
    [USERS.manager, ['پرسنل شرکت', 'تخصیص وام', 'تأیید مدیر شرکت', 'داشبورد مدیریتی', 'گزارش تغییرات']],
    [USERS.hr, ['پرسنل شرکت', 'تخصیص وام']],
  ])('%s', async (userName, tabs) => {
    await openPanelAs(userName);
    expect(visibleTabs()).toEqual(tabs);
  });
});

describe('معیار ۳ — شعبهٔ دیجیتال همه بخش‌ها جز اطلاعات پایه را با دادهٔ همه شرکت‌ها می‌بیند', () => {
  it('سه شرکت از دو شعبه دیده می‌شود و تب اطلاعات پایه نیست', async () => {
    const { user } = await openPanelAs(USERS.digital);
    expect(visibleTabs()).not.toContain('اطلاعات پایه طرح');
    await openTab(user, 'مدیریت شرکت‌ها');
    for (const name of ['شرکت آلفا', 'شرکت بتا', 'شرکت گاما']) expect(await screen.findAllByText(name)).not.toHaveLength(0);
  });
});

describe('معیار ۴ — دستکاری URL دادهٔ دیگران را بارگذاری نمی‌کند', () => {
  it('کاربر شعبه با رفتن به آدرس «اطلاعات پایه» داخل نشست پیام «دسترسی ندارید» می‌بیند', async () => {
    await openPanelAs(USERS.branch);
    await visit('/basic-info');
    expect(await screen.findByRole('heading', { name: 'دسترسی ندارید' })).toBeInTheDocument();
  });

  it('ورود از آدرسی که در منوی کاربر نیست، او را به اولین تب خودش می‌برد (نه «دسترسی ندارید»)', async () => {
    await openPanelAs(USERS.hr, { path: '/basic-info' });
    // the redirect is two steps (/basic-info -> / -> first tab); under load the nav renders before the second one
    await waitFor(() => expect(screen.getByRole('link', { name: /^پرسنل شرکت/ })).toHaveClass('active'));
    expect(screen.queryByRole('heading', { name: 'دسترسی ندارید' })).not.toBeInTheDocument();
  });

  it('ورود از آدرسی که در منوی کاربر هست، همان‌جا می‌ماند', async () => {
    await openPanelAs(USERS.admin, { path: '/companies' });
    expect(screen.getByRole('link', { name: /^مدیریت شرکت‌ها/ })).toHaveClass('active');
  });

  it('منابع انسانی شرکت آلفا پرسنل شرکت گاما را با شناسه هم نمی‌گیرد (۴۰۴، نه ۴۰۳)', async () => {
    const state = createSeed(TODAY);
    const hr = await apiAs(state, USERS.hr);
    await expect(hr.personnel.search({ companyId: 3 })).rejects.toMatchObject({ status: 404 });
    await expect(hr.loans.credit(3)).rejects.toMatchObject({ status: 404 });
  });
});

describe('معیار ۶ — تغییر دسترسی ← کاربر خارج می‌شود و باید دوباره وارد شود', () => {
  it('ادمین «تأیید اعتبارات» را از نقش کاربر شعبه برمی‌دارد ← درخواست بعدی کاربر شعبه به صفحهٔ ورود می‌رود و بعد از ورود تب نیست', async () => {
    const state = createSeed(TODAY);
    const { backend, user } = await openPanelAs(USERS.branch, { state });
    expect(visibleTabs()).toContain('تأیید اعتبارات');

    // ادمین در مرورگر دیگر
    const admin = await apiAs(state, USERS.admin);
    const matrix = await admin.users.accessMatrix();
    const branchRole = matrix.roles.find((r) => r.persianTitle === 'کاربر شعبه')!;
    const creditView = matrix.permissions.find((p) => p.key === 'facility.credit-approval.view')!;
    await admin.users.saveAccessMatrix([{ roleId: branchRole.roleId, rowVersion: branchRole.rowVersion, permissionIds: branchRole.permissionIds.filter((id) => id !== creditView.id) }]);

    await openTab(user, 'داشبورد مدیریتی');
    expect(await screen.findByText(/دسترسی‌تان تغییر کرد؛ لطفاً دوباره وارد شوید/)).toBeInTheDocument();

    const { login } = await import('../test/utils');
    await login(backend, user, USERS.branch);
    await waitFor(() => expect(visibleTabs()).not.toContain('تأیید اعتبارات'));
  });
});
