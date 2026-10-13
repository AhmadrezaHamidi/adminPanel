# فهرست کامل API پنل تسهیلات سازمانی (Admin + Facility)

همهٔ Endpointها، Commandها و Queryهای هر دو سرویس در یک جا.
منابع: سند «ماتریس دسترسی‌ها و داستان‌های کاربری» (v2)، «جدول مشخصات فنی ورودی‌ها» و نمونهٔ HTML پنل (سانا).

## ۱. دو سرویس، یک پنل

| | Admin.Api (IdentityService) | FacilityService.Api |
|---|---|---|
| مسئولیت | ورود، منو، کاربران پنل، نقش‌ها، مجوزها، لاگ امنیتی | اطلاعات پایه، شرکت‌ها، پرسنل، وام، تأییدها، داشبورد، گزارش تغییرات |
| تب‌های پنل | مدیریت کاربران | ۸ تب دیگر |
| کد این ریپو | **کامل**: Command/Query + Handler + Repository + Controller + تست | **کامل با Entity پیشنهادی**: Domain + Command/Query + Handler + DbContext + Controller + احراز مجوز + تست |
| Swagger | `Admin.Api` (راهنما: `AdminPanel-Flows.md`) | `FacilityService.Api` (راهنما: `Facility-Flows.md`) |

**احراز مجوز در Facility:**
```
مرورگر ──کوکی token──► FacilityService.Api
                         [RequireFacilityPermission(key…)]
                              │ POST Internal/Authorization/Resolve  (X-Api-Key)
                              ▼
                         Admin.Api ── نشست، نسخهٔ دسترسی، کاربر فعال ──► { کاربر، شعبه، grants[] }
                              │ (کش ۵ ثانیه با هش توکن)
                              ▼
   Handler:  user.CanOn(key, company.BranchCode, company.Id)     ← چک روی یک منبع
             user.Permissions.ScopeFor(key).Apply(query, …)       ← فیلتر لیست قبل از صفحه‌بندی
```
مجوز را فقط Identity تعیین می‌کند؛ Facility جدول نقش یا مجوز ندارد.

## ۲. تب‌ها ← Endpointها

| تب (نمونهٔ پنل) | سرویس | Endpointهای اصلی | کلید دیدن تب |
|---|---|---|---|
| اطلاعات پایه طرح | Facility | `BasicInfo/*` | `facility.basic-info.view` |
| مدیریت شرکت‌ها | Facility | `Companies/*` (+ Balances، Documents، Cancel) | `facility.companies.view` |
| پرسنل شرکت | Facility | `Companies/{id}/Personnel`، `Personnel/*` | `facility.personnel.view` |
| تخصیص وام | Facility | `Companies/{id}/Credit`، `…/LoanRequests`، `LoanRequests/*`، `LoanBatches/*` | `facility.loans.view` |
| تأیید مدیر شرکت | Facility | `ManagerApprovals/*` | `facility.manager-approval.view` |
| تأیید اعتبارات | Facility | `CreditApprovals/*`، `DigitalApprovals/*` | `facility.credit-approval.view` |
| داشبورد مدیریتی | Facility | `Dashboard/*` | `facility.dashboard.view` |
| مدیریت کاربران | Admin | `UserManagement/*`، `Lookups/*` | `admin.users.read` |
| گزارش تغییرات | هر دو | `ChangeLogs/*` (Facility) + `UserManagement/SecurityAudit` (کاربران) | `facility.audit.view` |
| (سرتیتر، منو، خروج) | Admin | `Authentication/*` | — |

## ۳. همهٔ Endpointها

جدول‌ها از کد کنترلرها ساخته می‌شوند: `python3 tools/generate-api-catalog.py --write`.
«مجوز» یعنی کاربر حداقل یکی از کلیدها را در یک دامنه داشته باشد؛ چک روی شرکت/شعبهٔ هدف در Handler است.
در `…/Decisions` تأیید و رد هرکدام کلید خودشان را لازم دارند (کنترلر بر اساس `decision` چک می‌کند).

<!-- generated:endpoints:start -->
### Admin.Api (IdentityService) — 39 Endpoint

