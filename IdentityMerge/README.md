# ادغام در پروژهٔ واقعی identityservice

`identityservice-business.patch` همهٔ تغییرات بیزینس پنل را روی ساختار واقعی پروژه (لایه‌های Api / Domain / Application / Contracts / Infrastructure / IoC / Admin.Api) می‌برد.
شامل ۹۵ فایل (۸۴ جدید + ادغام ۷ فایل مشترک + تطبیق‌ها). فایل‌های محرمانهٔ آرشیو (`appsettings*.json`، `pemFile/*.pem`) **عمداً** در پچ نیست.

```bash
cd identityservice            # ریشهٔ ریپوی واقعی (کنار IdentityService.sln)
git checkout -b feature/admin-panel-authorization
patch -p1 --dry-run < /path/to/identityservice-business.patch   # باید بدون reject تمام شود
patch -p1 < /path/to/identityservice-business.patch
```

سپس به ترتیب:
1. `identityservice/Database/01b_drop_legacy_indexes.sql` (این ریپو) (ایندکس‌های یکتای قدیمی که با طراحی جدید تناقض دارند) ← `02` ← `03` ← `04` ← `05` ← `06`
2. Build. ⚠ این پچ بدون `OmidBank.Common` (نوگت خصوصی) ساخته/تست نشده؛ فقط با خواندن کد واقعی تطبیق داده شده است.

## تطبیق با کد واقعی (نسبت به نسخهٔ stub)
| مورد | تغییر |
|---|---|
| `ApplicationDBContext` | namespace واقعی `IdentityService.Infrastructure.Contexts`؛ Repositoryها با `Set<T>()` کار می‌کنند (DbSet جدید لازم نیست)، Configurationهای جدید با `ApplyConfigurationsFromAssembly` برداشته می‌شوند |
| Configurationهای واقعی | ایندکس‌های `UK_PanelUser_Email`، `UX_PanelUserRole_PanelUserId_RoleOd`، `UX_Role_Title` حذف شد (نقش در چند دامنه، Email اختیاری، یکتایی `(Kind,Title)`) |
| `LoginHandler` | `IUserRepository.CheckPanelUserAsync` واقعی (SP `GetPanelUserByUserName` + `Cryptography.Verify`)؛ رمز اشتباه = null |
| `ActiveTokenModel` | متد `CreateToken(...)` اضافه شد؛ ورود پنل اکنون در Mongo ثبت می‌شود (قبلاً نمی‌شد) |
| `LogoutHandler` | علاوه بر غیرفعال‌کردن توکن، نشست نسخه‌دار را «باطل» علامت می‌زند (حذف‌کردن آن توکن را دوباره مجاز می‌کرد)؛ `LogoutQuery()` بدون پارامتر مثل کد واقعی |
| `AuthenticationApi` | جایگزین `Controllers/V2/Membership/AuthenticationApi.cs`؛ `MainMenu` اکنون GET و با `GetPanelMenuQuery` (مبتنی بر مجوز)، `Logout` اکنون POST |
| `Program.cs` | فقط دو خط: `AddAdminPanelUserManagement(...)` و `HideIgnoredParametersFilter` (Swagger موجود پروژه دست‌نخورده) |

## باقی‌مانده / نیاز به تصمیم شما
- `MainMenuQuery`/`MainMenuHandler` قدیمی (بر پایهٔ `RolePanelMenu`) باقی است ولی از Controller صدا زده نمی‌شود؛ پس از تأیید حذف شود.
- SP `GetPanelUserByUserName` همچنان RoleMenu برمی‌گرداند (برای Claimهای توکن)؛ منوی واقعی از مجوزها ساخته می‌شود.
- `IBranchDirectory` هنوز `NotConfiguredBranchDirectory` است (D6).
