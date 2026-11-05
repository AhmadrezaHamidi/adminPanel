# سناریوهای تست و قواعد — Admin و Facility

شاخهٔ `v2`، ۱۴۰۵/۰۷/۲۵. هر ردیف: شناسهٔ قاعده/Story ← سناریو ← نتیجهٔ مورد انتظار ← تست خودکار ← وضعیت.

| بخش | تعداد | وضعیت |
|---|---|---|
| قواعد مجوز Identity (`IdentityService.AdminPanel.Tests`) | 35 | 35/35 اجرا شد ✓ (روی PanelBuildCheck) |
| Facility بک‌اند (`FacilityManagement.Tests`) | 52 سناریو | نوشته‌شده — روی سیستم شما اجرا شود |
| فرانت — Story هر نقش (Vitest) | 83 | 83/83 اجرا شد ✓ |
| فرانت — e2e در Chromium (Playwright) | 13 | 13/13 اجرا شد ✓ |
| قواعد بدون تست یا پیاده‌سازی | 10 | — |

اجرای تست‌های #C:
```powershell
cd identityservice; dotnet test test\IdentityService.AdminPanel.Tests
cd ..\facilitymanagement; dotnet test FacilityManagement.sln
```

## ۱. Identity — قواعد مجوز پنل
پروژه: `IdentityService.AdminPanel.Tests` — ۳۵ تست؛ بدون OmidBank با `tools/PanelBuildCheck/AdminPanel.Tests.Check` اجرا می‌شود.

### دامنه
| شناسه | سناریو | نتیجهٔ مورد انتظار | تست |
|---|---|---|---|
| R-S1 | دامنهٔ سراسری | ادمین/دیجیتال هر منبعی را پوشش می‌دهد | `ScopeAndPermissionTests.R_S1_global_covers_every_resource` |
| R-S2 | دامنهٔ شعبه | فقط منابع همان شعبه (شرکت‌های همان شعبه هم)؛ شعبهٔ دیگر و منبع بی‌دامنه نه | `ScopeAndPermissionTests.R_S2_branch_covers_only_resources_of_the_same_branch` |
| R-S3 | دامنهٔ شرکت | فقط همان شرکت، حتی شرکت دیگرِ همان شعبه نه | `ScopeAndPermissionTests.R_S3_company_covers_only_the_same_company_even_in_the_same_branch` |
| R-S4 | دامنهٔ نامعتبر | شعبه یا شرکت بدون شناسه رد می‌شود | `ScopeAndPermissionTests.R_S4_invalid_scopes_are_rejected` |

### مجوز مؤثر (کلیدهای RolePanelMenu نقش‌ها ± دسترسی جدای کاربر، در دامنهٔ کاربر)
| شناسه | سناریو | نتیجهٔ مورد انتظار | تست |
|---|---|---|---|
| R-P1 | نقش شعبه | فقط در شعبهٔ خود کاربر | `ScopeAndPermissionTests.R_P1_branch_role_applies_only_in_the_users_own_branch` |
| R-P2 | نقش شرکت | فقط شرکت خود کاربر (PanelUser.CompanyId) | `ScopeAndPermissionTests.R_P2_company_role_uses_the_users_company` |
| R-P3 | سلب جدای کاربر | کلیدی که نقش می‌دهد حذف می‌شود | `ScopeAndPermissionTests.R_P3_user_deny_removes_a_key_the_role_gives` |
| R-P4 | اعطای جدای کاربر | کلید اضافه می‌شود، فقط در دامنهٔ خود کاربر | `ScopeAndPermissionTests.R_P4_user_allow_adds_a_key_only_inside_the_users_scope` |
| R-P5 | غیرفعال‌ها و منوی بی‌کلید | کاربر، نقش یا ردیف PanelMenu غیرفعال و منوی فعلی پروژه (بدون کلید) مجوز نمی‌دهند | `ScopeAndPermissionTests.R_P5_inactive_user_role_menu_and_menus_without_key_give_nothing` |
| R-P6 | حروف کلید | بزرگی/کوچکی حروف مهم نیست | `ScopeAndPermissionTests.R_P6_keys_are_case_insensitive` |
| R-P7 | کاربر بی‌نقش | حتی با اعطای جدا هیچ مجوزی ندارد | `ScopeAndPermissionTests.R_P7_user_without_an_active_role_has_no_permissions_even_with_allows` |
| R-P8 | دادهٔ خراب | دو نوع دامنه روی یک کاربر ← هیچ مجوز (بسته) | `ScopeAndPermissionTests.R_P8_corrupt_data_with_two_scope_types_gives_nothing` |
| R-P9 | grant برای Facility | هر کلید با دامنهٔ کاربر فرستاده می‌شود | `ScopeAndPermissionTests.R_P9_grants_for_facility_carry_the_users_scope` |