| متد | مسیر | Command / Query | مجوز | شرح |
|---|---|---|---|---|
| POST | `/Authentication/Login` | `LoginQuery` | Anonymous | ورود به پنل |
| GET | `/Authentication/Generate` | `GenerateCaptchaQuery` | Anonymous | دریافت کپچا |
| GET | `/Authentication/Me` | `GetMeQuery` | نشست معتبر | اطلاعات کاربر جاری |
| GET | `/Authentication/MainMenu` | `GetPanelMenuQuery` | نشست معتبر | منوی کاربر جاری |
| POST | `/Authentication/ChangePassword` | `ChangeOwnPasswordCommand` | نشست معتبر | تغییر رمز توسط خود کاربر |
| POST | `/Authentication/Logout` | `LogoutQuery` | نشست معتبر | خروج |
| POST | `/Internal/Authorization/Resolve` | `ResolvePanelSessionQuery` | API Key | توکن کاربر پنل ← کاربر و مجوزهای لحظه‌ای |
| GET | `/Lookups/Roles` | `GetRoleLookupQuery` | `admin.users.write`, `admin.users.assign` | نقش‌ها/گروه‌های فعال |
| GET | `/Lookups/Branches` | `GetBranchLookupQuery` | `admin.users.write`, `admin.users.assign` | جستجوی شعب |
| GET | `/Lookups/Companies` | `GetCompanyLookupQuery` | `admin.users.write`, `admin.users.assign` | جستجوی شرکت‌ها |
| GET | `/UserManagement/Accesses` | `SearchPermissionsQuery` | `admin.permissions.read` | جستجوی مجوزها |
| GET | `/UserManagement/Accesses/Tree` | `GetPermissionTreeQuery` | `admin.permissions.read`, `admin.roles.read`, `admin.users.read` | درخت کامل مجوزها |
| GET | `/UserManagement/Accesses/{id}` | `GetPermissionQuery` | `admin.permissions.read` | جزئیات مجوز |
| PUT | `/UserManagement/Accesses/{id}` | `UpdatePermissionCommand` | `admin.permissions.write` | ویرایش نمایشی مجوز |
| GET | `/UserManagement/Roles` | `SearchRolesQuery` | `admin.roles.read` | جستجوی نقش‌ها |
| GET | `/UserManagement/Roles/{id}` | `GetRoleQuery` | `admin.roles.read` | جزئیات نقش (به‌همراه شناسهٔ مجوزها و RowVersion) |
| POST | `/UserManagement/Roles` | `CreateRoleCommand` | `admin.roles.write` | ایجاد نقش |
| PUT | `/UserManagement/Roles/{id}` | `UpdateRoleCommand` | `admin.roles.write` | ویرایش اطلاعات نقش |
| PUT | `/UserManagement/Roles/{id}/Permissions` | `UpdateRolePermissionsCommand` | `admin.roles.write` | تعیین مجوزهای نقش (چک‌باکس‌ها) |
| PUT | `/UserManagement/Roles/{id}/Active` | `SetRoleActiveCommand` | `admin.roles.write` | فعال/غیرفعال کردن نقش |
| GET | `/UserManagement/AccessMatrix` | `GetAccessMatrixQuery` | `admin.roles.read`, `admin.groups.read` | ماتریس نقش × مجوز (فقط خواندنی) |
| PUT | `/UserManagement/AccessMatrix` | `UpdateAccessMatrixCommand` | `admin.roles.write` | ذخیرهٔ گروهی ماتریس نقش × مجوز |
| GET | `/UserManagement/Groups` | `SearchRolesQuery` | `admin.groups.read` | جستجوی گروه‌ها |
| GET | `/UserManagement/Groups/{id}` | `GetRoleQuery` | `admin.groups.read` | جزئیات گروه |
| POST | `/UserManagement/Groups` | `CreateRoleCommand` | `admin.groups.write` | ایجاد گروه |
| PUT | `/UserManagement/Groups/{id}` | `UpdateRoleCommand` | `admin.groups.write` | ویرایش اطلاعات گروه |
| PUT | `/UserManagement/Groups/{id}/Permissions` | `UpdateRolePermissionsCommand` | `admin.groups.write` | تعیین مجوزهای گروه |
| PUT | `/UserManagement/Groups/{id}/Active` | `SetRoleActiveCommand` | `admin.groups.write` | فعال/غیرفعال کردن گروه |
| GET | `/UserManagement/PanelUsers` | `SearchPanelUsersQuery` | `admin.users.read` | جستجوی کاربران پنل |
| GET | `/UserManagement/PanelUsers/{id}` | `GetPanelUserQuery` | `admin.users.read` | جزئیات کاربر (نقش‌ها، استثناها و RowVersion) |
| POST | `/UserManagement/PanelUsers` | `CreatePanelUserCommand` | `admin.users.write`, `admin.users.assign` | تعریف کاربر جدید |
| PUT | `/UserManagement/PanelUsers/{id}` | `UpdatePanelUserCommand` | `admin.users.write` | ویرایش اطلاعات کاربر |
| PUT | `/UserManagement/PanelUsers/{id}/Active` | `SetPanelUserActiveCommand` | `admin.users.write` | فعال/غیرفعال کردن کاربر |
| PUT | `/UserManagement/PanelUsers/{id}/Assignments` | `UpdatePanelUserAssignmentsCommand` | `admin.users.assign` | تعیین نقش‌ها و دامنه‌های کاربر |
| PUT | `/UserManagement/PanelUsers/{id}/Permissions` | `UpdatePanelUserPermissionsCommand` | `admin.users.assign` | اعطا/سلب مجوز به‌ازای کاربر (چک‌باکس‌ها) |
| GET | `/UserManagement/PanelUsers/{id}/EffectivePermissions` | `GetPanelUserEffectivePermissionsQuery` | `admin.users.read` | مجوزهای مؤثر کاربر |
| POST | `/UserManagement/PanelUsers/{id}/ResetPassword` | `ResetPanelUserPasswordCommand` | `admin.users.reset-password` | بازنشانی رمز کاربر |
| POST | `/UserManagement/PanelUsers/{id}/RevokeSessions` | `RevokePanelUserSessionsCommand` | `admin.users.revoke-sessions` | خروج اجباری کاربر از همهٔ نشست‌ها |
| GET | `/UserManagement/SecurityAudit` | `SearchSecurityAuditQuery` | `admin.audit.read` | لاگ تغییرات کاربران و دسترسی‌ها |

