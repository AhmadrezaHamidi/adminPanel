#!/usr/bin/env dotnet
// Generates the user-facing message resources and the domain exceptions from the catalogs below.
//
//   dotnet run scripts/GenerateMessages.cs        (from the repository root)
//
// To add a message, add an entry to a catalog and run the script. Never edit the generated files by hand:
//   * src/Core/OmidBank.BackOffice.Identity.Core.Domain/Resources/Message.resx (+ Message.Designer.cs)
//   * src/Core/OmidBank.BackOffice.Identity.Core.Domain/{Feature}/Exceptions/{Name}.cs, one sealed BusinessException per error
//   * src/Resource/OmidBank.BackOffice.Identity.Resource.Globals/Errors/BackOfficeIdentityErrorMessages.resx (+ .Designer.cs)
//
// Domain entry: Error(Name, Feature, Kind, Text, Parameters). Name ends with "Exception" and is both the resource
// key and the class name. Kind Invalid = bad input (HTTP 400 RequestInvalid), Rejected = broken business rule.
// Parameters (e.g. "int waitSeconds") fill {0}, {1}... in Text. Label(Name, Text) is a resource with no exception.

using System.Security;
using System.Text;

var root = FindRepositoryRoot();

var domain = new Catalog(
    ResxPath: "src/Core/OmidBank.BackOffice.Identity.Core.Domain/Resources/Message.resx",
    Namespace: "OmidBank.BackOffice.Identity.Core.Domain.Resources",
    ClassName: "Message",
    Visibility: "internal",
    Entries:
    [
        // Common value objects
        Error("MsisdnInvalidException", "Common", Kind.Invalid, "شماره موبایل معتبر نیست."),
        Error("NationalCodeInvalidException", "Common", Kind.Invalid, "کد ملی باید ۱۰ رقم و معتبر باشد."),
        Error("EmailInvalidException", "Common", Kind.Invalid, "ایمیل معتبر نیست."),
        Error("DeviceFingerprintInvalidException", "Common", Kind.Invalid, "اطلاعات دستگاه نامعتبر است."),
        Error("TextMarkupNotAllowedException", "Common", Kind.Invalid, "نام و کد نباید نویسه‌های < یا > داشته باشند."),

        // Panel users (کاربران پنل)
        Error("UserNameInvalidException", "PanelUsers", Kind.Invalid, "نام کاربری باید ۳ تا ۵۰ نویسه و فقط حرف انگلیسی، رقم، نقطه، خط تیره یا زیرخط باشد."),
        Error("UserNameReservedException", "PanelUsers", Kind.Invalid, "این نام کاربری پیش‌فرض و قابل حدس است؛ نام دیگری انتخاب کنید."),
        Error("UserCodeInvalidException", "PanelUsers", Kind.Invalid, "کد کاربر باید ۳ تا ۲۰ نویسه و فقط حرف انگلیسی و رقم باشد."),
        Error("FullNameTooLongException", "PanelUsers", Kind.Invalid, "نام و نام خانوادگی طولانی است."),
        Error("BranchCodeTooLongException", "PanelUsers", Kind.Invalid, "کد شعبه طولانی است."),
        Error("BranchNameTooLongException", "PanelUsers", Kind.Invalid, "نام شعبه طولانی است."),
        Error("CompanyIdTooLongException", "PanelUsers", Kind.Invalid, "شناسهٔ شرکت طولانی است."),
        Error("PasswordWeakException", "PanelUsers", Kind.Invalid, "رمز عبور حداقل ۸ نویسه و شامل حرف و رقم باشد."),
        Error("PasswordCurrentWrongException", "PanelUsers", Kind.Rejected, "رمز عبور فعلی اشتباه است."),
        Error("PasswordReusedException", "PanelUsers", Kind.Rejected, "رمز جدید باید با رمز فعلی فرق داشته باشد."),
        Error("PasswordContainsUserNameException", "PanelUsers", Kind.Invalid, "رمز عبور نباید نام کاربری را در خود داشته باشد."),
        Error("PasswordChangeNotRequiredException", "PanelUsers", Kind.Rejected, "تغییر رمز برای این کاربر لازم نیست."),
        Error("PanelUserInactiveException", "PanelUsers", Kind.Rejected, "کاربر غیرفعال است."),
        Error("PanelUserRolesRequiredException", "PanelUsers", Kind.Invalid, "نقش کاربر را انتخاب کنید."),
        Error("RoleKindMismatchException", "PanelUsers", Kind.Invalid, "نوع نقش یا گروه انتخاب‌شده درست نیست."),
        Error("RoleInactiveException", "PanelUsers", Kind.Rejected, "نقش انتخاب‌شده غیرفعال است."),
        Error("RoleScopesMixedException", "PanelUsers", Kind.Rejected, "نقش‌های شعبه و شرکت را نمی‌توان با هم به یک کاربر داد."),
        Error("BranchRequiredForRoleException", "PanelUsers", Kind.Invalid, "برای نقش شعبه، کد شعبه لازم است."),
        Error("CompanyRequiredForRoleException", "PanelUsers", Kind.Invalid, "برای نقش شرکت، شرکت را انتخاب کنید."),
        Error("AccessScopeInconsistentException", "PanelUsers", Kind.Rejected, "دامنهٔ دسترسی کاربر ناسازگار است؛ با مدیر سیستم تماس بگیرید."),

        // Roles and groups (مجوزها و گروه‌ها)
        Error("RoleTitleRequiredException", "Roles", Kind.Invalid, "نام نقش الزامی است."),
        Error("RoleTitleTooLongException", "Roles", Kind.Invalid, "نام نقش طولانی است."),
        Error("RoleDescriptionTooLongException", "Roles", Kind.Invalid, "توضیحات نقش طولانی است."),
        Error("RoleScopeInvalidException", "Roles", Kind.Invalid, "دامنهٔ نقش نامعتبر است."),
        Error("RoleKindInvalidException", "Roles", Kind.Invalid, "نوع نقش نامعتبر است."),

        // Permissions (دسترسی‌ها)
        Error("PermissionTitleRequiredException", "Permissions", Kind.Invalid, "نام دسترسی الزامی است."),
        Error("PermissionTitleTooLongException", "Permissions", Kind.Invalid, "نام دسترسی طولانی است."),
        Error("PermissionKeyInvalidException", "Permissions", Kind.Invalid, "کلید دسترسی فقط حرف انگلیسی، رقم و . _ : - و حداکثر ۱۰۰ نویسه است."),
        Error("PermissionFieldTooLongException", "Permissions", Kind.Invalid, "یکی از فیلدهای دسترسی طولانی است."),
        Error("PermissionDescriptionTooLongException", "Permissions", Kind.Invalid, "توضیحات دسترسی طولانی است."),
        Error("PermissionParentSelfException", "Permissions", Kind.Invalid, "دسترسی نمی‌تواند والد خودش باشد."),
        Error("PermissionParentCycleException", "Permissions", Kind.Invalid, "والد انتخاب‌شده زیرمجموعهٔ همین دسترسی است؛ درخت دسترسی‌ها نباید حلقه داشته باشد."),

        // Panel sessions (نشست‌ها)
        Error("TokenRequiredException", "PanelSessions", Kind.Invalid, "توکن الزامی است."),
        Error("PanelSessionExpiredException", "PanelSessions", Kind.Rejected, "نشست منقضی شده؛ دوباره وارد شوید."),
        Error("PanelSessionRevokedException", "PanelSessions", Kind.Rejected, "نشست باطل شده؛ دوباره وارد شوید."),
        Error("PanelSessionDeviceMismatchException", "PanelSessions", Kind.Rejected, "این نشست متعلق به دستگاه دیگری است؛ دوباره وارد شوید."),

        // Login challenges (مرحلهٔ دوم ورود با کد پیامکی)
        Error("LoginChallengeExpiredException", "LoginChallenges", Kind.Rejected, "زمان ورود تمام شده؛ دوباره وارد شوید."),
        Error("LoginOtpRequiredException", "LoginChallenges", Kind.Rejected, "ابتدا کد پیامکی را وارد کنید؛ بعد رمز عبور را تغییر دهید."),
        Error("OtpResendTooSoonException", "LoginChallenges", Kind.Rejected, "کد قبلی تازه ارسال شده؛ {0} ثانیهٔ دیگر دوباره امتحان کنید.", "int waitSeconds"),
        Error("OtpSendLimitException", "LoginChallenges", Kind.Rejected, "تعداد ارسال کد زیاد بود؛ دوباره وارد شوید."),
        Error("OtpNotSentException", "LoginChallenges", Kind.Rejected, "کد تأیید هنوز ارسال نشده است."),
        Error("OtpCodeFormatException", "LoginChallenges", Kind.Invalid, "کد تأیید باید ۴ تا ۸ رقم باشد."),

        // Login throttles (تأخیر پلکانی بعد از رمز اشتباه)
        Error("LoginThrottledException", "LoginThrottles", Kind.Rejected, "تلاش ناموفق زیاد بود؛ {0} ثانیهٔ دیگر دوباره امتحان کنید.", "int waitSeconds"),

        // OTP throttles (سقف کد پیامکی برای هر کاربر)
        Error("OtpUserLockedException", "OtpThrottles", Kind.Rejected, "کد تأیید اشتباه زیاد وارد شد؛ ورود این کاربر تا {0} دقیقهٔ دیگر قفل است.", "int waitMinutes"),
        Error("OtpDailySmsLimitException", "OtpThrottles", Kind.Rejected, "سقف پیامک کد ورود امروز برای این کاربر پر شده است؛ فردا دوباره تلاش کنید."),

        // Domain template (عمومی): state machine, validity period, user lifecycle, SoD, maker-checker
        Error("StateTransitionInvalidException", "Common", Kind.Rejected, "تغییر وضعیت از {0} به {1} مجاز نیست.", "string from, string to"),
        Error("ValidityPeriodInvalidException", "Common", Kind.Invalid, "پایان بازهٔ اعتبار باید بعد از شروع آن باشد."),
        Error("PanelUserLockedException", "PanelUsers", Kind.Rejected, "حساب کاربری به دلایل امنیتی قفل شده است؛ با مدیر سیستم تماس بگیرید."),
        Error("PanelUserSuspendedException", "PanelUsers", Kind.Rejected, "حساب کاربری موقتاً تعلیق شده است."),
        Error("SegregationOfDutiesViolatedException", "PanelUsers", Kind.Rejected, "این نقش‌ها با هم ناسازگارند و نمی‌توانند به یک نفر داده شوند (تفکیک وظایف)."),
        Error("ApplicationNameInvalidException", "Applications", Kind.Invalid, "نام Application الزامی است: حداکثر ۵۰ نویسه از حروف کوچک انگلیسی، رقم، نقطه، خط تیره یا زیرخط."),
        Error("ApplicationTitleInvalidException", "Applications", Kind.Invalid, "عنوان Application الزامی است و حداکثر ۱۰۰ نویسه دارد."),
        Error("ApplicationInactiveException", "Applications", Kind.Rejected, "این Application غیرفعال است و کاربر جدید نمی‌گیرد."),
        Error("BranchCodeRequiredException", "Branches", Kind.Invalid, "کد شعبه الزامی است."),
        Error("BranchTitleInvalidException", "Branches", Kind.Invalid, "نام شعبه الزامی است و حداکثر ۱۰۰ نویسه دارد."),
        Error("BranchInactiveException", "Branches", Kind.Rejected, "این شعبه غیرفعال است و کاربر جدید نمی‌گیرد."),
        Error("AccessReviewTitleInvalidException", "AccessReviews", Kind.Invalid, "عنوان بازبینی دسترسی الزامی است و حداکثر ۲۰۰ نویسه دارد."),
        Error("AccessReviewEmptyException", "AccessReviews", Kind.Invalid, "بازبینی دسترسی بدون عضویت نقش قابل شروع نیست."),
        Error("AccessReviewClosedException", "AccessReviews", Kind.Rejected, "این بازبینی دسترسی بسته شده است."),
        Error("AccessReviewItemNotFoundException", "AccessReviews", Kind.Rejected, "این عضویت نقش در بازبینی وجود ندارد."),
        Error("AccessReviewSelfDecisionException", "AccessReviews", Kind.Rejected, "بازبین نمی‌تواند درباره دسترسی خودش تصمیم بگیرد."),

        // Access authority (QA F-01..F-04): nobody grants or manages more access than they hold
        Error("AccessGrantBeyondOwnException", "PanelUsers", Kind.Rejected, "نمی‌توانید نقشی بدهید که دسترسی‌هایی بیش از دسترسی‌های خودتان دارد."),
        Error("PanelUserOutranksActorException", "PanelUsers", Kind.Rejected, "این کاربر دسترسی‌هایی دارد که شما ندارید؛ فقط کاربری با همین دسترسی‌ها می‌تواند حساب او را تغییر دهد."),
        Error("PanelUserSelfChangeException", "PanelUsers", Kind.Rejected, "این تغییر را نمی‌توانید روی حساب خودتان انجام دهید."),
    ]);

