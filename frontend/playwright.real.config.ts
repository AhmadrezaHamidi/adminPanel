import { defineConfig } from '@playwright/test';

// همان اسموک روی سرویس‌های واقعی (Admin.Api روی 5079 و FacilityService.Api روی 5089 با دادهٔ نمونه):
//   npx playwright test -c playwright.real.config.ts
// پیش‌نیاز: پشتهٔ توسعه بالا باشد (README بخش «اجرای کامل محلی»). جریان وام دادهٔ نمونه را تغییر می‌دهد؛ برای اجرای دوباره دیتابیس را تازه کن.
export default defineConfig({
  testDir: './e2e',
  timeout: 60_000,
  use: {
    baseURL: 'http://localhost:5174',
    locale: 'fa-IR',
    screenshot: 'only-on-failure',
    launchOptions: process.env.CHROMIUM_PATH ? { executablePath: process.env.CHROMIUM_PATH } : {},
  },
  webServer: { command: 'npx vite --mode real --port 5174 --strictPort', url: 'http://localhost:5174', reuseExistingServer: true },
});