### FacilityService.Api — 54 Endpoint

| متد | مسیر | Command / Query | مجوز | شرح |
|---|---|---|---|---|
| GET | `/BasicInfo/Schemes` | `GetSchemesQuery` | `facility.basic-info.view`, `facility.companies.view`, `facility.loans.credit.view` | طرح‌های کلان (نگین میثاق، شجره طیبه، ...) |
| GET | `/BasicInfo/{schemeId}` | `GetBasicInfoQuery` | `facility.basic-info.view`, `facility.companies.create`, `facility.companies.edit`, `facility.loans.credit.view` | تنظیمات یک طرح (نرخ‌ها، مدت‌ها، ضرایب، جدول درصد قابل استفاده) |
| PUT | `/BasicInfo/{schemeId}` | `UpdateBasicInfoCommand` | `facility.basic-info.edit` | ذخیرهٔ تنظیمات پایه |
| GET | `/BasicInfo/{schemeId}/Plans` | `GetPlansQuery` | `facility.basic-info.view`, `facility.companies.view`, `facility.loans.credit.view` | طرح‌های قابل انتخاب (عقد × نرخ × مدت) |
| GET | `/BasicInfo/Reasons` | `ReasonType` | `facility.basic-info.view`, `facility.companies.contract.cancel`, `facility.companies.documents.upload`, `facility.loans.cancel`, `facility.manager-approval.reject`, `facility.credit-approval.reject`, `facility.credit-approval.stage`, `facility.personnel.approve` | فهرست‌های داینامیک |
| POST | `/BasicInfo/Reasons` | `CreateReasonCommand` | `facility.basic-info.edit` | افزودن دلیل جدید |
| PUT | `/BasicInfo/Reasons/{id}` | `UpdateReasonCommand` | `facility.basic-info.edit` | ویرایش/غیرفعال کردن دلیل |
| DELETE | `/BasicInfo/Reasons/{id}` | `DeleteReasonCommand` | `facility.basic-info.edit` | حذف دلیل (نرم) |
| GET | `/Companies` | `SearchCompaniesQuery` | `facility.companies.view` | فهرست شرکت‌ها |
| GET | `/Companies/Lookup` | `string` | `facility.companies.view`, `facility.personnel.view`, `facility.loans.view`, `facility.manager-approval.view`, `facility.credit-approval.view`, `facility.dashboard.view`, `facility.audit.view` | Dropdown «انتخاب شرکت» |
| GET | `/Companies/{id}` | `GetCompanyQuery` | `facility.companies.view` | جزئیات شرکت و ثبت‌کننده (US-B6) |
| POST | `/Companies` | `CreateCompanyCommand` | `facility.companies.create` | ثبت شرکت جدید (US-B2) |
| PUT | `/Companies/{id}` | `UpdateCompanyCommand` | `facility.companies.edit` | ویرایش شرکت |
| DELETE | `/Companies/{id}` | `DeleteCompanyCommand` | `facility.companies.delete` | حذف شرکت (نرم) |
| POST | `/Companies/{id}/Cancel` | `CancelCompanyContractCommand` | `facility.companies.contract.cancel` | لغو قرارداد (مدال تصمیم) |
| GET | `/Companies/{id}/AgreementFile` | `DownloadAgreementFileQuery` | `facility.companies.view` | دانلود فایل تفاهم‌نامه |
| GET | `/Companies/{id}/Balances` | `GetCompanyBalancesQuery` | `facility.companies.view` | میانگین موجودی ماه‌های سال جاری قرارداد + مانده اعتبار |
| PUT | `/Companies/{id}/Balances` | `UpdateCompanyBalancesCommand` | `facility.companies.balance.edit` | ذخیرهٔ میانگین‌ها (US-B4) |
| GET | `/Companies/{id}/Balances/Documents` | `string` | `facility.companies.documents.view` | مستندات میانگین (US-B5) |
| POST | `/Companies/{id}/Balances/Documents` | `UploadBalanceDocumentsCommand` | `facility.companies.documents.upload` | الصاق یک یا چند مستند |
| GET | `/Companies/{id}/Balances/Documents/{documentId}` | `DownloadBalanceDocumentQuery` | `facility.companies.documents.view` | دانلود مستند |
| DELETE | `/Companies/{id}/Balances/Documents/{documentId}` | `DeleteBalanceDocumentCommand` | `facility.companies.documents.delete` | حذف مستند (فقط ادمین) |
| GET | `/Companies/{companyId}/Personnel` | `SearchPersonnelQuery` | `facility.personnel.view`, `facility.loans.create` | پرسنل یک شرکت |
| GET | `/Personnel/{id}` | `GetPersonnelQuery` | `facility.personnel.view` | جزئیات و تاریخچهٔ وضعیت (US-E3) |
| POST | `/Companies/{companyId}/Personnel` | `CreatePersonnelCommand` | `facility.personnel.create` | افزودن پرسنل |
| PUT | `/Personnel/{id}` | `UpdatePersonnelCommand` | `facility.personnel.edit` | ویرایش یا اصلاح و ارسال دوباره |
| POST | `/Personnel/{id}/Delete` | `DeletePersonnelCommand` | `facility.personnel.delete` | حذف پرسنل |
| GET | `/Personnel/Import/Template` | `GetPersonnelImportTemplateQuery` | `facility.personnel.upload` | دانلود نمونه فایل اکسل |
| POST | `/Companies/{companyId}/Personnel/Import` | `ImportPersonnelCommand` | `facility.personnel.upload` | بارگذاری گروهی (US-E2) |
| GET | `/Personnel/Import/{batchId}` | `GetPersonnelImportQuery` | `facility.personnel.upload` | نتیجهٔ یک بارگذاری |
| POST | `/Personnel/Decisions` | `DecidePersonnelCommand` | `facility.personnel.approve` | تأیید/رد افراد معرفی‌شده (US-D1) |
| GET | `/Companies/{companyId}/Credit` | `DateOnly` | `facility.loans.credit.view` | اعتبار طرح‌ها و بنر وضعیت (US-E4، D2) |
| POST | `/Companies/{companyId}/LoanRequests/Preview` | `PreviewLoanRequestQuery` | `facility.loans.create` | هینت‌های زندهٔ فرم (US-E5، D6) |
| POST | `/Companies/{companyId}/LoanRequests` | `CreateLoanRequestsCommand` | `facility.loans.create` | ثبت درخواست برای پرسنل انتخاب‌شده (US-D3) |
| GET | `/LoanRequests` | `SearchLoanRequestsQuery` | `facility.loans.view` | درخواست‌های وام |
| GET | `/LoanRequests/{id}` | `GetLoanRequestQuery` | `facility.loans.view`, `facility.manager-approval.view`, `facility.credit-approval.view` | جزئیات درخواست و تاریخچهٔ تصمیم‌ها |
| POST | `/LoanBatches/{batchId}/Members` | `AddLoanBatchMemberCommand` | `facility.loans.members.edit` | افزودن فرد به درخواست (US-D4) |
| DELETE | `/LoanBatches/{batchId}/Members/{requestId}` | `RemoveLoanBatchMemberCommand` | `facility.loans.members.edit` | حذف فرد از درخواست (US-D4) |
| POST | `/LoanRequests/{id}/Cancel` | `CancelLoanRequestCommand` | `facility.loans.cancel` | لغو درخواست یک نفر (US-D5) |
| GET | `/ManagerApprovals` | `GetApprovalQueueQuery` | `facility.manager-approval.view` | صف تأیید مدیر شرکت |
| POST | `/ManagerApprovals/Decisions` | `DecideLoanRequestsCommand` | `facility.manager-approval.approve`, `facility.manager-approval.reject` | تأیید/رد گروهی یا تکی مدیر شرکت |
| GET | `/CreditApprovals` | `GetApprovalQueueQuery` | `facility.credit-approval.view` | صف تأیید اعتبارات (US-B7) |
| POST | `/CreditApprovals/Decisions` | `DecideLoanRequestsCommand` | `facility.credit-approval.approve`, `facility.credit-approval.reject` | تأیید/رد اعتبارات، تکی یا گروهی (US-B8) |
| PUT | `/CreditApprovals/{requestId}/PostApprovalStage` | `SetPostApprovalStageCommand` | `facility.credit-approval.stage` | تغییر مرحلهٔ پس از تأیید |
| GET | `/DigitalApprovals` | `GetApprovalQueueQuery` | `facility.digital-approval.decide`, `facility.credit-approval.view` | صف تأیید شعبهٔ دیجیتال |
| POST | `/DigitalApprovals/Decisions` | `DecideLoanRequestsCommand` | `facility.digital-approval.decide` | تأیید/رد شعبهٔ دیجیتال |
| GET | `/Approvals/PendingCounts` | `GetPendingCountsQuery` | نشست معتبر | تعداد در انتظار روی تب‌ها |
| GET | `/Dashboard` | `GetDashboardQuery` | `facility.dashboard.view` | KPIها و نمودارها |
| GET | `/Dashboard/CompanyRanking` | `GetCompanyRankingQuery` | `facility.dashboard.view` | رتبه‌بندی شرکت‌ها |
| GET | `/Dashboard/Exports/{report}` | `ExportDashboardQuery` | `facility.dashboard.export` | خروجی CSV (۵ دکمه) |
| GET | `/ChangeLogs` | `SearchChangeLogsQuery` | `facility.audit.view` | لاگ عملیات |
| GET | `/ChangeLogs/Export` | `ExportChangeLogsQuery` | `facility.audit.export` | خروجی اکسل گزارش |
| POST | `/ChangeLogs/{id}/Restore` | `RestoreChangeCommand` | `facility.audit.restore` | بازگردانی عملیات (US-A4) |
| GET | `/Internal/Companies/Lookup` | `string` | API Key | Lookup همهٔ شرکت‌ها برای Identity |
<!-- generated:endpoints:end -->

