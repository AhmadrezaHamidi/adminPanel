using AdminPanel.E2E.Abilities;

namespace AdminPanel.E2E.Domain;

/// <summary>یک فایل PDF کوچک و معتبر برای تفاهم‌نامه، نامه و مستندات.</summary>
public static class SampleFiles
{
    /// <remarks>سرویس فایل زیر ۱ کیلوبایت را «خالی یا خیلی کوچک» می‌داند (FileRules.OneKb)؛ با کامنت PDF به ~۲KB می‌رسد.</remarks>
    public static readonly byte[] Pdf = System.Text.Encoding.ASCII.GetBytes(
        "%PDF-1.4\n" + string.Concat(Enumerable.Repeat("% E2E sample document padding line\n", 60)) +
        "1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj 2 0 obj<</Type/Pages/Kids[]/Count 0>>endobj\ntrailer<</Root 1 0 R>>\n%%EOF\n");
}

/// <summary>شرکت تازه برای ثبت (Builder). پیش‌فرض‌ها معتبرند؛ هر سناریو فقط چیزی که برایش مهم است را عوض می‌کند.</summary>
public sealed class CompanyBuilder
{
    private string _name;
    private string _nationalId = LegalNationalId.Random().Value;
    private int[] _planIds = [];
    private bool _withAgreement = true;
    private bool _withoutName;

    private CompanyBuilder(string tag) => _name = $"شرکت آزمون {PersianTag.From(tag)}";

    public static CompanyBuilder ACompany(string tag) => new(tag);

    public string Name => _name;
    public string NationalId => _nationalId;

    public CompanyBuilder Named(string name) { _name = name; return this; }
    public CompanyBuilder WithNationalId(string nationalId) { _nationalId = nationalId; return this; }
    public CompanyBuilder WithPlans(params int[] planIds) { _planIds = planIds; return this; }
    public CompanyBuilder WithoutAgreementFile() { _withAgreement = false; return this; }
    public CompanyBuilder WithoutName() { _withoutName = true; return this; }

    public MultipartForm ToForm()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var form = new MultipartForm()
            .Field("schemeId", 1)
            .Field("name", _withoutName ? null : _name)
            .Field("nationalId", _nationalId)
            .Field("agreementNumber", "E2E-" + _nationalId[^6..])
            .Field("accountNumber", Iranian.AccountNumber())
            .Field("contractDate", today)
            .Field("accountOpeningDate", today)
            .Field("salaryFromSepah", true);
        foreach (var plan in _planIds)
            form.Field("planIds", plan);
        if (_withAgreement)
            form.File("agreementFile", "agreement.pdf", SampleFiles.Pdf);
        return form;
    }
}

/// <summary>پرسنل تازه برای معرفی (Builder).</summary>
public sealed class PersonnelBuilder
{
    private string _fullName;
    private string _nationalCode = Domain.NationalCode.Random().Value;
    private string _personnelCode;
    private int _priority = 10;
    private DateOnly _hireDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-400));

    private PersonnelBuilder(string tag, int index)
    {
        _fullName = $"پرسنل آزمون {PersianTag.From(tag)} {PersianTag.From(index.ToString())}";
        _personnelCode = $"E2E{tag[^6..]}{index}";
        _priority = 10 + index;
    }

    public static PersonnelBuilder APerson(string tag, int index = 0) => new(tag, index);

    public string FullName => _fullName;
    public string NationalCode => _nationalCode;

    public PersonnelBuilder WithNationalCode(string code) { _nationalCode = code; return this; }
    public PersonnelBuilder HiredOn(DateOnly date) { _hireDate = date; return this; }
    public PersonnelBuilder WithPriority(int priority) { _priority = priority; return this; }

    public object ToRequest() => new
    {
        fullName = _fullName,
        nationalCode = _nationalCode,
        mobile = Iranian.Mobile(),
        personnelCode = _personnelCode,
        hireDate = _hireDate.ToString("yyyy-MM-dd"),
        priority = _priority,
    };
}

/// <summary>کاربر پنل تازه (Builder) با یک نقش و دامنه.</summary>
public sealed class PanelUserBuilder
{
    private readonly string _userName;
    private readonly List<object> _assignments = [];

    private PanelUserBuilder(string tag) => _userName = "e2e" + tag;

    public static PanelUserBuilder AUser(string tag) => new(tag);

    public string UserName => _userName;
    public string Password => "E2e@Pass1234";
    public string FullName => $"کاربر آزمون {PersianTag.From(_userName[3..])}";

    /// <summary>scopeType: 0 سراسری، 1 شعبه، 2 شرکت.</summary>
    public PanelUserBuilder WithRole(int roleId, int scopeType, string? scopeId)
    {
        _assignments.Add(new { roleId, scope = new { scopeType, scopeId } });
        return this;
    }

    public object ToRequest() => new
    {
        userName = _userName,
        password = Password,
        fullName = FullName,
        userCode = "U" + _userName[^6..],
        branchCode = "150002",
        branchName = "شعبهٔ آزمون",
        email = (string?)null,
        assignments = _assignments,
    };
}