var application = new Catalog(
    ResxPath: "src/Resource/OmidBank.BackOffice.Identity.Resource.Globals/Errors/BackOfficeIdentityErrorMessages.resx",
    Namespace: "OmidBank.BackOffice.Identity.Resource.Globals.Errors",
    ClassName: "BackOfficeIdentityErrorMessages",
    Visibility: "public",
    Entries:
    [
        Label("RequestInvalid", "درخواست معتبر نیست"),
        Label("Unauthorized", "عدم دسترسی"),
        Label("ConcurrencyConflict", "اطلاعات هم‌زمان توسط درخواست دیگری تغییر کرد؛ دوباره تلاش کنید"),
        Label("RouteNotFound", "آدرس درخواستی وجود ندارد"),
        Label("MethodNotAllowed", "این متد برای این آدرس مجاز نیست"),
        Label("TooManyRequests", "تعداد درخواست‌ها زیاد است؛ کمی بعد دوباره تلاش کنید"),
        Label("InternalError", "خطای پیش‌بینی‌نشده رخ داد؛ دوباره تلاش کنید"),
        Label("PanelUserNotFound", "کاربر مورد نظر پیدا نشد"),
        Label("PanelUserUserNameDuplicated", "نام کاربری تکراری است"),
        Label("PanelUserMobileDuplicated", "این شماره موبایل برای کاربر دیگری ثبت شده است"),
        Label("PanelUserNationalCodeDuplicated", "این کد ملی برای کاربر دیگری ثبت شده است"),
        Label("ShahkarMismatch", "کد ملی و شماره موبایل با هم تطبیق ندارند (شاهکار)"),
        Label("ShahkarUnavailable", "استعلام شاهکار انجام نشد؛ دوباره تلاش کنید"),
        Label("RoleNotFound", "نقش یا گروه مورد نظر پیدا نشد"),
        Label("RoleTitleDuplicated", "نام نقش تکراری است، قبلا با این نام نقشی ایجاد شده است."),
        Label("GroupTitleDuplicated", "نام گروه تکراری است، قبلا با این نام گروهی ایجاد شده است."),
        Label("PermissionNotFound", "دسترسی مورد نظر پیدا نشد"),
        Label("PermissionTitleDuplicated", "نام تکراری است، قبلاً با این نام ایجاد شده است."),
        Label("PermissionKeyDuplicated", "کلید دسترسی تکراری است"),
        Label("LoginFailed", "نام کاربری یا رمز عبور اشتباه است"),
        Label("CaptchaInvalid", "کد امنیتی اشتباه است"),
        Label("LoginMobileMissing", "برای این کاربر شماره موبایل ثبت نشده است؛ با مدیر سیستم تماس بگیرید."),
        Label("OtpWrong", "کد تأیید اشتباه یا منقضی است."),
        Label("OtpLocked", "کد اشتباه زیاد وارد شد؛ دوباره وارد شوید."),
        Label("OtpSendFailed", "ارسال پیامک ناموفق بود؛ دوباره تلاش کنید."),
        Label("SessionInvalid", "نشست معتبر نیست؛ دوباره وارد شوید."),
        Label("AccessReviewNotFound", "بازبینی دسترسی پیدا نشد"),
        Label("ApplicationNotFound", "Application مورد نظر پیدا نشد"),
        Label("ApplicationNameDuplicated", "این نام Application قبلاً ثبت شده است"),
        Label("BranchNotFound", "شعبهٔ مورد نظر پیدا نشد"),
        Label("BranchCodeDuplicated", "این کد شعبه قبلاً ثبت شده است"),
    ]);