## ۴. کلیدهای مجوز

- Admin: ۱۲ کلید در `src/IdentityService.Domain/Authorization/AdminPermissionKeys.cs`
- Facility: ۳۵ کلید در `src/IdentityService.Domain/Authorization/FacilityPermissionKeys.cs`
  (نسخهٔ Facility: `facilityservice/src/FacilityService.Application/Authorization/FacilityPermissionKeys.cs` — تست یکسان بودنشان را چک می‌کند)
- پیش‌فرض نقش‌ها و تناقض‌های سند: `Docs/AdminPanel-Matrix-Mapping.md`
- Seed: `Database/04` (Admin)، `Database/05` (Facility)، `Database/07` (اختیاری، ۷ نقش نمونهٔ پنل)

## ۵. چیزی که از نمونهٔ پنل (سانا) گرفته شد

| در نمونه | در کد |
|---|---|
| تب جدای «تأیید مدیر شرکت» | `ManagerApprovals/*` + کلیدهای `facility.manager-approval.*` |
| سرویس‌های جدا برای هر عمل (افزودن، ویرایش، حذف، بارگذاری پرسنل؛ ویرایش و حذف شرکت؛ تأیید و رد جدا) | کلیدهای جدا (۳۵ کلید به‌جای ۲۶) |
| «مرحلهٔ پس از تأیید» و «دلایل عدم اعطای غیرحضوری» | `PUT CreditApprovals/{id}/PostApprovalStage` + `ReasonType.RemoteGrantDenied` |
| جدول چک‌باکس همهٔ نقش‌ها با یک دکمهٔ ذخیره | `PUT UserManagement/AccessMatrix` (همه یا هیچ) |
| نام و کد شعبه در فرم کاربر | `BranchCode`، `BranchName` روی کاربر پنل (`Database/06`) و در `Me` و Resolve |
| «ثبت‌کننده» روی شرکت (نام و کد کاربر + نام و کد شعبه) | `RegistrarDto` از `FacilityPanelUser.ToRegistrar()` |
| ستون‌ها و فیلترهای پرسنل، جدول اعتبار، داشبورد، ۵ خروجی CSV | DTOها و Queryهای همان نام |
| ۷ نقش سلسله‌مراتب بانک | `Database/07_optional_prototype_roles.sql` (اختیاری؛ ⚠ Q18) |

