# فرانت پنل نگین میثاق (React + TypeScript + Vite)

همهٔ ۹ تب نمونهٔ پنل (سانا) با ورود، منوی مبتنی بر مجوز و مخفی شدن دکمه‌ها بر اساس `Me`. راست‌به‌چپ و فارسی.

```bash
npm install
npm run dev        # http://localhost:5173 — بک‌اند شبیه‌سازی‌شده داخل مرورگر (بدون نیاز به سرویس)
npm run dev:real   # اتصال به Admin.Api و Facility Admin.Api (آدرس‌ها در .env.real)
npm test           # تست‌های داستان کاربری
npm run e2e        # Playwright (CHROMIUM_PATH اگر مرورگر Playwright نصب نیست)
npm run build
```

## کاربران نمونه (حالت شبیه‌سازی؛ رمز = نام کاربری، کپچا = عدد تصویر)

| نام کاربری | نقش | دامنه |
|---|---|---|
| `admin` | ادمین | سراسری |
| `digital` | شعبهٔ دیجیتال | سراسری (فقط مشاهده) |
| `branch` | کاربر شعبه | شعبهٔ ۱۵۰۰۰۲ (شرکت‌های آلفا و بتا) |
| `branch2` | کاربر شعبه | شعبهٔ ۱۵۰۰۰۳ (شرکت گاما) |
| `manager` | مدیر شرکت | شرکت آلفا |
| `hr.alfa` | منابع انسانی شرکت | شرکت آلفا |
| `manager3` | مدیر شرکت | شرکت گاما |

داده در localStorage می‌ماند؛ برای شروع دوباره: `localStorage.clear()` در کنسول مرورگر.

## ساختار

```
src/api/        types.ts (هم‌نام قراردادهای C#)، PanelApi.ts (همهٔ Endpointها)، HttpPanelApi.ts (سرویس واقعی)
src/mock/       بک‌اند شبیه‌سازی‌شده: catalog.ts (ماتریس ۰۵)، state.ts (داده)، rules.ts (فرمول اعتبار نمونه)، MockPanelApi.ts
src/auth/       AuthContext (Me، منو، can)، guard.ts (هر 401 ← صفحهٔ ورود)، permissions.ts (Allow/Deny با دامنه)
src/pages/      یک صفحه برای هر تب
src/stories/    تست‌های داستان کاربری (Docs/UserStory-Tests.md)
e2e/            Playwright
```

## ⚠ اتصال به سرویس واقعی

- قالب پاسخ پایه فرض شده `{ isSuccess, statusCode, message, data }` (`HttpPanelApi.unwrap`).
- خروجی کپچا فرض شده `{ token, image }`.
- `Me` واقعی فقط مجوزهای Allow را برمی‌گرداند؛ Deny دامنه‌دار فقط سمت سرور اعمال می‌شود (دکمه ممکن است دیده شود و سرور 403 بدهد).
- Facility و دیتابیس SQL Server و دادهٔ نمونه و فرانت را یک‌جا بالا بیاورید (بدون Identity واقعی؛ ورود و JWT را خود Facility در حالت Development می‌دهد):
  `powershell -ExecutionPolicy Bypass -File .\scripts\Run-FacilityDev.ps1`
  کاربرها از دادهٔ پنل ساخته می‌شوند (رمز = نام کاربری)؛ فهرستشان: `GET /DevIdentity/Users`. توکن JWT فقط در هدر `Authorization: Bearer` می‌رود، نه کوکی.
- صف‌ها و فهرست پرسنل با `pageSize=100` (سقف قرارداد) خوانده می‌شوند.
