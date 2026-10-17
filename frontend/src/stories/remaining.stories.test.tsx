import { cleanup, screen, waitFor, within } from '@testing-library/react';
import { vi } from 'vitest';
import { createSeed } from '../mock/state';
import { apiAs, openPanelAs, openTab, row, tableText, TODAY, USERS, visibleTabs } from '../test/utils';

// کمبودهای فرانت در «گزارش فاصله با Story» (بخش ۳) — صفحه و دکمه برای APIهایی که آماده بودند.

describe('Q14/Q9 — مرحلهٔ تأیید شعبهٔ دیجیتال', () => {
  it('ادمین مرحله را در اطلاعات پایه روشن می‌کند؛ تأیید اعتبارات به صف دیجیتال می‌رود و شعبهٔ دیجیتال تصمیم می‌گیرد', async () => {
    const state = createSeed(TODAY);
    {
      const { user, backend } = await openPanelAs(USERS.admin, { state });
      await openTab(user, 'اطلاعات پایه طرح');
      await user.click(await screen.findByRole('checkbox', { name: /تأیید شعبهٔ دیجیتال/ }));
      await user.click(screen.getByRole('button', { name: 'ذخیره تنظیمات پایه' }));
      expect(await screen.findByText('تنظیمات پایه ذخیره شد.')).toBeInTheDocument();
      expect(backend.state.basicInfo.digitalApprovalEnabled).toBe(true);
    }
    cleanup();

    const branch = await apiAs(state, USERS.branch);
    await branch.approvals.creditDecide({ requestIds: [1002], decision: 1 });
    expect(state.loans.find((l) => l.id === 1002)!.status).toBe(5);            // در انتظار تأیید شعبهٔ دیجیتال
    expect((await branch.approvals.pendingCounts()).digitalApproval).toBeNull(); // کاربر شعبه این مرحله را ندارد (Q9)

    const { user } = await openPanelAs(USERS.digital, { state });
    await openTab(user, 'تأیید اعتبارات');
    const queue = await screen.findByRole('table', { name: 'صف تأیید شعبهٔ دیجیتال' });
    await waitFor(() => expect(queue.textContent).toContain('زهرا احمدی'));
    await user.click(within(queue).getByRole('button', { name: 'تأیید زهرا احمدی' }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'ثبت تأیید' }));
    expect(await screen.findByText(/۱ درخواست ثبت شد/)).toBeInTheDocument();
    expect(state.loans.find((l) => l.id === 1002)!.status).toBe(7);
  });

  it('کاربر شعبه صف دیجیتال را نمی‌بیند و دیجیتال با مرحلهٔ خاموش صف خالی دارد', async () => {
    const { user } = await openPanelAs(USERS.branch);
    await openTab(user, 'تأیید اعتبارات');
    await screen.findByRole('table', { name: 'صف تأیید' });
    expect(screen.queryByRole('table', { name: 'صف تأیید شعبهٔ دیجیتال' })).not.toBeInTheDocument();

    const digital = await apiAs(createSeed(TODAY), USERS.digital);
    expect((await digital.approvals.digitalQueue({})).items).toHaveLength(0);
  });

  it('تصمیم ادمین در صف دیجیتال هم توضیح و فایل لازم دارد (US-A6)', async () => {
    const state = createSeed(TODAY);
    state.basicInfo.digitalApprovalEnabled = true;
    await (await apiAs(state, USERS.branch)).approvals.creditDecide({ requestIds: [1002], decision: 1 });
    const admin = await apiAs(state, USERS.admin);
    await expect(admin.approvals.digitalDecide({ requestIds: [1002], decision: 1 })).rejects.toMatchObject({ status: 400, message: expect.stringContaining('توضیحات') });
  });
});