const string DomainProject = "src/Core/OmidBank.BackOffice.Identity.Core.Domain";
const string DomainNamespace = "OmidBank.BackOffice.Identity.Core.Domain";
const string GeneratedMarker = "// <auto-generated> GenerateMessages";

foreach (var catalog in new[] { domain, application })
{
    EnsureUnique(catalog);
    Write(catalog.ResxPath, Resx(catalog));
    Write(Path.ChangeExtension(catalog.ResxPath, ".Designer.cs"), Designer(catalog));
}

var written = new HashSet<string>(StringComparer.Ordinal);
foreach (var entry in domain.Entries.Where(e => e.Feature is not null))
{
    var path = $"{DomainProject}/{entry.Feature}/Exceptions/{entry.Name}.cs";
    Write(path, ExceptionFile(entry));
    written.Add(Path.GetFullPath(Path.Combine(root, path)));
}

// Drop generated exceptions whose entry was removed from the catalog.
foreach (var file in Directory.EnumerateFiles(Path.Combine(root, DomainProject), "*.cs", SearchOption.AllDirectories))
{
    if (file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
        || file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")
        || written.Contains(Path.GetFullPath(file)))
        continue;

    if (File.ReadLines(file).FirstOrDefault() == GeneratedMarker)
    {
        File.Delete(file);
        Console.WriteLine($"removed {Path.GetRelativePath(root, file)}");
    }
}