### کاربر و دامنه
| شناسه | سناریو | نتیجهٔ مورد انتظار | تست |
|---|---|---|---|
| R-U1 | ساخت کاربر | نام کاربری کوچک و trim؛ ایمیل خالی = NULL | `UserAndRoleRuleTests.R_U1_user_name_is_normalized_and_blank_email_is_null` |
| R-U2 | یک نوع دامنه | همهٔ نقش‌های یک کاربر یک نوع دامنه دارند | `UserAndRoleRuleTests.R_U2_all_roles_of_a_user_must_have_the_same_scope_type` |
| R-U3 | شعبهٔ کاربر | نقش شعبه شعبهٔ کاربر را لازم دارد؛ شعبه پاک نمی‌شود؛ تغییر شعبه = تغییر دامنه | `UserAndRoleRuleTests.R_U3_branch_role_needs_the_users_branch_and_the_branch_cannot_be_cleared` |
| R-U4 | شرکت کاربر | نقش شرکت شرکت را ذخیره می‌کند؛ نقش سراسری پاکش می‌کند | `UserAndRoleRuleTests.R_U4_company_role_stores_the_company_and_a_global_role_clears_it` |
| R-U5 | ذخیرهٔ بی‌تغییر | گزارش می‌دهد چیزی عوض نشده (کش پاک نمی‌شود) | `UserAndRoleRuleTests.R_U5_replacing_roles_reports_whether_anything_changed` |
| R-U6 | نقش غیرفعال | قابل انتساب نیست | `UserAndRoleRuleTests.R_U6_inactive_role_cannot_be_assigned` |
| A1..A3 | انتساب از فرم | شعبهٔ دیگر، دو شرکت، دامنهٔ نادرست نقش و نقش‌های چنددامنه رد می‌شوند | `ApplicationRuleTests.A1..A3` |

### نقش و ماتریس
| شناسه | سناریو | نتیجهٔ مورد انتظار | تست |
|---|---|---|---|
| R-R1 | نقش سیستمی | غیرفعال نمی‌شود و دامنه‌اش عوض نمی‌شود | `UserAndRoleRuleTests.R_R1_system_roles_cannot_be_deactivated_or_change_scope` |
| R-R2 | نقش منتسب | تا وقتی به کسی داده شده دامنه‌اش عوض نمی‌شود | `UserAndRoleRuleTests.R_R2_scope_type_of_an_assigned_role_cannot_change` |
| R-R3 | ذخیرهٔ ماتریس | منوهای فعلی پروژه (بدون کلید) روی نقش دست‌نخورده می‌مانند | `UserAndRoleRuleTests.R_R3_saving_the_matrix_keeps_the_projects_current_menus_on_the_role` |
| R-R4 | ردیف‌های ماتریس | فقط ردیف فعال کاتالوگ؛ گزارش تغییر | `UserAndRoleRuleTests.R_R4_matrix_accepts_only_active_catalog_rows_and_reports_changes` |
| R-O1 | دسترسی جدای کاربر | اعطا/سلب/حذف و فقط روی ردیف کاتالوگ | `UserAndRoleRuleTests.R_O1_user_override_set_change_and_remove_report_changes` |
| M1 | منو | فقط تب‌هایی که کلیدشان را دارد؛ گروه بی‌کلید فقط با فرزند دیدنی | `ApplicationRuleTests.M1_menu_shows_only_visible_rows_whose_key_the_user_has` |

### ضد ارتقا، حفاظت، نشست و کش
| شناسه | سناریو | نتیجهٔ مورد انتظار | تست |
|---|---|---|---|
| R-G1 | اعطا توسط کاربر شعبه | فقط مجوزی که دارد و فقط در شعبهٔ خودش | `UserAndRoleRuleTests.R_G1_branch_user_can_grant_only_what_they_have_in_their_own_branch` |
| R-G2 | اعطا توسط ادمین | در هر دامنه | `UserAndRoleRuleTests.R_G2_global_admin_can_grant_in_any_scope` |
| R-G3 | کاربر قوی‌تر | کسی که مجوزی بیشتر از بازیگر دارد محافظت می‌شود | `UserAndRoleRuleTests.R_G3_target_stronger_than_the_actor_is_protected` |
| A4 | نقش با کلید بیشتر | بازیگر نقشی با کلیدی که ندارد نمی‌دهد | `ApplicationRuleTests.A4_actor_cannot_give_a_role_with_keys_they_do_not_have` |
| R-L1 | آخرین ادمین | فقط کاربر فعال با assign سراسری حساب می‌شود | `UserAndRoleRuleTests.R_L1_only_an_active_user_with_global_assign_counts_as_admin` |
| N1 | خروج اجباری | همهٔ نشست‌های کاربر بسته؛ نشست ثبت‌نشده رد؛ ورود تازه کار می‌کند | `ApplicationRuleTests.N1_revoke_all_closes_old_sessions_and_new_logins_work` |
| C1 | کش مجوز | تا Invalidate از کش؛ بعد از آن دوباره خوانده می‌شود | `ApplicationRuleTests.C1_permissions_are_cached_and_invalidate_reloads_them` |

## ۲. Facility — بک‌اند
پروژه: `FacilityManagement.Tests` — وضعیت: نوشته‌شده — روی سیستم شما اجرا شود

### اطلاعات پایه (ادمین)
| شناسه | سناریو | نتیجهٔ مورد انتظار | تست |
|---|---|---|---|
| US-A2 | ویرایش پارامترهای طرح | شناسهٔ طرح‌ها ثابت؛ مقدار نامعتبر رد | `DashboardAndBasicInfoTests.US_A2_basic_info_update_keeps_plan_ids_and_rejects_invalid_values` |
| A2-نرخ | نرخ قرض‌الحسنه | روی همهٔ طرح‌های قرض‌الحسنه اعمال می‌شود | `DashboardAndBasicInfoTests.Qard_hasan_rate_from_first_page_applies_to_every_qard_plan_like_the_prototype` |
| A2-دلیل | حذف دلیل | حذف نرم؛ از فهرست‌ها پنهان | `DashboardAndBasicInfoTests.Reasons_are_soft_deleted_and_hidden_from_dropdowns` |