describe('گزارش تغییرات — دستهٔ کاربران از لاگ امنیتی Identity', () => {
  it('ادمین «مربوط به کاربران» را از لاگ امنیتی می‌بیند (ورود موفق، تعریف نقش)', async () => {
    const { user } = await openPanelAs(USERS.admin);
    await openTab(user, 'گزارش تغییرات');
    await user.selectOptions(await screen.findByLabelText('نوع عملیات'), 'مربوط به کاربران');
    const table = await screen.findByRole('table', { name: 'لاگ امنیتی کاربران' });
    await waitFor(() => expect(table.textContent).toContain('ورود موفق'));
  });

  it('کاربر شعبه دستهٔ کاربران را ندارد', async () => {
    const { user } = await openPanelAs(USERS.branch);
    await openTab(user, 'گزارش تغییرات');
    const select = await screen.findByLabelText('نوع عملیات');
    expect(within(select).queryByRole('option', { name: 'مربوط به کاربران' })).not.toBeInTheDocument();
  });

  it('بیش از یک صفحه ← صفحه‌بندی', async () => {
    const state = createSeed(TODAY);
    for (let i = 0; i < 130; i++)
      state.logs.push({ id: 9000 + i, at: `${TODAY}T08:00:00.000Z`, user: { panelUserId: 1, userName: 'مدیر' }, category: 1, action: 'ثبت شرکت', details: `ردیف ${i}`,
        before: null, after: null, companyId: null, branchCode: null, restoredAt: null });
    const { user } = await openPanelAs(USERS.admin, { state });
    await openTab(user, 'گزارش تغییرات');
    await screen.findByText('صفحهٔ ۱ از ۲');
    await user.click(screen.getByRole('button', { name: 'صفحهٔ بعد' }));
    expect(await screen.findByText('صفحهٔ ۲ از ۲')).toBeInTheDocument();
    expect(tableText('گزارش تغییرات')).toContain('ردیف 129');
  });
});

describe('شرکت‌ها — ویرایش، حذف و دانلود', () => {
  it('کاربر شعبه شرکت را ویرایش می‌کند؛ شناسهٔ ملی قفل است و دکمهٔ حذف ندارد', async () => {
    const { user, backend } = await openPanelAs(USERS.branch);
    await openTab(user, 'مدیریت شرکت‌ها');
    expect(screen.queryByRole('button', { name: /^حذف شرکت/ })).not.toBeInTheDocument();
    await user.click(await screen.findByRole('button', { name: 'ویرایش شرکت آلفا' }));
    const form = await screen.findByRole('form', { name: 'ویرایش شرکت شرکت آلفا' });
    expect(within(form).getByLabelText('شناسه ملی شرکت')).toBeDisabled();
    const name = within(form).getByLabelText('نام شرکت');
    await user.clear(name);
    await user.type(name, 'شرکت آلفا نو');
    await user.click(within(form).getByRole('button', { name: 'ذخیرهٔ تغییرات' }));
    await waitFor(() => expect(row('شرکت‌ها', 'شرکت آلفا نو')).toBeInTheDocument());
    expect(backend.state.companies[0].rowVersion).toBe(2);
  });

  it('ادمین شرکت بدون وام را با دلیل حذف می‌کند؛ شرکتِ دارای وام در جریان حذف نمی‌شود', async () => {
    const { user, backend } = await openPanelAs(USERS.admin);
    await openTab(user, 'مدیریت شرکت‌ها');
    await user.click(await screen.findByRole('button', { name: 'حذف شرکت آلفا' }));
    let dialog = screen.getByRole('dialog', { name: 'حذف شرکت آلفا' });
    await user.type(within(dialog).getByLabelText('دلیل حذف'), 'ثبت اشتباه');
    await user.click(within(dialog).getByRole('button', { name: 'ثبت حذف' }));
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('در جریان تأیید');
    await user.click(within(dialog).getByRole('button', { name: 'انصراف' }));

    await user.click(screen.getByRole('button', { name: 'حذف شرکت بتا' }));
    dialog = screen.getByRole('dialog', { name: 'حذف شرکت بتا' });
    await user.click(within(dialog).getByRole('button', { name: 'ثبت حذف' }));
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('دلیل حذف');
    await user.type(within(dialog).getByLabelText('دلیل حذف'), 'ثبت تکراری');
    await user.click(within(dialog).getByRole('button', { name: 'ثبت حذف' }));
    await waitFor(() => expect(tableText('شرکت‌ها')).not.toContain('شرکت بتا'));
    expect(backend.state.companies[1].status).toBe(4);
  });

  it('فایل تفاهم‌نامه و مستند میانگین دانلود می‌شوند', async () => {
    const state = createSeed(TODAY);
    const branch = await apiAs(state, USERS.branch);
    const month = (await branch.companies.balances(1)).months[0].month;
    await branch.companies.uploadDocuments(1, { month, documentTypeId: 52, files: [new File(['x'], 'bank.pdf')] });
    expect((await branch.companies.agreementFile(1)).fileName).toBe('agreement.pdf');
    expect((await branch.companies.downloadDocument(1, state.documents[0].id)).fileName).toBe('bank.pdf');
    await expect(branch.companies.agreementFile(3)).rejects.toMatchObject({ status: 404 });   // شرکت شعبهٔ دیگر

    const { user } = await openPanelAs(USERS.branch, { state });
    await openTab(user, 'مدیریت شرکت‌ها');
    await user.click(await screen.findByRole('button', { name: 'جزئیات شرکت آلفا' }));
    expect(await screen.findByRole('button', { name: 'دانلود agreement.pdf' })).toBeInTheDocument();
    await user.selectOptions(screen.getByLabelText('انتخاب شرکت'), 'شرکت آلفا');
    expect(await screen.findByRole('button', { name: 'دانلود bank.pdf' })).toBeInTheDocument();
  });
});