Console.WriteLine($"{domain.Entries.Count} domain and {application.Entries.Count} application messages generated.");
return 0;

void Write(string relativePath, string content)
{
    var path = Path.Combine(root, relativePath);
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, content.ReplaceLineEndings("\n"), new UTF8Encoding(false));
}

static void EnsureUnique(Catalog catalog)
{
    var duplicate = catalog.Entries.GroupBy(e => e.Name).FirstOrDefault(g => g.Count() > 1);
    if (duplicate is not null)
        throw new InvalidOperationException($"Duplicate message '{duplicate.Key}' in {catalog.ClassName}.");
}

static string Resx(Catalog catalog)
{
    var data = new StringBuilder();
    foreach (var entry in catalog.Entries)
    {
        data.Append($"""
              <data name="{entry.Name}" xml:space="preserve">
                <value>{SecurityElement.Escape(entry.Text)}</value>
              </data>

            """);
    }

    return $"""
        <?xml version="1.0" encoding="utf-8"?>
        <!-- Generated by scripts/GenerateMessages.cs. To add a message, edit the catalog in that script and run it. -->
        <root>
          <resheader name="resmimetype">
            <value>text/microsoft-resx</value>
          </resheader>
          <resheader name="version">
            <value>2.0</value>
          </resheader>
          <resheader name="reader">
            <value>System.Resources.ResXResourceReader, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>
          </resheader>
          <resheader name="writer">
            <value>System.Resources.ResXResourceWriter, System.Windows.Forms, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089</value>
          </resheader>
        {data}</root>

        """;
}

