import { screen, waitFor, within } from '@testing-library/react';
import { vi } from 'vitest';
import { createSeed } from '../mock/state';
import { apiAs, file, openPanelAs, openTab, row, tableText, TODAY, USERS, visibleTabs } from '../test/utils';

// ۴.۱ داستان‌های کاربری ادمین (مدیر سامانه)

describe('ادمین', () => {
  it('US-A1: به همهٔ بخش‌ها و دادهٔ همهٔ شرکت‌ها دسترسی دارد', async () => {
    const { user } = await openPanelAs(USERS.admin);
    expect(visibleTabs()).toHaveLength(9);
    await openTab(user, 'مدیریت شرکت‌ها');
    expect(await screen.findByText(/۳ شرکت فعال از ۳ شرکت ثبت‌شده/)).toBeInTheDocument();
  });

  it('US-A2: پارامترهای اطلاعات پایه را ویرایش و ذخیره می‌کند و دلیل جدید اضافه می‌کند', async () => {
    const { user, backend } = await openPanelAs(USERS.admin);
    await openTab(user, 'اطلاعات پایه طرح');
    const max = await screen.findByLabelText('حداکثر تعداد طرح قابل انتخاب برای هر شرکت');
    await user.clear(max);
    await user.type(max, '3');
    await user.click(screen.getByRole('button', { name: 'ذخیره تنظیمات پایه' }));
    expect(await screen.findByText('تنظیمات پایه ذخیره شد.')).toBeInTheDocument();
    expect(backend.state.basicInfo.maxPlansPerCompany).toBe(3);

    await user.type(screen.getByLabelText('دلیل جدید — دلایل لغو قرارداد'), 'ورشکستگی شرکت');
    await user.click(screen.getAllByRole('button', { name: '+ افزودن دلیل جدید' })[0]);
    expect(await screen.findByText('ورشکستگی شرکت')).toBeInTheDocument();
  });

  it('US-A3: کاربر شعبه با نقش و دامنه تعریف می‌کند و با چک‌باکس دسترسی نقش را عوض می‌کند', async () => {
    const { user, backend } = await openPanelAs(USERS.admin);
    await openTab(user, 'مدیریت کاربران');
    await user.click(await screen.findByRole('button', { name: 'افزودن کاربر' }));
    const dialog = screen.getByRole('dialog');
    await user.type(within(dialog).getByLabelText('نام کاربری'), 'vanak.expert');
    await user.type(within(dialog).getByLabelText('رمز عبور'), 'Aa@12345');
    await user.type(within(dialog).getByLabelText('نام و نام خانوادگی کاربر'), 'کارشناس جدید');
    await user.type(within(dialog).getByLabelText('کد کاربر'), 'U777');
    await user.type(within(dialog).getByLabelText('نام شعبه'), 'شعبه ونک');
    await user.type(within(dialog).getByLabelText('کد شعبه'), '150003');
    await waitFor(() => expect(within(dialog).getAllByRole('option').length).toBeGreaterThan(2));
    await user.selectOptions(within(dialog).getByLabelText('نقش'), 'کاربر شعبه');
    await user.click(within(dialog).getByRole('button', { name: 'ثبت کاربر' }));
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(tableText('کاربران')).toContain('vanak.expert');
    const created = backend.state.users.find((u) => u.userName === 'vanak.expert')!;
    expect(created.assignments).toEqual([{ roleId: 3, scopeType: 1, scopeId: '150003' }]);

    // چک‌باکس ماتریس: «منابع انسانی شرکت — داشبورد — مشاهده»
    const box = screen.getByRole('checkbox', { name: 'منابع انسانی شرکت — داشبورد مدیریتی — مشاهده' });
    expect(box).not.toBeChecked();
    await user.click(box);
    await user.click(screen.getByRole('button', { name: 'ذخیره دسترسی نقش‌ها' }));
    expect(await screen.findByText(/دسترسی نقش‌ها ذخیره شد/)).toBeInTheDocument();
    expect(backend.state.roles.find((r) => r.id === 5)!.permissionKeys).toContain('facility.dashboard.view');
  });

  it('US-A3: دسترسی به‌ازای هر کاربر (سلب یک مجوز) ← تب برای همان کاربر مخفی می‌شود', async () => {
    const state = createSeed(TODAY);
    const { user } = await openPanelAs(USERS.admin, { state });
    await openTab(user, 'مدیریت کاربران');
    await user.click(await screen.findByRole('button', { name: 'دسترسی‌های manager' }));
    const dialog = await screen.findByRole('dialog');
    await user.selectOptions(await within(dialog).findByLabelText('دسترسی داشبورد مدیریتی — مشاهده'), 'سلب');
    await user.click(within(dialog).getByRole('button', { name: 'ذخیرهٔ دسترسی‌های کاربر' }));
    expect(await within(dialog).findByText('دسترسی‌های کاربر ذخیره شد.')).toBeInTheDocument();

    const manager = await apiAs(state, USERS.manager);
    expect((await manager.auth.menu()).map((m) => m.title)).not.toContain('داشبورد مدیریتی');
  });

  it('US-A4 / Q16: گزارش تغییرات با مقدار قبلی/جدید؛ بازگردانی فعلاً ساخته نمی‌شود (دکمه نیست و API رد می‌کند)', async () => {
    const state = createSeed(TODAY);
    const branch = await apiAs(state, USERS.branch);
    const bal = await branch.companies.balances(1);
    const month = bal.months[0].month;
    await branch.companies.saveBalances(1, [{ month, averageBalance: 9_000_000_000 }], bal.rowVersion);

    const { user, backend } = await openPanelAs(USERS.admin, { state });
    await openTab(user, 'گزارش تغییرات');
    const r = await screen.findByRole('row', { name: /ثبت میانگین موجودی/ });
    expect(r.textContent).toContain('5000000000 ← 9000000000');
    expect(within(r).queryByRole('button', { name: /بازگردانی/ })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /بازگردانی/ })).not.toBeInTheDocument();
    const admin = await apiAs(backend.state, USERS.admin);
    const entry = (await admin.changeLogs.search({})).items.find((l) => l.action.includes('ثبت میانگین موجودی'))!;
    expect(entry.canRestore).toBe(false);
    await expect(admin.changeLogs.restore(entry.id, 'تلاش')).rejects.toMatchObject({ status: 400 });
    expect(backend.state.companies[0].balances[month]).toBe(9_000_000_000);   // مقدار برنگشته است
  });

  it('US-A5: شرکت ثبت می‌کند و قرارداد را با مدال (تاریخ، دلیل، فایل الزامی) لغو می‌کند', async () => {
    const { user } = await openPanelAs(USERS.admin);
    await openTab(user, 'مدیریت شرکت‌ها');
    await user.click(await screen.findByRole('button', { name: 'لغو قرارداد شرکت بتا' }));
    const dialog = screen.getByRole('dialog', { name: 'لغو قرارداد شرکت بتا' });
    await user.click(within(dialog).getByRole('button', { name: 'ثبت لغو قرارداد' }));
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('دلیل لغو');

    await user.type(within(dialog).getByLabelText('تاریخ لغو (شمسی)'), '1405/07/15');
    await waitFor(() => expect(within(dialog).getAllByRole('option').length).toBeGreaterThan(1));
    await user.selectOptions(within(dialog).getByLabelText('دلیل لغو'), 'عدم تمدید به درخواست شرکت');
    await user.type(within(dialog).getByLabelText('توضیحات'), 'درخواست کتبی شرکت');
    await user.click(within(dialog).getByRole('button', { name: 'ثبت لغو قرارداد' }));
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('فایل نامه');
    await user.upload(within(dialog).getByLabelText('فایل نامهٔ لغو'), file('letter.pdf'));
    await user.click(within(dialog).getByRole('button', { name: 'ثبت لغو قرارداد' }));
    await waitFor(() => expect(row('شرکت‌ها', 'شرکت بتا')).toHaveTextContent('لغوشده'));
  });

  it('US-A6: درخواست‌ها را گروهی تأیید می‌کند؛ توضیحات و فایل برای ادمین الزامی است', async () => {
    const { user, backend } = await openPanelAs(USERS.admin);
    await openTab(user, 'تأیید اعتبارات');
    await user.click(await screen.findByRole('checkbox', { name: 'انتخاب همه' }));
    await user.click(screen.getByRole('button', { name: 'تأیید گروهی' }));
    const dialog = screen.getByRole('dialog');
    await user.click(within(dialog).getByRole('button', { name: 'ثبت تأیید' }));
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('توضیحات');
    await user.type(within(dialog).getByLabelText('توضیحات (الزامی)'), 'بررسی و تأیید ادمین');
    await user.click(within(dialog).getByRole('button', { name: 'ثبت تأیید' }));
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('فایل');
    await user.upload(within(dialog).getByLabelText('پیوست مستند (الزامی)'), file('decision.pdf'));
    await user.click(within(dialog).getByRole('button', { name: 'ثبت تأیید' }));
    expect(await screen.findByText(/۲ درخواست ثبت شد/)).toBeInTheDocument();
    expect(backend.state.loans.filter((l) => l.status === 7)).toHaveLength(2);
  });

  it('ادمین تنها نقشی است که مستند میانگین را حذف می‌کند (معیار میانگین ۳)', async () => {
    const state = createSeed(TODAY);
    const branch = await apiAs(state, USERS.branch);
    const month = (await branch.companies.balances(1)).months[0].month;
    await branch.companies.uploadDocuments(1, { month, documentTypeId: 52, files: [file('bank.pdf')] });
    await expect(branch.companies.deleteDocument(1, state.documents[0].id)).rejects.toMatchObject({ status: 403 });

    vi.spyOn(window, 'confirm').mockReturnValue(true);
    const { user } = await openPanelAs(USERS.admin, { state });
    await openTab(user, 'مدیریت شرکت‌ها');
    await user.selectOptions(await screen.findByLabelText('انتخاب شرکت'), 'شرکت آلفا');
    await user.click(await screen.findByRole('button', { name: 'حذف bank.pdf' }));
    await waitFor(() => expect(state.documents).toHaveLength(0));
  });
});
