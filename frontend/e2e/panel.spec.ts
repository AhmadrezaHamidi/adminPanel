import { expect, test, type Page } from '@playwright/test';

// اسموک مرورگر: ورود هر نقش، تب‌های مجاز، و جریان «ثبت ← تأیید مدیر ← تأیید اعتبارات».

async function login(page: Page, user: string) {
  await page.goto('/');
  await page.evaluate(() => localStorage.clear());
  await page.goto('/');
  await page.waitForLoadState('networkidle');
  await page.getByLabel('نام کاربری').fill(user);
  await page.getByLabel('رمز عبور').fill(user);
  const src = (await page.getByAltText('تصویر کد امنیتی').getAttribute('src'))!;
  await page.getByLabel('کد امنیتی').fill(decodeURIComponent(src).match(/>(\d{4})</)![1]);
  await page.getByRole('button', { name: 'ورود' }).click();
  await expect(page.getByRole('navigation', { name: 'بخش‌های پنل' })).toBeVisible();
}

const tabs = (page: Page) => page.getByRole('navigation', { name: 'بخش‌های پنل' }).getByRole('link');

test.describe.configure({ mode: 'serial' });

for (const [user, count] of [['admin', 9], ['digital', 8], ['branch', 5], ['manager', 5], ['hr.alfa', 2]] as const) {
  test(`${user}: ${count} تب`, async ({ page }) => {
    await login(page, user);
    await expect(tabs(page)).toHaveCount(count);
    await page.screenshot({ path: `test-results/${user}.png`, fullPage: true });
  });
}

test('جریان وام: منابع انسانی ثبت می‌کند ← مدیر شرکت تأیید می‌کند', async ({ page }) => {
  // ثبت درخواست فقط در «روز مجاز انتقال» (۲۹ هر ماه در دادهٔ نمونه) ممکن است؛ ساعت مرورگر روی ۲۹ مهر ۱۴۰۵
  // تا نتیجهٔ تست به تاریخ اجرای آن وابسته نباشد.
  await page.clock.install({ time: new Date('2026-10-21T10:00:00+03:30') });
  await login(page, 'hr.alfa');
  await page.getByRole('link', { name: 'تخصیص وام' }).click();
  await page.getByLabel('مبلغ وام برای هر نفر (ریال)').fill('50000000');
  await page.getByRole('checkbox', { name: 'انتخاب رضا کریمی' }).check();
  await expect(page.getByTestId('loan-hints')).toContainText('مجاز است');
  await page.getByRole('button', { name: 'ثبت درخواست برای پرسنل انتخاب‌شده' }).click();
  await expect(page.getByText('درخواست ثبت شد')).toBeVisible();
  await page.getByRole('button', { name: 'خروج از حساب' }).click();

  // localStorage حالت mock را نگه می‌دارد؛ این بار پاکش نمی‌کنیم
  await page.waitForLoadState('networkidle');
  await page.getByLabel('نام کاربری').fill('manager');
  await page.getByLabel('رمز عبور').fill('manager');
  const src = (await page.getByAltText('تصویر کد امنیتی').getAttribute('src'))!;
  await page.getByLabel('کد امنیتی').fill(decodeURIComponent(src).match(/>(\d{4})</)![1]);
  await page.getByRole('button', { name: 'ورود' }).click();
  await page.getByRole('link', { name: /تأیید مدیر شرکت/ }).click();
  await page.getByRole('button', { name: 'تأیید رضا کریمی' }).click();
  await page.getByRole('dialog').getByRole('button', { name: 'ثبت تأیید' }).click();
  await expect(page.getByRole('button', { name: 'تأیید رضا کریمی' })).toHaveCount(0);
  await page.screenshot({ path: 'test-results/manager-approval.png', fullPage: true });
});