describe('تخصیص وام — افزودن فرد به درخواست (US-D4)', () => {
  it('مدیر شرکت به درخواستِ در انتظار، فرد دیگری با همان مبلغ اضافه می‌کند', async () => {
    const { user, backend } = await openPanelAs(USERS.manager);
    await openTab(user, 'تخصیص وام');
    await user.selectOptions(await screen.findByLabelText('انتخاب شرکت'), 'شرکت آلفا');
    await user.click(await screen.findByRole('button', { name: 'افزودن فرد به درخواست علی محمدی' }));
    const dialog = screen.getByRole('dialog');
    await waitFor(() => expect(within(dialog).getAllByRole('option').length).toBeGreaterThan(1));
    await user.selectOptions(within(dialog).getByLabelText('پرسنل'), 'رضا کریمی (P103)');
    await user.click(within(dialog).getByRole('button', { name: 'افزودن به درخواست' }));
    await waitFor(() => expect(tableText('درخواست‌های وام')).toContain('رضا کریمی'));
    const added = backend.state.loans.find((l) => l.personnelId === 103)!;
    expect(added).toMatchObject({ batchId: 501, amount: 50_000_000 });
  });
});

describe('مدیریت کاربران — نقش جدید، استثنای دامنه‌دار، رمز و نشست', () => {
  it('US-A3: ادمین نقش جدید با دامنهٔ شعبه تعریف می‌کند و در ماتریس ظاهر می‌شود', async () => {
    const { user, backend } = await openPanelAs(USERS.admin);
    await openTab(user, 'مدیریت کاربران');
    await user.click(await screen.findByRole('button', { name: '+ تعریف نقش جدید' }));
    const dialog = screen.getByRole('dialog', { name: 'تعریف نقش جدید' });
    await user.type(within(dialog).getByLabelText('نام فارسی نقش'), 'کارشناس ارشد شعبه');
    await user.type(within(dialog).getByLabelText('نام لاتین (کلید یکتا)'), 'senior_branch');
    await user.click(within(dialog).getByRole('button', { name: 'ثبت نقش' }));
    await waitFor(() => expect(tableText('ماتریس دسترسی نقش‌ها')).toContain('کارشناس ارشد شعبه'));
    expect(backend.state.roles.find((r) => r.title === 'senior_branch')).toMatchObject({ allowedScopeType: 1, isSystem: false });
  });

  it('US-A3: استثنای «اعطا» با دامنهٔ شرکت فقط همان شرکت را باز می‌کند', async () => {
    const state = createSeed(TODAY);
    const { user } = await openPanelAs(USERS.admin, { state });
    await openTab(user, 'مدیریت کاربران');
    await user.click(await screen.findByRole('button', { name: 'دسترسی‌های hr.alfa' }));
    const dialog = await screen.findByRole('dialog');
    await user.selectOptions(await within(dialog).findByLabelText('دسترسی داشبورد مدیریتی — مشاهده'), 'اعطا');
    await user.selectOptions(within(dialog).getByLabelText('دامنهٔ داشبورد مدیریتی — مشاهده'), 'شرکت');
    await user.click(within(dialog).getByRole('button', { name: 'ذخیرهٔ دسترسی‌های کاربر' }));
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('شناسهٔ دامنه');
    await waitFor(() => expect(within(within(dialog).getByLabelText('شرکتِ داشبورد مدیریتی — مشاهده')).getAllByRole('option').length).toBeGreaterThan(1));
    await user.selectOptions(within(dialog).getByLabelText('شرکتِ داشبورد مدیریتی — مشاهده'), 'شرکت آلفا');
    await user.click(within(dialog).getByRole('button', { name: 'ذخیرهٔ دسترسی‌های کاربر' }));
    expect(await within(dialog).findByText('دسترسی‌های کاربر ذخیره شد.')).toBeInTheDocument();

    const hr = state.users.find((u) => u.userName === 'hr.alfa')!;
    expect(hr.overrides).toEqual([{ permissionKey: 'facility.dashboard.view', effect: 1, scopeType: 2, scopeId: '1' }]);
    expect((await (await apiAs(state, USERS.hr)).auth.menu()).map((m) => m.title)).toContain('داشبورد مدیریتی');
  });

  it('A10: بازنشانی رمز و خروج اجباری، نشست کاربر را می‌بندند', async () => {
    const state = createSeed(TODAY);
    const branch = await apiAs(state, USERS.branch);
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    const { user } = await openPanelAs(USERS.admin, { state });
    await openTab(user, 'مدیریت کاربران');

    await user.click(await screen.findByRole('button', { name: 'خروج اجباری branch' }));
    expect(await screen.findByText('نشست‌های branch بسته شد.')).toBeInTheDocument();
    await expect(branch.auth.me()).rejects.toMatchObject({ status: 401 });

    await user.click(screen.getByRole('button', { name: 'بازنشانی رمز branch' }));
    const dialog = screen.getByRole('dialog', { name: 'بازنشانی رمز branch' });
    await user.type(within(dialog).getByLabelText('رمز جدید'), 'Branch@2026');
    await user.type(within(dialog).getByLabelText('تکرار رمز جدید'), 'Branch@2027');
    await user.click(within(dialog).getByRole('button', { name: 'ثبت رمز جدید' }));
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('یکی نیست');
    await user.clear(within(dialog).getByLabelText('تکرار رمز جدید'));
    await user.type(within(dialog).getByLabelText('تکرار رمز جدید'), 'Branch@2026');
    await user.click(within(dialog).getByRole('button', { name: 'ثبت رمز جدید' }));
    expect(await within(dialog).findByText(/رمز بازنشانی شد/)).toBeInTheDocument();
    expect(state.users.find((u) => u.userName === 'branch')!.password).toBe('Branch@2026');
  });

  it('A10: هر کاربر رمز خودش را از نوار بالا عوض می‌کند', async () => {
    const { user, backend } = await openPanelAs(USERS.branch);
    await user.click(screen.getByRole('button', { name: 'تغییر رمز' }));
    const dialog = screen.getByRole('dialog', { name: 'تغییر رمز عبور' });
    await user.type(within(dialog).getByLabelText('رمز فعلی'), 'wrong');
    await user.type(within(dialog).getByLabelText('رمز جدید'), 'Branch@2026');
    await user.type(within(dialog).getByLabelText('تکرار رمز جدید'), 'Branch@2026');
    await user.click(within(dialog).getByRole('button', { name: 'ثبت رمز جدید' }));
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('رمز فعلی اشتباه');
    await user.clear(within(dialog).getByLabelText('رمز فعلی'));
    await user.type(within(dialog).getByLabelText('رمز فعلی'), 'branch');
    await user.click(within(dialog).getByRole('button', { name: 'ثبت رمز جدید' }));
    expect(await within(dialog).findByText(/رمز عبور تغییر کرد/)).toBeInTheDocument();
    expect(backend.state.users.find((u) => u.userName === 'branch')!.password).toBe('Branch@2026');
    expect(visibleTabs()).toContain('مدیریت شرکت‌ها');   // همین نشست باز می‌ماند
  });
});

