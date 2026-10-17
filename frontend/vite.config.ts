/// <reference types="vitest" />
import { defineConfig, loadEnv } from 'vite';
import react from '@vitejs/plugin-react';

// حالت پیش‌فرض (npm run dev): بک‌اند شبیه‌سازی‌شده داخل مرورگر (src/mock) — بدون نیاز به سرویس‌ها.
// حالت real (npm run dev:real): درخواست‌ها به Admin.Api و FacilityService.Api پروکسی می‌شوند (.env.real).
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, '.', '');
  return {
    plugins: [react()],
    server: {
      port: 5173,
      proxy: {
        '/api/admin': { target: env.ADMIN_API_URL || 'http://localhost:5005', changeOrigin: true, rewrite: (p) => p.replace(/^\/api\/admin/, '') },
        '/api/facility': { target: env.FACILITY_API_URL || 'http://localhost:55454', changeOrigin: true, rewrite: (p) => p.replace(/^\/api\/facility/, '') },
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