### شرکت‌ها (شعبه/ادمین)
| شناسه | سناریو | نتیجهٔ مورد انتظار | تست |
|---|---|---|---|
| US-B1 | دامنهٔ شعبه | فقط شرکت‌های شعبهٔ خود؛ شعبهٔ دیگر ۴۰۴ | `CompanyStoryTests.US_B1_branch_user_sees_only_own_branch_and_gets_404_for_others` |
| US-B2 | ثبت شرکت | ثبت‌کننده و شعبهٔ کاربر؛ سقف تعداد طرح | `CompanyStoryTests.US_B2_company_gets_registrar_and_branch_of_creator_and_plan_cap_is_enforced` |
| B-نقش | نقش‌های شرکت | نه ثبت شرکت دارند نه تب شرکت‌ها | `CompanyStoryTests.Company_roles_cannot_create_or_see_company_tab` |
| US-B3 | جستجو | نام، شناسهٔ ملی، شمارهٔ تفاهم‌نامه | `CompanyStoryTests.US_B3_search_by_name_national_id_and_agreement` |
| US-B4 | میانگین موجودی | با تاریخچه و کنترل هم‌زمانی | `CompanyStoryTests.US_B4_balances_are_saved_with_history_and_concurrency_check` |
| US-B5 | مستندات میانگین | فرمت مجاز؛ فقط ادمین حذف می‌کند | `CompanyStoryTests.US_B5_documents_upload_format_and_only_admin_deletes` |
| US-B6 | لغو قرارداد | دلیل، توضیح و نامه الزامی؛ فقط در دامنه | `CompanyStoryTests.US_B6_cancel_contract_requires_reason_description_and_letter_and_is_scoped` |
| B-ویرایش | ویرایش شرکت | طرحِ دارای وام فعال حذف نمی‌شود؛ rowVersion | `CompanyStoryTests.Edit_company_keeps_plans_with_active_loans_and_checks_row_version` |
| B-حذف۱ | حذف شرکت | فقط ادمین؛ با وام تأییدشده ممنوع | `CompanyStoryTests.Delete_company_is_admin_only_and_blocked_by_approved_loans` |
| B-حذف۲ | حذف شرکت با وام در جریان | ممنوع (۴۰۰) | `CompanyStoryTests.Delete_company_is_blocked_while_it_has_loans_in_approval` |
| B-Lookup | فهرست انتخاب شرکت | اجتماع دامنه‌های همهٔ کلیدهای تب | `CompanyStoryTests.Lookup_unions_scopes_of_every_tab_key` |

### پرسنل (منابع انسانی/مدیر)
| شناسه | سناریو | نتیجهٔ مورد انتظار | تست |
|---|---|---|---|
| US-E1 | دامنهٔ شرکت | فقط پرسنل شرکت خود؛ تأییدنشده‌ها برای نقش‌های دیگر پنهان | `PersonnelStoryTests.US_E1_hr_sees_only_own_company_and_unapproved_people_are_hidden_from_other_roles` |
| US-E2a | معرفی دستی | اعتبارسنجی فیلدها و تکراری | `PersonnelStoryTests.US_E2_manual_introduction_validates_fields_and_duplicates` |
| US-E2b | بارگذاری CSV/XLSX | خطای هر ردیف گزارش می‌شود | `PersonnelStoryTests.US_E2_csv_and_xlsx_import_report_errors_per_row` |
| US-E2c | فایل XLS قدیمی | عدد متنی و تاریخ اکسل درست خوانده می‌شود | `PersonnelStoryTests.US_E2_legacy_xls_import_reads_text_numbers_and_excel_dates` |
| US-E3 | اصلاح ردشده | دوباره به صف؛ بعد از وام قفل | `PersonnelStoryTests.US_E3_rejected_person_is_fixed_and_resubmitted_and_locked_after_loan` |
| US-D1 | تأیید/رد گروهی مدیر | فقط در شرکت خود | `PersonnelStoryTests.US_D1_manager_approves_and_rejects_in_group_only_within_own_company` |
| E-حذف | حذف پرسنل | نامه الزامی؛ بازگردانی فعلاً خاموش (Q16) | `PersonnelStoryTests.Delete_requires_letter_and_admin_can_restore_it_from_change_log` |

