import { screen, waitFor, within } from '@testing-library/react';
import { vi } from 'vitest';
import { createSeed } from '../mock/state';
import { apiAs, file, openPanelAs, openTab, row, tableText, TODAY, USERS } from '../test/utils';

// ۴.۳ داستان‌های کاربری کاربر شعبه (شعبهٔ ۱۵۰۰۰۲ بازار تهران: شرکت‌های آلفا و بتا؛ گاما مال شعبهٔ ونک است)

describe('کاربر شعبه', () => {
  it('US-B1: فقط شرکت‌های شعبهٔ خودش را می‌بیند', async () => {
    const { user } = await openPanelAs(USERS.branch);
    await openTab(user, 'مدیریت شرکت‌ها');
    await screen.findByText(/۲ شرکت فعال از ۲/);
    expect(tableText('شرکت‌ها')).toContain('شرکت آلفا');
    expect(tableText('شرکت‌ها')).not.toContain('شرکت گاما');

    const api = await apiAs(createSeed(TODAY), USERS.branch);
    await expect(api.companies.get(3)).rejects.toMatchObject({ status: 404 });
  });

  it('US-B2: شرکت جدید ثبت می‌کند؛ ثبت‌کننده و شعبه خودش است', async () => {
    const { user, backend } = await openPanelAs(USERS.branch);
    await openTab(user, 'مدیریت شرکت‌ها');
    await user.click(await screen.findByRole('button', { name: '+ ثبت شرکت جدید' }));
    const form = screen.getByRole('form', { name: 'ثبت شرکت جدید' });
    await user.type(within(form).getByLabelText('نام شرکت'), 'شرکت دلتا');
    await user.type(within(form).getByLabelText('شناسه ملی شرکت'), '40404040404');
    await user.type(within(form).getByLabelText('شماره تفاهم‌نامه منعقده'), 'NM-404');
    await user.type(within(form).getByLabelText('شماره حساب شرکت'), '0100099988877');
    await user.type(within(form).getByLabelText('تاریخ انعقاد قرارداد (شمسی)'), '1405/06/01');
    await user.type(within(form).getByLabelText('روز افتتاح حساب سپرده (شمسی)'), '1405/06/20');
    await user.upload(within(form).getByLabelText('فایل تفاهم‌نامه'), file('agreement.pdf'));
    await user.click(await within(form).findByRole('checkbox', { name: /قرض‌الحسنه ۴٪ — ۱۲ ماهه/ }));
    await user.click(within(form).getByRole('button', { name: 'ثبت شرکت' }));
    await waitFor(() => expect(tableText('شرکت‌ها')).toContain('شرکت دلتا'));
    expect(row('شرکت‌ها', 'شرکت دلتا')).toHaveTextContent('شعبه بازار تهران کد ۱۵۰۰۰۲ — کارشناس شعبه بازار (کد ۳۹۹)');
    expect(backend.state.companies.find((c) => c.name === 'شرکت دلتا')!.branchCode).toBe('150002');
  });

  it('US-B2: سقف تعداد طرح از اطلاعات پایه رعایت می‌شود', async () => {
    const state = createSeed(TODAY);
    state.basicInfo.maxPlansPerCompany = 1;
    const { user } = await openPanelAs(USERS.branch, { state });
    await openTab(user, 'مدیریت شرکت‌ها');
    await user.click(await screen.findByRole('button', { name: '+ ثبت شرکت جدید' }));
    const form = screen.getByRole('form', { name: 'ثبت شرکت جدید' });
    const boxes = await within(form).findAllByRole('checkbox');
    await user.click(boxes[0]);
    await user.click(boxes[1]);
    expect(within(form).getByRole('alert')).toHaveTextContent('حداکثر ۱ طرح');
    expect(boxes[1]).not.toBeChecked();
  });

  it('US-B3: بر اساس شناسهٔ ملی یا شمارهٔ تفاهم‌نامه جستجو می‌کند', async () => {
    const { user } = await openPanelAs(USERS.branch);
    await openTab(user, 'مدیریت شرکت‌ها');
    await screen.findByText(/۲ شرکت فعال/);
    await user.type(screen.getByRole('textbox', { name: /جستجوی شرکت/ }), 'NM-202');
    await user.click(screen.getByRole('button', { name: 'جستجو' }));
    await waitFor(() => expect(tableText('شرکت‌ها')).not.toContain('شرکت آلفا'));
    expect(tableText('شرکت‌ها')).toContain('شرکت بتا');
  });

  it('US-B4 و US-B5: میانگین دستی با تأیید، هینت «مستندی پیوست نشده» و الصاق مستند', async () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    const { user, backend } = await openPanelAs(USERS.branch);
    await openTab(user, 'مدیریت شرکت‌ها');
    await user.selectOptions(await screen.findByLabelText('انتخاب شرکت'), 'شرکت بتا');
    const table = await screen.findByRole('table', { name: 'میانگین موجودی' });
    const month = backend.state.companies[1].balances;
    const firstMonth = Object.keys(month)[0];
    expect(table).toHaveTextContent('برای این میانگین مستندی پیوست نشده است.');

    const second = within(table).getAllByRole('textbox')[1];
    await user.type(second, '2500000000');
    expect(await within(table).findByText('دویست و پنجاه میلیون تومان')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'ذخیره میانگین‌ها' }));
    expect(await screen.findByText('میانگین‌ها ذخیره شد.')).toBeInTheDocument();
    expect(window.confirm).toHaveBeenCalled();
    expect(Object.values(backend.state.companies[1].balances)).toContain(2_500_000_000);

    const docs = screen.getByLabelText('مستندات میانگین');
    await user.selectOptions(within(docs).getByLabelText('ماه'), firstMonth);
    await user.selectOptions(within(docs).getByLabelText('نوع مستند'), 'گردش حساب');
    await user.upload(within(docs).getByLabelText('فایل‌های مستند'), [file('turnover.pdf'), file('letter.png', 'y'.repeat(4096), 'image/png')]);
    await user.click(within(docs).getByRole('button', { name: 'الصاق مستند' }));
    expect(await within(docs).findByText(/turnover\.pdf/)).toBeInTheDocument();
    expect(within(docs).queryByRole('button', { name: /^حذف / })).not.toBeInTheDocument(); // حذف فقط ادمین
  });

  it('US-B5: فرمت غیرمجاز مستند رد می‌شود', async () => {
    const api = await apiAs(createSeed(TODAY), USERS.branch);
    await expect(api.companies.uploadDocuments(1, { documentTypeId: 51, files: [file('virus.exe')] })).rejects.toThrow(/مجاز نیست/);
  });

  it('US-B6: جزئیات قرارداد و ثبت‌کننده را می‌بیند و قرارداد شعبهٔ خودش را لغو می‌کند', async () => {
    const { user } = await openPanelAs(USERS.branch);
    await openTab(user, 'مدیریت شرکت‌ها');
    await user.click(await screen.findByRole('button', { name: 'جزئیات شرکت آلفا' }));
    expect(await screen.findByLabelText('جزئیات شرکت آلفا')).toHaveTextContent('کارشناس شعبه بازار (کد ۳۹۹)');

    await user.click(screen.getByRole('button', { name: 'لغو قرارداد شرکت آلفا' }));
    const d = screen.getByRole('dialog');
    await user.type(within(d).getByLabelText('تاریخ لغو (شمسی)'), '1405/07/19');
    await waitFor(() => expect(within(d).getAllByRole('option').length).toBeGreaterThan(1));
    await user.selectOptions(within(d).getByLabelText('دلیل لغو'), 'لغو قرارداد توسط مدیریت شعب منطقه');
    await user.type(within(d).getByLabelText('توضیحات'), 'طبق نامهٔ منطقه');
    await user.upload(within(d).getByLabelText('فایل نامهٔ لغو'), file('letter.pdf'));
    await user.click(within(d).getByRole('button', { name: 'ثبت لغو قرارداد' }));
    await waitFor(() => expect(row('شرکت‌ها', 'شرکت آلفا')).toHaveTextContent('لغوشده'));
  });

  it('US-B7: در «تأیید اعتبارات» فقط درخواست‌های شعبهٔ خودش را می‌بیند', async () => {
    const { user } = await openPanelAs(USERS.branch);
    await openTab(user, 'تأیید اعتبارات');
    await screen.findByText('زهرا احمدی');
    expect(tableText('صف تأیید')).not.toContain('امیر نوری'); // شرکت گاما، شعبهٔ دیگر
    expect(tableText('صف تأیید')).not.toContain('علی محمدی'); // هنوز در انتظار مدیر شرکت
  });

  it('US-B8: رد گروهی بدون دلیل و توضیح ممکن نیست؛ با دلیل برای همه ثبت می‌شود', async () => {
    const { user, backend } = await openPanelAs(USERS.branch);
    await openTab(user, 'تأیید اعتبارات');
    await user.click(await screen.findByRole('checkbox', { name: 'انتخاب همه' }));
    await user.click(screen.getByRole('button', { name: 'رد گروهی' }));
    const d = screen.getByRole('dialog');
    await user.click(within(d).getByRole('button', { name: 'ثبت رد' }));
    expect(within(d).getByRole('alert')).toHaveTextContent('دلیل رد');
    await user.selectOptions(within(d).getByLabelText('دلیل رد'), 'پایین بودن رتبه اعتباری');
    await user.type(within(d).getByLabelText('توضیحات (الزامی)'), 'رتبهٔ اعتباری کافی نیست');
    await user.click(within(d).getByRole('button', { name: 'ثبت رد' }));
    await waitFor(() => expect(backend.state.loans.find((l) => l.id === 1002)!.status).toBe(4));
    expect(backend.state.loans.find((l) => l.id === 1003)!.status).toBe(3); // شعبهٔ دیگر دست نخورد
    expect(await screen.findByText(/پایین بودن رتبه اعتباری — رتبهٔ اعتباری کافی نیست/)).toBeInTheDocument();
  });

  it('US-B8: بعد از تأیید، مرحلهٔ پس از تأیید را تعیین می‌کند (عدم اعطای غیرحضوری با علت)', async () => {
    const { user, backend } = await openPanelAs(USERS.branch);
    await openTab(user, 'تأیید اعتبارات');
    await user.click(await screen.findByRole('button', { name: 'تأیید زهرا احمدی' }));
    await user.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'ثبت تأیید' }));
    const stage = await screen.findByRole('combobox', { name: 'مرحله پس از تأیید زهرا احمدی' });
    await user.selectOptions(stage, 'عدم اعطای تسهیلات غیرحضوری');
    const d = await screen.findByRole('dialog', { name: 'علت عدم اعطای تسهیلات غیرحضوری' });
    await waitFor(() => expect(within(d).getAllByRole('option').length).toBeGreaterThan(1));
    await user.selectOptions(within(d).getByLabelText('علت'), 'رتبه اعتباری غیرمجاز');
    await user.click(within(d).getByRole('button', { name: 'ثبت مرحله' }));
    await waitFor(() => expect(backend.state.loans.find((l) => l.id === 1002)!.postStage).toBe(4));
  });

  it('US-B9: داشبورد و گزارش تغییرات فقط دادهٔ شعبهٔ خودش', async () => {
    const state = createSeed(TODAY);
    const other = await apiAs(state, USERS.branch2);
    const bal = await other.companies.balances(3);
    await other.companies.saveBalances(3, [{ month: bal.months[0].month, averageBalance: 4_000_000_000 }], bal.rowVersion);

    const { user } = await openPanelAs(USERS.branch, { state });
    await openTab(user, 'داشبورد مدیریتی');
    expect(await screen.findByTestId('kpi-active')).toHaveTextContent('۲');
    expect(screen.getByTestId('kpi-requests')).toHaveTextContent('۲');
    await openTab(user, 'گزارش تغییرات');
    await screen.findByRole('table', { name: 'گزارش تغییرات' });
    expect(tableText('گزارش تغییرات')).not.toContain('شرکت گاما');
  });
});
