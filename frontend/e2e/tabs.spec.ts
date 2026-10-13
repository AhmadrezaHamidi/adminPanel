import { expect, test, type Page } from '@playwright/test';

// هر نقش همهٔ تب‌های مجازش را باز می‌کند؛ هیچ پیام خطا (role=alert) نباید ظاهر شود.
// روی بک‌اند شبیه‌سازی‌شده (npm run e2e) و روی سرویس‌های واقعی (playwright.real.config.ts) اجرا می‌شود.

async function login(page: Page, user: string) {
  await page.goto('/');
  await page.evaluate(() => localStorage.clear());
  await page.goto('/');
  await page.getByLabel('نام کاربری').fill(user);
  await page.getByLabel('رمز عبور').fill(user);
  const src = (await page.getByAltText('تصویر کد امنیتی').getAttribute('src'))!;
  await page.getByLabel('کد امنیتی').fill(decodeURIComponent(src).match(/>(\d{4})</)![1]);
  await page.getByRole('button', { name: 'ورود' }).click();
  await expect(page.getByRole('navigation', { name: 'بخش‌های پنل' })).toBeVisible();
}

for (const user of ['admin', 'digital', 'branch', 'branch2', 'manager', 'hr.alfa', 'manager3']) {
  test(`${user}: همهٔ تب‌ها بدون خطا باز می‌شوند`, async ({ page }) => {
    await login(page, user);
    const links = page.getByRole('navigation', { name: 'بخش‌های پنل' }).getByRole('link');
    const titles = await links.allTextContents();
    expect(titles.length).toBeGreaterThan(0);
    for (let i = 0; i < titles.length; i++) {
      await links.nth(i).click();
      await page.waitForLoadState('networkidle');
      await expect(page.getByText('به این بخش دسترسی ندارید')).toHaveCount(0);
      const alerts = page.getByRole('alert');
      expect(await alerts.allTextContents(), `${user} › ${titles[i]}`).toEqual([]);
    }
  });
}