### وام و تأییدها
| شناسه | سناریو | نتیجهٔ مورد انتظار | تست |
|---|---|---|---|
| US-E4 | اعتبار طرح | فرمول نمونهٔ پنل و بنر وضعیت | `LoanWorkflowTests.US_E4_credit_follows_prototype_formula_and_banner` |
| US-E5/D6 | پیش‌نمایش | هینت‌ها مثل نمونهٔ پنل | `LoanWorkflowTests.US_E5_and_D6_preview_hints_match_prototype` |
| US-D3 | ثبت درخواست | تاریخ مبنا ≤ یک ماه، پرسنل قابل انتخاب، بدون درخواست باز، ≤ اعتبار، روز مجاز انتقال | `LoanWorkflowTests.US_D3_create_requests_validates_people_credit_and_base_date` |
| Q12 | دید کاربر شعبه | درخواستِ منتظر مدیر شرکت را نمی‌بیند | `LoanWorkflowTests.Q12_branch_user_does_not_see_requests_still_waiting_for_the_company_manager` |
| US-B7/B8 | جریان کامل | مدیر ← اعتبارات شعبه ← مرحلهٔ پس از تأیید؛ رد بدون توضیح ممنوع؛ خارج از دامنه Skipped | `LoanWorkflowTests.Full_workflow_manager_then_branch_credit_then_post_stage` |
| B8-گروهی | رد گروهی | یک دلیل برای همه؛ اعتبار آزاد می‌شود | `LoanWorkflowTests.Group_reject_uses_one_reason_and_releases_credit` |
| US-A6 | تصمیم ادمین | توضیح و فایل الزامی؛ برای شعبه اختیاری | `LoanWorkflowTests.US_A6_admin_decision_in_credit_stage_requires_description_and_file` |
| F-R5.5 | ثبت توسط مدیر شرکت | مستقیم به صف اعتبارات | `LoanWorkflowTests.Requests_registered_by_the_company_manager_skip_the_manager_queue` |
| Q14 | مرحلهٔ دیجیتال | فقط وقتی در اطلاعات پایه روشن است | `LoanWorkflowTests.Digital_stage_is_used_only_when_enabled_in_basic_info` |
| US-D4/D5 | حذف عضو و لغو | قبل از تصمیم؛ لغو فقط قبل از اعتبارات | `LoanWorkflowTests.US_D4_and_D5_remove_member_before_decision_and_cancel_before_credit` |
| شمارنده | عدد روی تب‌ها | در دامنه؛ بدون مجوز null | `LoanWorkflowTests.Pending_counts_are_scoped_and_null_without_permission` |
| وضعیت | انتقال وضعیت‌ها | طبق مراحل | `CreditRulesTests.Loan_status_transitions_follow_stages` |
| بنر | واجد شرایط بودن | مهلت معرفی، روز انتقال، انقضا | `CreditRulesTests.Banner_checks_introduction_delay_transfer_day_and_expiry` |

### داشبورد و گزارش تغییرات
| شناسه | سناریو | نتیجهٔ مورد انتظار | تست |
|---|---|---|---|
| US-C3 | اعداد داشبورد | فقط دامنهٔ کاربر | `DashboardAndBasicInfoTests.Dashboard_numbers_are_limited_to_user_scope` |
| خروجی | رتبه‌بندی و CSV | شرکت‌های حذف‌شده و همهٔ خروجی‌ها | `DashboardAndBasicInfoTests.Removed_companies_ranking_and_csv_exports` |
| US-A4 | گزارش تغییرات | دامنه، CSV؛ بازگردانی خاموش | `DashboardAndBasicInfoTests.US_A4_change_log_scope_restore_of_balances_and_csv` |
| Internal | فهرست شرکت برای Identity | همهٔ شرکت‌های زنده | `DashboardAndBasicInfoTests.Internal_lookup_lists_every_live_company_for_identity` |

### مجوز در Facility
| شناسه | سناریو | نتیجهٔ مورد انتظار | تست |
|---|---|---|---|
| P-شعبه | کاربر شعبه | فقط شرکت‌های شعبهٔ خود | `PanelPermissionsTests.Branch_user_can_only_act_on_own_branch_companies` |
| P-شرکت | کاربر شرکت | فقط شرکت خود حتی در همان شعبه | `PanelPermissionsTests.Company_user_is_limited_to_own_company_even_in_same_branch` |
| P-Deny | Deny | Deny بر Allow؛ Deny سراسری کلید را حذف می‌کند | `PanelPermissionsTests.Deny_beats_allow_and_global_deny_removes_key` |
| P-ترکیب | دامنهٔ ترکیبی | شعبه + شرکت با هم | `PanelPermissionsTests.Branch_and_company_scopes_combine` |
| P-فیلتر | فیلتر فهرست | سراسری همه؛ Deny ردیف را حذف؛ بدون مجوز هیچ | `PanelPermissionsTests.No_grant_or_global_deny_sees_nothing` |
| P-SQL | کلیدها در SQL | هر کلید کد در اسکریپت 05 هست | `PanelPermissionsTests.Every_key_is_seeded_in_sql_05` |