static string Designer(Catalog catalog)
{
    var properties = new StringBuilder();
    foreach (var entry in catalog.Entries)
    {
        properties.Append($$"""

                    /// <summary>{{SecurityElement.Escape(entry.Text)}}</summary>
                    {{catalog.Visibility}} static string {{entry.Name}} {
                        get {
                            return ResourceManager.GetString("{{entry.Name}}", resourceCulture)!;
                        }
                    }

            """);
    }

    return $$"""
        //------------------------------------------------------------------------------
        // <auto-generated>
        //     این فایل توسط scripts/GenerateMessages.cs تولید شده است؛ دستی ویرایش نکنید.
        //     برای افزودن پیام، کاتالوگ داخل همان اسکریپت را ویرایش و اسکریپت را اجرا کنید.
        // </auto-generated>
        //------------------------------------------------------------------------------

        #nullable enable

        namespace {{catalog.Namespace}} {
            using System;

            [global::System.CodeDom.Compiler.GeneratedCodeAttribute("OmidBank.BackOffice.Identity.Scripts.GenerateMessages", "1.0.0.0")]
            [global::System.Diagnostics.DebuggerNonUserCodeAttribute()]
            [global::System.Runtime.CompilerServices.CompilerGeneratedAttribute()]
            {{catalog.Visibility}} class {{catalog.ClassName}} {

                private static global::System.Resources.ResourceManager? resourceMan;
                private static global::System.Globalization.CultureInfo? resourceCulture;

                [global::System.Diagnostics.CodeAnalysis.SuppressMessageAttribute("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode")]
                internal {{catalog.ClassName}}() { }

                [global::System.ComponentModel.EditorBrowsableAttribute(global::System.ComponentModel.EditorBrowsableState.Advanced)]
                {{catalog.Visibility}} static global::System.Resources.ResourceManager ResourceManager {
                    get {
                        if (object.ReferenceEquals(resourceMan, null)) {
                            global::System.Resources.ResourceManager temp = new global::System.Resources.ResourceManager("{{catalog.Namespace}}.{{catalog.ClassName}}", typeof({{catalog.ClassName}}).Assembly);
                            resourceMan = temp;
                        }
                        return resourceMan;
                    }
                }

                [global::System.ComponentModel.EditorBrowsableAttribute(global::System.ComponentModel.EditorBrowsableState.Advanced)]
                {{catalog.Visibility}} static global::System.Globalization.CultureInfo? Culture {
                    get {
                        return resourceCulture;
                    }
                    set {
                        resourceCulture = value;
                    }
                }
        {{properties}}    }
        }

        """;
}

