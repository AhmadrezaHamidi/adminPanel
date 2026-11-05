import { screen, waitFor, within } from '@testing-library/react';
import { createSeed } from '../mock/state';
import { openPanelAs, openTab, USERS } from '../test/utils';

// اعتبارسنجی فرم‌ها، حالت خالی و اسکلت بارگذاری (frontend/DESIGN.md › فرم‌ها و وضعیت‌ها)

describe('فرم‌ها و وضعیت‌های صفحه', () => {
  it('فرم پرسنل: پیش از ارسال به سرور، خطا را زیر همان فیلد نشان می‌دهد و با اصلاح برمی‌دارد', async () => {
    const { user, backend } = await openPanelAs(USERS.hr);
    await openTab(user, 'پرسنل شرکت');
    await user.click(await screen.findByRole('button', { name: 'افزودن پرسنل' }));
    const d = screen.getByRole('dialog');
    const mobile = within(d).getByLabelText('شماره موبایل');
    expect(mobile).not.toHaveAttribute('aria-invalid'); // پیش از تلاش ارسال خطایی نیست
    const before = backend.state.personnel.length;

    await user.click(within(d).getByRole('button', { name: 'ثبت پرسنل' }));
    expect(within(d).getByRole('alert')).toHaveTextContent('کد ملی باید ۱۰ رقم باشد.');
    expect(mobile).toHaveAttribute('aria-invalid', 'true');
    expect(mobile).toHaveAccessibleDescription(/موبایل باید ۱۱ رقم/);
    expect(mobile).toHaveAttribute('aria-required', 'true');
    expect(backend.state.personnel.length).toBe(before); // درخواستی به سرور نرفت

    await user.type(mobile, '09121234567');
    expect(mobile).not.toHaveAttribute('aria-invalid');
    expect(within(d).getByRole('alert')).not.toHaveTextContent('موبایل');
  });

  it('لغو درخواست وام: دلیل و توضیح کوتاه پیش از ارسال گرفته می‌شود', async () => {
    const { user } = await openPanelAs(USERS.manager);
    await openTab(user, 'تخصیص وام');
    await user.click(await screen.findByRole('button', { name: 'لغو درخواست زهرا احمدی' }));
    const d = screen.getByRole('dialog');
    await user.type(within(d).getByLabelText('توضیحات'), 'کم');
    await user.click(within(d).getByRole('button', { name: 'ثبت لغو' }));
    expect(within(d).getByLabelText('دلیل لغو')).toHaveAttribute('aria-invalid', 'true');
    expect(within(d).getByLabelText('توضیحات')).toHaveAccessibleDescription(/حداقل ۵ حرف/);
  });

  it('پیش از انتخاب شرکت، حالت خالی راهنما نشان داده می‌شود', async () => {
    const { user } = await openPanelAs(USERS.admin);
    await openTab(user, 'پرسنل شرکت');
    expect(await screen.findByText('ابتدا یک شرکت انتخاب کنید.')).toBeInTheDocument();
    expect(screen.getByText(/پس از انتخاب شرکت نمایش داده می‌شود/)).toBeInTheDocument();
  });

  it('جدول خالی: حالت خالی با راهنمای متناسب با جستجو', async () => {
    const { user } = await openPanelAs(USERS.branch);
    await openTab(user, 'مدیریت شرکت‌ها');
    await screen.findByText(/۲ شرکت فعال/);
    await user.type(screen.getByRole('textbox', { name: /جستجوی شرکت/ }), 'ناموجود');
    await user.click(screen.getByRole('button', { name: 'جستجو' }));
    const table = screen.getByRole('table', { name: 'شرکت‌ها' });
    expect(await within(table).findByText('شرکتی یافت نشد.')).toBeInTheDocument();
    expect(within(table).getByText('عبارت جستجو را تغییر دهید یا پاک کنید.')).toBeInTheDocument();
  });

  it('در بارگذاری اول جدول، اسکلت با role=status اعلام می‌شود', async () => {
    const state = createSeed('2026-10-12');
    const { user, backend } = await openPanelAs(USERS.branch, { state });
    let release!: () => void;
    const gate = new Promise<void>((r) => { release = r; });
    const search = backend.api.companies.search.bind(backend.api.companies);
    backend.api.companies.search = async (q) => { await gate; return search(q); };
    await openTab(user, 'مدیریت شرکت‌ها');
    const table = await screen.findByRole('table', { name: 'شرکت‌ها' });
    expect(within(table).getByRole('status')).toHaveTextContent('در حال بارگذاری');
    release();
    await waitFor(() => expect(within(table).queryByRole('status')).not.toBeInTheDocument());
    expect(table).toHaveTextContent('شرکت بتا');
  });
});