### HTTP، فایل و دیتابیس
| شناسه | سناریو | نتیجهٔ مورد انتظار | تست |
|---|---|---|---|
| HTTP-1 | از HTTP تا دیتابیس | ۴۰۱ بدون توکن، ۴۰۳ بدون کلید، multipart، قاعده ← ۴۰۰ فارسی | `HttpPipelineTests.Company_to_loan_flow_over_http_with_permission_filter` |
| HTTP-2 | قالب خطا | ورودی نامعتبر ← ۴۰۰ فارسی با errors؛ Identity قطع ← ۵۰۳ | `HttpPipelineTests.Errors_have_one_persian_shape_and_identity_outage_is_503` |
| File | قواعد فایل | پسوند، حجم، الزامی | `FileRulesAndClientTests.Validates_extension_size_and_required` |
| Client | کلاینت Identity | نگاشت پاسخ و کش با توکن؛ ۴۰۱ ← null | `FileRulesAndClientTests.Maps_identity_response_and_caches_by_token` |
| Minio | ذخیرهٔ فایل | Minio یا دیسک محلی | `MinioStorageTests.Without_minio_endpoint_files_go_to_local_disk` |
| SQL | Migration | مدل EF با اسکریپت SQL یکی است | `SqlScriptTests.Model_has_no_changes_missing_from_migrations` |
| ER | سند ER | با مدل EF یکی؛ همهٔ ستون‌ها توضیح فارسی دارند | `FacilityErDocumentTests.Entity_document_matches_ef_model` |
| Seed | دادهٔ نمونه | همهٔ وضعیت‌های وام | `SampleDataTests.Showcase_seed_adds_every_loan_status` |