describe('اطلاعات پایه و شمارنده‌ها', () => {
  it('دلایل رد پرسنل در اطلاعات پایه مدیریت می‌شود', async () => {
    const { user } = await openPanelAs(USERS.admin);
    await openTab(user, 'اطلاعات پایه طرح');
    const box = (await screen.findByRole('heading', { name: 'دلایل رد پرسنل معرفی‌شده' })).parentElement!;
    await waitFor(() => expect(box.textContent).toContain('اطلاعات نادرست'));
    await user.type(within(box).getByLabelText('دلیل جدید — دلایل رد پرسنل معرفی‌شده'), 'سابقهٔ کار ناکافی');
    await user.click(within(box).getByRole('button', { name: '+ افزودن دلیل جدید' }));
    await waitFor(() => expect(box.textContent).toContain('سابقهٔ کار ناکافی'));
  });

  it('مدیر شرکت تعداد پرسنل در انتظار تأیید را روی تب می‌بیند', async () => {
    await openPanelAs(USERS.manager);
    const nav = screen.getByRole('navigation', { name: 'بخش‌های پنل' });
    const personnel = within(nav).getByRole('link', { name: /^پرسنل شرکت/ });
    expect(await within(personnel).findByLabelText('1 در انتظار')).toBeInTheDocument();   // حسین رضایی
  });
});
