# داستان‌های کاربری ← تست‌ها

هر داستان کاربری سند (v2) و معیار پذیرش، با تست اجراشونده. ستون «کجا»:
- **UI** = `frontend/src/stories/*.test.tsx` (Vitest + Testing Library): پنل React با کلیک و تایپ واقعی روی بک‌اند شبیه‌سازی‌شده
- **E2E** = `frontend/e2e/panel.spec.ts` (Playwright، Chromium واقعی)
- **.NET** = `tests/*` (xUnit): Handlerها و قواعد سرور
- **Facility** = `facilityservice/test/FacilityService.Tests/Handlers/*` (xUnit): Handlerهای واقعی Facility با MediatR و EF روی SQLite، با همان دادهٔ نمونهٔ فرانت؛
  `HttpPipelineTests` همین جریان را از HTTP (کنترلر، فیلتر مجوز، فرم multipart) تا دیتابیس اجرا می‌کند.

> بک‌اند شبیه‌سازی‌شدهٔ فرانت (`frontend/src/mock`) و Handlerهای Facility یک مجموعه قاعده را اجرا می‌کنند؛
> هر داستان هم در UI و هم روی سرور تست شده است (ستون «کجا»).

## ادمین
| داستان | تست | کجا |
|---|---|---|
| US-A1 همهٔ بخش‌ها و همهٔ شرکت‌ها | `admin › US-A1` ، `acceptance › معیار ۱ › admin` | UI، E2E |
| US-A2 ویرایش اطلاعات پایه و دلایل | `admin › US-A2` ، `DashboardAndBasicInfoTests.US_A2_…` ، `Reasons_are_soft_deleted…` | UI، Facility |
| US-A3 تعریف کاربر با نقش و دامنه، چک‌باکس نقش | `admin › US-A3` (۲ تست) | UI |
| US-A3 دسترسی به‌ازای کاربر | `admin › US-A3 … سلب یک مجوز` ، `UserOverrides`/`UpdatePanelUserPermissionsTests` | UI، .NET |
| US-A3 ضد ارتقا (فقط در حد اختیار خود) | `UserStoryTests.US_A3_…` ، `AssignmentResolverTests` | .NET |
| US-A4 گزارش تغییرات + بازگردانی فقط ادمین | `admin › US-A4` ، `digital › US-C3` (بدون دکمه)، `US_A4_change_log_…` ، `Delete_requires_letter_and_admin_can_restore…` | UI، Facility |
| US-A5 ثبت شرکت و لغو قرارداد با مدال الزامی | `admin › US-A5` ، `CompanyStoryTests.US_B2_…` ، `US_B6_…` | UI، Facility |
| US-A6 تأیید گروهی | `admin › US-A6` | UI |
| معیار میانگین ۳: حذف مستند فقط ادمین | `admin › ادمین تنها نقشی…` ، `branch › US-B4 و US-B5` ، `CompanyStoryTests.US_B5_…` | UI، Facility |

## شعبهٔ دیجیتال
| داستان | تست | کجا |
|---|---|---|
| US-C1 همه را می‌بیند، دکمهٔ عملیاتی ندارد | `digital › US-C1` ، `acceptance › معیار ۳` | UI |
| US-C2 با اعطای ادمین، دکمه ظاهر می‌شود | `digital › US-C2` | UI |
| US-C3 داشبورد کامل + خروجی، گزارش بدون بازگردانی | `digital › US-C3` | UI |
| US-C4 ماتریس و کاربران فقط مشاهده | `digital › US-C4` | UI |

## کاربر شعبه
| داستان | تست | کجا |
|---|---|---|
| US-B1 فقط شرکت‌های شعبهٔ خود (+ ۴۰۴ برای بقیه) | `branch › US-B1` ، `CompanyStoryTests.US_B1_…` | UI، Facility |
| US-B2 ثبت شرکت با ثبت‌کننده؛ سقف طرح | `branch › US-B2` (۲ تست)، `CompanyStoryTests.US_B2_…` ، `HttpPipelineTests` | UI، Facility |
| US-B3 جستجو | `branch › US-B3` ، `CompanyStoryTests.US_B3_…` | UI، Facility |
| US-B4 میانگین دستی با تأیید و به حروف | `branch › US-B4 و US-B5` ، `CompanyStoryTests.US_B4_…` | UI، Facility |
| US-B5 مستندات، هینت «مستندی پیوست نشده»، فرمت | `branch › US-B4 و US-B5` ، `branch › US-B5: فرمت…` | UI |
| US-B6 جزئیات و ثبت‌کننده، لغو قرارداد | `branch › US-B6` ، `CompanyStoryTests.US_B6_…` | UI، Facility |
| US-B7 صف تأیید اعتبارات فقط شعبهٔ خود | `branch › US-B7` ، `workflow › جریان کامل` ، `LoanWorkflowTests.Full_workflow_…` | UI، Facility |
| US-B8 گروهی با دلیل الزامی؛ مرحلهٔ پس از تأیید | `branch › US-B8` (۲ تست)، `Full_workflow_…` ، `Group_reject_uses_one_reason…` | UI، Facility |
| US-B9 داشبورد و گزارش فقط شعبهٔ خود | `branch › US-B9` ، `Dashboard_numbers_are_limited_to_user_scope` | UI، Facility |