## ۳. فرانت — Story هر نقش (اجرا شد)
| فایل | گروه | سناریو | نتیجه |
|---|---|---|---|
| HttpPanelApi.test.ts | HttpPanelApi.unwrap | returns data of a successful response | ✓ |
| HttpPanelApi.test.ts | HttpPanelApi.unwrap | shows ASP.NET validation messages (ProblemDetails) instead of a generic error | ✓ |
| HttpPanelApi.test.ts | HttpPanelApi.unwrap | turns Identity status codes into Persian messages | ✓ |
| HttpPanelApi.test.ts | HttpPanelApi.unwrap | keeps the HTTP status of a failed rule (400) from Facility | ✓ |
| HttpPanelApi.test.ts | HttpPanelApi — نگاشت قرارداد Identity | SecurityAudit: createdAt / beforeJson / afterJson به نام‌های فرانت تبدیل می‌شوند | ✓ |
| HttpPanelApi.test.ts | HttpPanelApi — نگاشت قرارداد Identity | صف و تصمیم شعبهٔ دیجیتال به Endpointهای DigitalApprovals می‌روند | ✓ |
| format.test.ts | قالب‌بندی فارسی (معیار: عدد به حروف و تومان، جداکنندهٔ سه‌رقمی) | 0 ← صفر | ✓ |
| format.test.ts | قالب‌بندی فارسی (معیار: عدد به حروف و تومان، جداکنندهٔ سه‌رقمی) | 12 ← دوازده | ✓ |
| format.test.ts | قالب‌بندی فارسی (معیار: عدد به حروف و تومان، جداکنندهٔ سه‌رقمی) | 105 ← صد و پنج | ✓ |
| format.test.ts | قالب‌بندی فارسی (معیار: عدد به حروف و تومان، جداکنندهٔ سه‌رقمی) | 2500000 ← دو میلیون و پانصد هزار | ✓ |
| format.test.ts | قالب‌بندی فارسی (معیار: عدد به حروف و تومان، جداکنندهٔ سه‌رقمی) | 1000001 ← یک میلیون و یک | ✓ |
| format.test.ts | قالب‌بندی فارسی (معیار: عدد به حروف و تومان، جداکنندهٔ سه‌رقمی) | ریال به تومان به حروف و جداکنندهٔ فارسی | ✓ |
| format.test.ts | قالب‌بندی فارسی (معیار: عدد به حروف و تومان، جداکنندهٔ سه‌رقمی) | ورودی مبلغ با ارقام فارسی و جداکننده | ✓ |
| format.test.ts | قالب‌بندی فارسی (معیار: عدد به حروف و تومان، جداکنندهٔ سه‌رقمی) | تاریخ شمسی رفت و برگشت | ✓ |
| acceptance.test.tsx | معیار ۱ — هر نقش فقط تب‌های مجاز را می‌بیند؛ بقیه کاملاً مخفی‌اند | admin | ✓ |
| acceptance.test.tsx | معیار ۱ — هر نقش فقط تب‌های مجاز را می‌بیند؛ بقیه کاملاً مخفی‌اند | digital | ✓ |
| acceptance.test.tsx | معیار ۱ — هر نقش فقط تب‌های مجاز را می‌بیند؛ بقیه کاملاً مخفی‌اند | branch | ✓ |
| acceptance.test.tsx | معیار ۱ — هر نقش فقط تب‌های مجاز را می‌بیند؛ بقیه کاملاً مخفی‌اند | manager | ✓ |
| acceptance.test.tsx | معیار ۱ — هر نقش فقط تب‌های مجاز را می‌بیند؛ بقیه کاملاً مخفی‌اند | hr.alfa | ✓ |
| acceptance.test.tsx | معیار ۳ — شعبهٔ دیجیتال همه بخش‌ها جز اطلاعات پایه را با دادهٔ همه شرکت‌ها می‌بیند | سه شرکت از دو شعبه دیده می‌شود و تب اطلاعات پایه نیست | ✓ |
| acceptance.test.tsx | معیار ۴ — دستکاری URL دادهٔ دیگران را بارگذاری نمی‌کند | کاربر شعبه با رفتن به آدرس «اطلاعات پایه» داخل نشست پیام «دسترسی ندارید» می‌بیند | ✓ |
| acceptance.test.tsx | معیار ۴ — دستکاری URL دادهٔ دیگران را بارگذاری نمی‌کند | ورود از آدرسی که در منوی کاربر نیست، او را به اولین تب خودش می‌برد (نه «دسترسی ندارید») | ✓ |
| acceptance.test.tsx | معیار ۴ — دستکاری URL دادهٔ دیگران را بارگذاری نمی‌کند | ورود از آدرسی که در منوی کاربر هست، همان‌جا می‌ماند | ✓ |
| acceptance.test.tsx | معیار ۴ — دستکاری URL دادهٔ دیگران را بارگذاری نمی‌کند | منابع انسانی شرکت آلفا پرسنل شرکت گاما را با شناسه هم نمی‌گیرد (۴۰۴، نه ۴۰۳) | ✓ |
| acceptance.test.tsx | معیار ۶ — تغییر دسترسی ← کاربر خارج می‌شود و باید دوباره وارد شود | ادمین «تأیید اعتبارات» را از نقش کاربر شعبه برمی‌دارد ← درخواست بعدی کاربر شعبه به صفحهٔ ورود می‌رود و بعد از ورود تب نیست | ✓ |
| admin.stories.test.tsx | ادمین | US-A1: به همهٔ بخش‌ها و دادهٔ همهٔ شرکت‌ها دسترسی دارد | ✓ |
| admin.stories.test.tsx | ادمین | US-A2: پارامترهای اطلاعات پایه را ویرایش و ذخیره می‌کند و دلیل جدید اضافه می‌کند | ✓ |
| admin.stories.test.tsx | ادمین | US-A3: کاربر شعبه با نقش و دامنه تعریف می‌کند و با چک‌باکس دسترسی نقش را عوض می‌کند | ✓ |
| admin.stories.test.tsx | ادمین | US-A3: دسترسی به‌ازای هر کاربر (سلب یک مجوز) ← تب برای همان کاربر مخفی می‌شود | ✓ |
| admin.stories.test.tsx | ادمین | US-A4 / Q16: گزارش تغییرات با مقدار قبلی/جدید؛ بازگردانی فعلاً ساخته نمی‌شود (دکمه نیست و API رد می‌کند) | ✓ |
| admin.stories.test.tsx | ادمین | US-A5: شرکت ثبت می‌کند و قرارداد را با مدال (تاریخ، دلیل، فایل الزامی) لغو می‌کند | ✓ |
| admin.stories.test.tsx | ادمین | US-A6: درخواست‌ها را گروهی تأیید می‌کند؛ توضیحات و فایل برای ادمین الزامی است | ✓ |
| admin.stories.test.tsx | ادمین | ادمین تنها نقشی است که مستند میانگین را حذف می‌کند (معیار میانگین ۳) | ✓ |
| branch.stories.test.tsx | کاربر شعبه | US-B1: فقط شرکت‌های شعبهٔ خودش را می‌بیند | ✓ |
| branch.stories.test.tsx | کاربر شعبه | US-B2: شرکت جدید ثبت می‌کند؛ ثبت‌کننده و شعبه خودش است | ✓ |
| branch.stories.test.tsx | کاربر شعبه | US-B2: سقف تعداد طرح از اطلاعات پایه رعایت می‌شود | ✓ |
| branch.stories.test.tsx | کاربر شعبه | US-B3: بر اساس شناسهٔ ملی یا شمارهٔ تفاهم‌نامه جستجو می‌کند | ✓ |
| branch.stories.test.tsx | کاربر شعبه | US-B4 و US-B5: میانگین دستی با تأیید، هینت «مستندی پیوست نشده» و الصاق مستند | ✓ |
| branch.stories.test.tsx | کاربر شعبه | US-B5: فرمت غیرمجاز مستند رد می‌شود | ✓ |
| branch.stories.test.tsx | کاربر شعبه | US-B6: جزئیات قرارداد و ثبت‌کننده را می‌بیند و قرارداد شعبهٔ خودش را لغو می‌کند | ✓ |
| branch.stories.test.tsx | کاربر شعبه | US-B7: در «تأیید اعتبارات» فقط درخواست‌های شعبهٔ خودش را می‌بیند | ✓ |
| branch.stories.test.tsx | کاربر شعبه | US-B8: رد گروهی بدون دلیل و توضیح ممکن نیست؛ با دلیل برای همه ثبت می‌شود | ✓ |
| branch.stories.test.tsx | کاربر شعبه | US-B8: بعد از تأیید، مرحلهٔ پس از تأیید را تعیین می‌کند (عدم اعطای غیرحضوری با علت) | ✓ |
| branch.stories.test.tsx | کاربر شعبه | US-B9: داشبورد و گزارش تغییرات فقط دادهٔ شعبهٔ خودش | ✓ |
| digital.stories.test.tsx | شعبهٔ دیجیتال | US-C1: همهٔ شرکت‌ها و شعب را می‌بیند ولی دکمهٔ عملیاتی ندارد | ✓ |
| digital.stories.test.tsx | شعبهٔ دیجیتال | US-C2: اگر ادمین دسترسی تأیید را به کاربر بدهد، دکمهٔ تأیید ظاهر می‌شود | ✓ |
| digital.stories.test.tsx | شعبهٔ دیجیتال | US-C3: داشبورد کامل با خروجی، گزارش تغییرات بدون بازگردانی | ✓ |
| digital.stories.test.tsx | شعبهٔ دیجیتال | US-C4: ماتریس دسترسی و فهرست کاربران را فقط می‌بیند | ✓ |
| hr.stories.test.tsx | منابع انسانی شرکت | US-E1: فقط پرسنل شرکت خودش را می‌بیند؛ انتخاب شرکت قفل است | ✓ |
| hr.stories.test.tsx | منابع انسانی شرکت | US-E2: پرسنل را دستی معرفی می‌کند ← «در انتظار تأیید مدیر شرکت» | ✓ |
| hr.stories.test.tsx | منابع انسانی شرکت | US-E2: بارگذاری گروهی با فایل نمونه؛ ردیف نامعتبر گزارش می‌شود | ✓ |
| hr.stories.test.tsx | منابع انسانی شرکت | US-E3: علت رد را می‌بیند و فرد ردشده را اصلاح و دوباره ارسال می‌کند | ✓ |
| hr.stories.test.tsx | منابع انسانی شرکت | US-E3: فرد استفاده‌شده در وام قابل ویرایش و حذف نیست | ✓ |
| hr.stories.test.tsx | منابع انسانی شرکت | US-E4: بنر وضعیت و اعتبار هر طرح را قبل از ثبت می‌بیند | ✓ |
| hr.stories.test.tsx | منابع انسانی شرکت | US-E4: روزی غیر از روز افتتاح حساب ← بنر هشدار و ثبت بسته است | ✓ |
| hr.stories.test.tsx | منابع انسانی شرکت | US-E5: هینت زنده — مبلغ به حروف، مجاز/غیرمجاز بودن مجموع و تعداد انتخاب‌شده | ✓ |
| hr.stories.test.tsx | منابع انسانی شرکت | US-E2 (ثبت اولیه): منابع انسانی درخواست ثبت می‌کند ولی لغو و تأیید ندارد | ✓ |
| manager.stories.test.tsx | مدیر شرکت | US-D1: افراد معرفی‌شده را گروهی تأیید می‌کند | ✓ |
| manager.stories.test.tsx | مدیر شرکت | US-D1: رد فرد با دلیل؛ منابع انسانی علت را می‌بیند | ✓ |
| manager.stories.test.tsx | مدیر شرکت | US-D2 و US-D3: بنر و اعتبار را می‌بیند و برای دو نفر با مبلغ متفاوت درخواست ثبت می‌کند | ✓ |
| manager.stories.test.tsx | مدیر شرکت | US-D4: فرد را قبل از تصمیم از درخواست حذف می‌کند | ✓ |
| manager.stories.test.tsx | مدیر شرکت | US-D5: درخواست را قبل از تأیید اعتبارات با دلیل لغو می‌کند؛ بعد از تأیید دکمه نیست | ✓ |
| manager.stories.test.tsx | مدیر شرکت | US-D6: هینت «حداکثر تا N نفر با این مبلغ قابل پوشش است» | ✓ |
| manager.stories.test.tsx | مدیر شرکت | US-D7: داشبورد و گزارش تغییرات فقط شرکت خودش | ✓ |
| manager.stories.test.tsx | مدیر شرکت | تب «تأیید مدیر شرکت»: تأیید ← درخواست به صف «تأیید اعتبارات» کاربر شعبه می‌رود | ✓ |
| remaining.stories.test.tsx | Q14/Q9 — مرحلهٔ تأیید شعبهٔ دیجیتال | ادمین مرحله را در اطلاعات پایه روشن می‌کند؛ تأیید اعتبارات به صف دیجیتال می‌رود و شعبهٔ دیجیتال تصمیم می‌گیرد | ✓ |
| remaining.stories.test.tsx | Q14/Q9 — مرحلهٔ تأیید شعبهٔ دیجیتال | کاربر شعبه صف دیجیتال را نمی‌بیند و دیجیتال با مرحلهٔ خاموش صف خالی دارد | ✓ |
| remaining.stories.test.tsx | Q14/Q9 — مرحلهٔ تأیید شعبهٔ دیجیتال | تصمیم ادمین در صف دیجیتال هم توضیح و فایل لازم دارد (US-A6) | ✓ |
| remaining.stories.test.tsx | گزارش تغییرات — دستهٔ کاربران از لاگ امنیتی Identity | ادمین «مربوط به کاربران» را از لاگ امنیتی می‌بیند (ورود موفق، تعریف نقش) | ✓ |
| remaining.stories.test.tsx | گزارش تغییرات — دستهٔ کاربران از لاگ امنیتی Identity | کاربر شعبه دستهٔ کاربران را ندارد | ✓ |
| remaining.stories.test.tsx | گزارش تغییرات — دستهٔ کاربران از لاگ امنیتی Identity | بیش از یک صفحه ← صفحه‌بندی | ✓ |
| remaining.stories.test.tsx | شرکت‌ها — ویرایش، حذف و دانلود | کاربر شعبه شرکت را ویرایش می‌کند؛ شناسهٔ ملی قفل است و دکمهٔ حذف ندارد | ✓ |
| remaining.stories.test.tsx | شرکت‌ها — ویرایش، حذف و دانلود | ادمین شرکت بدون وام را با دلیل حذف می‌کند؛ شرکتِ دارای وام در جریان حذف نمی‌شود | ✓ |
| remaining.stories.test.tsx | شرکت‌ها — ویرایش، حذف و دانلود | فایل تفاهم‌نامه و مستند میانگین دانلود می‌شوند | ✓ |
| remaining.stories.test.tsx | تخصیص وام — افزودن فرد به درخواست (US-D4) | مدیر شرکت به درخواستِ در انتظار، فرد دیگری با همان مبلغ اضافه می‌کند | ✓ |
| remaining.stories.test.tsx | مدیریت کاربران — نقش جدید، استثنای دامنه‌دار، رمز و نشست | US-A3: ادمین نقش جدید با دامنهٔ شعبه تعریف می‌کند و در ماتریس ظاهر می‌شود | ✓ |
| remaining.stories.test.tsx | مدیریت کاربران — نقش جدید، استثنای دامنه‌دار، رمز و نشست | US-A3: استثنای «اعطا» با دامنهٔ شرکت فقط همان شرکت را باز می‌کند | ✓ |
| remaining.stories.test.tsx | مدیریت کاربران — نقش جدید، استثنای دامنه‌دار، رمز و نشست | A10: بازنشانی رمز و خروج اجباری، نشست کاربر را می‌بندند | ✓ |
| remaining.stories.test.tsx | مدیریت کاربران — نقش جدید، استثنای دامنه‌دار، رمز و نشست | A10: هر کاربر رمز خودش را از نوار بالا عوض می‌کند | ✓ |
| remaining.stories.test.tsx | اطلاعات پایه و شمارنده‌ها | دلایل رد پرسنل در اطلاعات پایه مدیریت می‌شود | ✓ |
| remaining.stories.test.tsx | اطلاعات پایه و شمارنده‌ها | مدیر شرکت تعداد پرسنل در انتظار تأیید را روی تب می‌بیند | ✓ |
| workflow.test.tsx | جریان کامل وام | منابع انسانی ← مدیر شرکت ← کاربر شعبه ← تأیید و ثبت در گزارش | ✓ |
| workflow.test.tsx | جریان کامل وام | مجموع بیش از اعتبار طرح و تاریخ مبنای خارج از یک ماه گذشته رد می‌شود (قواعد ۹ و ۱۰) | ✓ |

