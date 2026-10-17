import { defineConfig } from '@playwright/test';

// اجرای پنل در مرورگر واقعی (Chromium) روی بک‌اند شبیه‌سازی‌شده: npm run e2e
export default defineConfig({
  testDir: './e2e',
  timeout: 60_000,
  use: {
    baseURL: 'http://localhost:5173',
    locale: 'fa-IR',
    screenshot: 'only-on-failure',
    launchOptions: process.env.CHROMIUM_PATH ? { executablePath: process.env.CHROMIUM_PATH } : {},
  },
  webServer: { command: 'npx vite --port 5173 --strictPort', url: 'http://localhost:5173', reuseExistingServer: true },
});