**چیزی که در نمونه هست ولی عمداً همان‌طور پیاده نشد:**
- نمونه دسترسی را فقط در مرورگر مخفی می‌کند و دادهٔ هیچ نقشی را محدود نمی‌کند؛ اینجا همهٔ چک‌ها سمت سرور است.
- در نمونه تغییر دسترسی کاربر را خارج نمی‌کند؛ اینجا نشست باطل می‌شود (معیار پذیرش ۶).
- نمونه کاربر را حذف می‌کند؛ اینجا غیرفعال می‌شود (سند: «غیرفعال‌سازی»).

## ۶. قواعدی که Handlerهای Facility رعایت می‌کنند

پیاده‌سازی: `facilityservice/src/FacilityService.Application/Handler/<Context>/Commands|Queries/<Name>/` (پایهٔ مشترک: `FacilityPanelHandlerBase`، پایهٔ هر بخش: `Handler/<Context>/Shared`)؛ هر قاعده تست دارد (`facilityservice/test/FacilityService.Tests/Handlers`).

1. **دامنه در هر Query لیست:** `ScopeFor(key).Apply(query, x => x.BranchCode, x => x.CompanyId)` قبل از Count و Skip/Take.
2. **دامنه در هر Command و Get تکی:** منبع را بخوان، بعد `CanOn(key, branchCode, companyId)`؛ اگر نه ← «پیدا نشد» (نه 403، تا وجود رکورد لو نرود).
3. **پرسنل در انتظار/ردشده** فقط برای ادمین و نقش‌های همان شرکت؛ تأییدشده برای همه (معیار پرسنل ۳).
4. **قواعد مرحله‌ای مجوز نیستند**، در Domain چک می‌شوند: لغو فقط قبل از تأیید اعتبارات؛ ویرایش پرسنل فقط قبل از تأیید مدیر؛ پرسنلِ استفاده‌شده در وام قفل.
5. **تصمیم گروهی** در یک تراکنش؛ رکوردهای خارج از دامنه یا مرحله در `Skipped` برمی‌گردند.
6. **مجموع وام ≤ مانده اعتبار طرح**؛ `BaseDate` فقط در یک ماه گذشته بر اساس روز افتتاح حساب.
7. **گزارش تغییرات:** هر Command با کاربر، زمان، مقدار قبلی و جدید ثبت کند.
8. **فایل‌ها:** `FileRules.Validate(...)` با پسوند و سقف همان جدول ورودی‌ها.
9. **BulkUserImport/UploadExel** حذف شود؛ جایگزین: `POST Companies/{companyId}/Personnel/Import`.