## ۴. فرانت — e2e در مرورگر واقعی (اجرا شد)
| فایل | نقش | سناریو | نتیجه |
|---|---|---|---|
| panel.spec.ts | admin: 9 تب | ورود و تعداد تب‌ها | ✓ |
| panel.spec.ts | digital: 8 تب | ورود و تعداد تب‌ها | ✓ |
| panel.spec.ts | branch: 5 تب | ورود و تعداد تب‌ها | ✓ |
| panel.spec.ts | manager: 5 تب | ورود و تعداد تب‌ها | ✓ |
| panel.spec.ts | hr.alfa: 2 تب | ورود و تعداد تب‌ها | ✓ |
| panel.spec.ts | جریان وام | منابع انسانی ثبت می‌کند ← مدیر شرکت تأیید می‌کند | ✓ |
| tabs.spec.ts | admin | همهٔ تب‌ها بدون خطا باز می‌شوند | ✓ |
| tabs.spec.ts | digital | همهٔ تب‌ها بدون خطا باز می‌شوند | ✓ |
| tabs.spec.ts | branch | همهٔ تب‌ها بدون خطا باز می‌شوند | ✓ |
| tabs.spec.ts | branch2 | همهٔ تب‌ها بدون خطا باز می‌شوند | ✓ |
| tabs.spec.ts | manager | همهٔ تب‌ها بدون خطا باز می‌شوند | ✓ |
| tabs.spec.ts | hr.alfa | همهٔ تب‌ها بدون خطا باز می‌شوند | ✓ |
| tabs.spec.ts | manager3 | همهٔ تب‌ها بدون خطا باز می‌شوند | ✓ |