static string ExceptionFile(Entry entry)
{
    var feature = $"{DomainNamespace}.{entry.Feature}.Exceptions";
    var usings = new List<string>();
    if (entry.Feature != "Common")
        usings.Add($"using {DomainNamespace}.Common.Exceptions;");
    usings.Add($"using Msg = {DomainNamespace}.Resources.Message;");

    var kind = entry.Kind == Kind.Invalid ? ", EBusinessErrorKind.Invalid" : string.Empty;
    var parameters = entry.Parameters ?? string.Empty;
    var message = entry.Parameters is null
        ? $"Msg.{entry.Name}"
        : $"Format(Msg.{entry.Name}, {string.Join(", ", ParameterNames(entry.Parameters))})";

    return $$"""
        {{GeneratedMarker}}
        // این فایل توسط scripts/GenerateMessages.cs تولید شده است؛ برای تغییر پیام، کاتالوگ اسکریپت را ویرایش و اجرا کنید.
        {{string.Join("\n", usings)}}

        namespace {{feature}};

        public sealed class {{entry.Name}} : BusinessException { public {{entry.Name}}({{parameters}}) : base({{message}}{{kind}}) { } }

        """;
}

static IEnumerable<string> ParameterNames(string parameters) =>
    parameters.Split(',', StringSplitOptions.TrimEntries).Select(p => p.Split(' ').Last());

static string FindRepositoryRoot()
{
    var directory = new DirectoryInfo(Directory.GetCurrentDirectory());
    while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "OmidBank.BackOffice.Identity.slnx")))
        directory = directory.Parent;

    return directory?.FullName ?? throw new InvalidOperationException("Run the script inside the repository.");
}

static Entry Error(string name, string feature, Kind kind, string text, string? parameters = null)
{
    if (!name.EndsWith("Exception", StringComparison.Ordinal))
        throw new ArgumentException($"Exception message '{name}' must end with 'Exception'.");

    return new Entry(name, text, feature, kind, parameters);
}

static Entry Label(string name, string text) => new(name, text);

enum Kind { Invalid, Rejected }

record Entry(string Name, string Text, string? Feature = null, Kind Kind = Kind.Rejected, string? Parameters = null);

record Catalog(string ResxPath, string Namespace, string ClassName, string Visibility, List<Entry> Entries);
