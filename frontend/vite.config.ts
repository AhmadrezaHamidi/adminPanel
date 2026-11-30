/// <reference types="vitest" />
import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';

// حالت پیش‌فرض (npm run dev): بک‌اند شبیه‌سازی‌شده داخل مرورگر (src/mock) — بدون نیاز به سرویس‌ها.
// حالت real (npm run dev:real): درخواست‌ها به Admin.Api و Facility Admin.Api پروکسی می‌شوند (.env.real؛ برای Stage یا آدرس شخصی: .env.real.local).
// secure: false ← گواهی توسعهٔ localhost و گواهی CA ِ داخلی Stage را رد نکند (فقط سرور توسعهٔ Vite).
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, '.', '');
  return {
    plugins: [react()],
    server: {
      port: 5173,
      proxy: {
        '/api/admin': { target: env.ADMIN_API_URL || 'http://localhost:5005', changeOrigin: true, secure: false, rewrite: (p) => p.replace(/^\/api\/admin/, '') },
        '/api/facility': { target: env.FACILITY_API_URL || 'http://localhost:55454', changeOrigin: true, secure: false, rewrite: (p) => p.replace(/^\/api\/facility/, '') },
      },
    },
    test: {
      environment: 'jsdom',
      globals: true,
      setupFiles: ['./src/test/setup.ts'],
      include: ['src/**/*.test.{ts,tsx}'],
      testTimeout: 20000,
    },
  };
});