## ۵. قواعد بدون تست یا پیاده‌سازی
| شناسه | قاعده | نیاز | وضعیت |
|---|---|---|---|
| Q4 | گزارش تغییرات برای کاربر شعبه | لاگ پرسنل نباید دیده شود | پیاده نشده |
| F-R5.10 | ثبت تکراری با یک درخواست | Idempotency-Key | پیاده نشده |
| F-R7.3 | تنظیم دیجیتال ثابت برای هر درخواست | تنظیم هنگام ثبت ذخیره شود | پیاده نشده |
| F-C3.2 | تاریخچهٔ نسخهٔ میانگین | مقدار قبلی نگه داشته شود | پیاده نشده |
| F-0.3 | بررسی محتوای فایل | نه فقط پسوند | پیاده نشده |
| A4.1/A4.11 | کپچای اتمیک و لاگ کپچای اشتباه | — | پیاده نشده |
| A3.4 | Deny در Me | دکمه برای Deny مخفی شود | پیاده نشده |
| Login | قفل بعد از ۵ تلاش، کپچای یک‌بارمصرف (Handler) | به Redis و OmidBank وابسته است | بدون تست خودکار؛ با 08_test_users دستی تست شود |
| Internal | Resolve با X-Api-Key | کلید اشتباه ← ۴۰۱ | بدون تست خودکار |
| SQL | اسکریپت‌های 01 تا 08 | روی SQL Server | اجرا نشده |