## منابع انسانی شرکت
| داستان | تست | کجا |
|---|---|---|
| US-E1 فقط پرسنل شرکت خود | `hr › US-E1` ، `acceptance › معیار ۴` ، `PersonnelStoryTests.US_E1_…` | UI، Facility |
| US-E2 معرفی دستی و اکسل با خطای هر ردیف | `hr › US-E2` (۳ تست)، `PersonnelStoryTests.US_E2_…` (CSV، XLSX و XLS قدیمی) | UI، Facility |
| US-E3 وضعیت و علت رد، اصلاح و ارسال دوباره، قفل بعد از وام | `hr › US-E3` (۲ تست)، `PersonnelStoryTests.US_E3_…` | UI، Facility |
| US-E4 بنر وضعیت و اعتبار؛ روز غیرمجاز | `hr › US-E4` (۲ تست)، `LoanWorkflowTests.US_E4_…` ، `CreditRulesTests` | UI، Facility |
| US-E5 هینت زنده (به حروف، مجاز/غیرمجاز، تعداد) | `hr › US-E5` ، `LoanWorkflowTests.US_E5_and_D6_…` | UI، Facility |

## مدیر شرکت
| داستان | تست | کجا |
|---|---|---|
| US-D1 تأیید/رد افراد (گروهی، با دلیل) | `manager › US-D1` (۲ تست)، `PersonnelStoryTests.US_D1_…` | UI، Facility |
| US-D2، US-D3 بنر و ثبت با مبلغ متفاوت | `manager › US-D2 و US-D3` ، `LoanWorkflowTests.US_D3_…` | UI، Facility |
| US-D4 حذف فرد قبل از تصمیم | `manager › US-D4` ، `US_D4_and_D5_…` | UI، Facility |
| US-D5 لغو قبل از تأیید اعتبارات | `manager › US-D5` ، `US_D4_and_D5_…` | UI، Facility |
| US-D6 «حداکثر تا N نفر» | `manager › US-D6` ، `US_E5_and_D6_…` | UI، Facility |
| US-D7 داشبورد فقط شرکت خود | `manager › US-D7` ، `Dashboard_numbers_are_limited_to_user_scope` | UI، Facility |
| تب «تأیید مدیر شرکت» ← صف تأیید اعتبارات | `manager › تب تأیید مدیر…` ، E2E «جریان وام» | UI، E2E |

## معیارهای پذیرش و قواعد فرایندی
| معیار | تست | کجا |
|---|---|---|
| ۱ تب بدون دسترسی کاملاً مخفی | `acceptance › معیار ۱` (۵ نقش) | UI، E2E |
| ۴ دستکاری URL | `acceptance › معیار ۴` (۲ تست)، `US_B1_…` ، `US_E1_…` (۴۰۴ برای منبع خارج از دامنه) | UI، Facility |
| ۶ تغییر دسترسی ← خروج و ورود دوباره | `acceptance › معیار ۶` ، `UserStoryTests.Acceptance6_…` | UI، .NET |
| غیرفعال‌سازی ← خروج فوری | `UserStoryTests.US_DigitalBranch_…` | .NET |
| قواعد ۱–۵ جریان وام و گزارش | `workflow › جریان کامل وام` ، `Full_workflow_…` ، `Pending_counts_…` ، `HttpPipelineTests` | UI، Facility |
| قواعد ۹ و ۱۰ (سقف اعتبار، بازهٔ یک ماه) | `workflow › مجموع بیش از…` ، `US_D3_…` | UI، Facility |
| عدد به حروف، تاریخ شمسی | `lib/format.test.ts` | UI |

## اجرا
```bash
cd frontend && npm install
npm test                                    # ۵۹ تست UI
CHROMIUM_PATH=/path/to/chrome npm run e2e   # ۶ تست مرورگر
cd .. && dotnet test identityservice/IdentityService.sln   # ۱۱۲ تست Identity
dotnet test facilityservice/FacilityService.sln         # ۵۵ تست Facility (تست Minio بدون سرور Skip می‌شود)
```