## ۷. وضعیت

| بخش | وضعیت |
|---|---|
| Admin.Api | کامپایل، ۷۰ تست Application + ۳۷ تست Domain، Swagger با ۳۹ Endpoint |
| FacilityService.Api | کامپایل، Swagger با ۵۴ Endpoint و راهنمای Flowها؛ اجرای محلی با SQLite |
| Handlerهای Facility | **همهٔ ۵۴ Endpoint**؛ ۵۲ تست (Handlerها روی SQLite و SQL Server با دادهٔ نمونهٔ فرانت، یک جریان کامل HTTP، قواعد دامنه، هم‌خوانی اسکریپت SQL) ⚠ Entityها پیشنهادی‌اند |
| SQL | Identity: `Database/02..07` (روی دیتابیس واقعی اجرا نشده)؛ Facility: EF Migration (`InitialFacilityPanel`، `SeedNeginMisaghScheme`) + اسکریپت `facilityservice/Database/facility_panel_migrations.sql`؛ روی SQL Server 2022 اجرا و تست شده |

⚠ فرض‌هایی که باید با کد اصلی تطبیق داده شود: قالب `BaseMessageResponse` و `FacilityBaseMessageResponse`،
نام کوکی توکن، `FacilityBaseQuery` (اگر نیست، Queryها از `FacilityBaseCommand`)، تاریخ میلادی در API، کلید `InternalApi:Key` در هر دو سرویس.
