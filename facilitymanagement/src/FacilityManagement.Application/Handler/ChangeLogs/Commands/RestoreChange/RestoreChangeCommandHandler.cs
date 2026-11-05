using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.ChangeLogs.Commands.RestoreChange;

/// <summary>
/// بازگردانی (US-A4، Q16 تعیین‌شده در ۲۰۲۶-۱۰-۲۱). فقط ادمین (facility.audit.restore)، فقط یک بار برای هر ردیف،
/// و فقط اگر رکورد بعد از همین تغییر دوباره عوض نشده باشد (کنترل تعارض با نسخهٔ رکورد).
/// قابل بازگردانی: ویرایش شرکت، حذف شرکت، میانگین موجودی، حذف مستند، ویرایش پرسنل، حذف پرسنل، اطلاعات پایه/طرح.
/// خود بازگردانی هم یک ردیف تازه در گزارش تغییرات است.
/// </summary>
public sealed class RestoreChangeCommandHandler : ChangeLogHandlerBase, IBaseHandler<RestoreChangeCommand, BaseMessageResponse<ChangeLogItemDto>>
{
    public RestoreChangeCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    private const string Conflict = "این مورد بعد از این تغییر دوباره ویرایش شده است؛ بازگردانی تغییرات بعدی را پاک می‌کرد و انجام نشد.";

    public async Task<BaseMessageResponse<ChangeLogItemDto>> Handle(RestoreChangeCommand request, CancellationToken ct)
    {
        if (!RestoreEnabled) throw Invalid("بازگردانی فعلاً فعال نیست.");
        var entry = await Scoped().FirstOrDefaultAsync(l => l.Id == request.Id, ct) ?? throw FacilityDomainException.NotFound("رکورد یافت نشد.");
        if (!entry.CanRestore) throw Invalid(entry.RestoredAt != null ? "این عملیات قبلاً بازگردانی شده است." : "این عملیات قابل بازگردانی نیست.");

        CompanyEntity? company = entry.RestoreKind switch
        {
            RestoreKinds.CompanyEdit => await CompanyEditAsync(Payload<CompanyEditRestorePayload>(entry), ct),
            RestoreKinds.CompanyDelete => await CompanyDeleteAsync(Payload<CompanyDeleteRestorePayload>(entry), ct),
            RestoreKinds.Balances => await BalancesAsync(Payload<BalancesRestorePayload>(entry), entry.At, ct),
            RestoreKinds.DocumentDelete => await DocumentAsync(Payload<DocumentDeleteRestorePayload>(entry), ct),
            RestoreKinds.PersonnelEdit => await PersonnelEditAsync(Payload<PersonnelEditRestorePayload>(entry), ct),
            RestoreKinds.PersonnelDelete => await PersonnelDeleteAsync(Payload<PersonnelRestorePayload>(entry), ct),
            RestoreKinds.BasicInfo => await BasicInfoAsync(Payload<BasicInfoRestorePayload>(entry), ct),
            _ => throw Invalid("این عملیات قابل بازگردانی نیست."),
        };

        entry.MarkRestored(Now);
        Log(entry.Category, "بازگردانی", $"{entry.Action} — {request.Description.Trim()}", company);
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(ToDto(entry, false), "بازگردانی انجام شد.");
    }

    private static T Payload<T>(ChangeLogEntity entry) =>
        JsonSerializer.Deserialize<T>(entry.RestorePayload ?? "", Json) ?? throw new FacilityDomainException("دادهٔ بازگردانی این ردیف معتبر نیست.");

    /// <summary>شرکت (حتی حذف‌شده) با جزئیات، در دامنهٔ بازگردانی کاربر؛ وگرنه 404.</summary>
    private async Task<CompanyEntity> CompanyForRestoreAsync(long id, CancellationToken ct)
    {
        var company = await CompaniesWithDetails().FirstOrDefaultAsync(c => c.Id == id, ct);
        if (company == null || !CanOn(K.AuditRestore, company)) throw FacilityDomainException.NotFound("شرکت یافت نشد.");
        return company;
    }

    private async Task<CompanyEntity> CompanyEditAsync(CompanyEditRestorePayload p, CancellationToken ct)
    {
        var company = await CompanyForRestoreAsync(p.CompanyId, ct);
        if (company.IsDeleted) throw Invalid("شرکت حذف شده است؛ ابتدا حذف را بازگردانی کنید.");
        if (company.Version != p.AfterVersion) throw Invalid(Conflict);

        var removed = company.Plans.Select(x => x.PlanId).Except(p.PlanIds).ToList();
        if (removed.Count > 0 && await LoanRepository.Requests.AnyAsync(l => l.CompanyId == company.Id && removed.Contains(l.PlanId)
                && !LoanRequestRules.ReleasedStatuses.Contains(l.Status), ct))
            throw Invalid("طرحی که حالا درخواست وام فعال دارد با بازگردانی از تفاهم‌نامه حذف می‌شد؛ بازگردانی انجام نشد.");
        var settings = await SettingsAsync(company.SchemeId, ct);
        company.Update(new CompanyData(p.Name, p.AgreementNumber, p.AccountNumber, p.ContractDate, p.AccountOpeningDate, p.SalaryFromSepah, p.PlanIds),
            settings.MaxPlansPerCompany, null);
        return company;
    }

    private async Task<CompanyEntity> CompanyDeleteAsync(CompanyDeleteRestorePayload p, CancellationToken ct)
    {
        var company = await CompanyForRestoreAsync(p.CompanyId, ct);
        if (!company.IsDeleted) throw Invalid("این شرکت حذف‌شده نیست.");
        if (company.Version != p.AfterVersion) throw Invalid(Conflict);
        if (await CompanyRepository.Companies.AnyAsync(c => c.Id != company.Id && c.DeletedAt == null && c.NationalId == company.NationalId, ct))
            throw Invalid("بعد از حذف، شرکت دیگری با همین شناسهٔ ملی ثبت شده و بازگردانی ممکن نیست.");
        company.Undelete(p.Status);
        return company;
    }

    private async Task<CompanyEntity> BalancesAsync(BalancesRestorePayload p, DateTime changedAt, CancellationToken ct)
    {
        var company = await CompanyForRestoreAsync(p.CompanyId, ct);
        if (company.IsDeleted) throw Invalid("شرکت حذف شده است.");
        if (p.AfterVersion is { } after && company.BalancesVersion != after) throw Invalid(Conflict);
        // اعتبار ماه از همین میانگین‌ها حساب می‌شود؛ اگر بعد از این تغییر وامی ثبت شده، بازگردانی اعتبارِ مصرف‌شده را به هم می‌زند.
        if (await LoanRepository.Requests.AnyAsync(l => l.CompanyId == company.Id && l.CreatedAt > changedAt
                && !LoanRequestRules.ReleasedStatuses.Contains(l.Status), ct))
            throw Invalid("بعد از این تغییر برای شرکت درخواست وام ثبت شده و بازگردانی میانگین اعتبار مصرف‌شده را تغییر می‌داد.");
        company.RestoreBalances(p.Balances, Me, Now);
        return company;
    }

    private async Task<CompanyEntity> DocumentAsync(DocumentDeleteRestorePayload p, CancellationToken ct)
    {
        var company = await CompanyForRestoreAsync(p.CompanyId, ct);
        if (company.IsDeleted) throw Invalid("شرکت حذف شده است.");
        var file = await FileRepository.Files.FirstOrDefaultAsync(f => f.Id == p.FileId, ct) ?? throw Invalid("فایل این مستند دیگر وجود ندارد.");
        if (await CompanyRepository.BalanceDocuments.AnyAsync(d => d.CompanyId == company.Id && d.FileId == p.FileId && d.Month == p.Month, ct))
            throw Invalid("این مستند همین حالا وجود دارد.");
        CompanyRepository.Add(BalanceDocumentRules.Create(company.Id, p.Month, p.DocumentTypeId, p.Description, file));
        return company;
    }

    private async Task<CompanyEntity> PersonnelEditAsync(PersonnelEditRestorePayload p, CancellationToken ct)
    {
        var person = await PersonnelRepository.Personnel.Include(x => x.History).FirstOrDefaultAsync(x => x.Id == p.PersonnelId, ct)
                     ?? throw FacilityDomainException.NotFound("پرسنل یافت نشد.");
        var company = await CompanyForRestoreAsync(person.CompanyId, ct);
        if (person.Status == PersonnelStatus.Deleted) throw Invalid("این فرد حذف شده است؛ ابتدا حذف را بازگردانی کنید.");
        if (person.Version != p.AfterVersion) throw Invalid(Conflict);
        if (await PersonnelRepository.Personnel.AnyAsync(x => x.CompanyId == person.CompanyId && x.Id != person.Id && x.Status != PersonnelStatus.Deleted
                && x.NationalCode == p.NationalCode, ct))
            throw Invalid("فرد دیگری با کد ملی قبلی در شرکت ثبت شده است.");
        var locked = await LoanRepository.Requests.AnyAsync(l => l.PersonnelId == person.Id && l.Status != LoanRequestStatus.Cancelled, ct);
        // دادهٔ قبلی همان‌طور که بود برمی‌گردد (بدون Normalize، تا تاریخ و اولویت ثبت‌شده عیناً بازگردد).
        person.Edit(new PersonnelData(p.FullName, p.NationalCode, p.Mobile, p.PersonnelCode, p.HireDate, p.Priority), locked, Me, Now);
        return company;
    }

    private async Task<CompanyEntity> PersonnelDeleteAsync(PersonnelRestorePayload p, CancellationToken ct)
    {
        var person = await PersonnelRepository.Personnel.Include(x => x.History).FirstOrDefaultAsync(x => x.Id == p.PersonnelId, ct)
                     ?? throw FacilityDomainException.NotFound("پرسنل یافت نشد.");
        var company = await CompanyForRestoreAsync(person.CompanyId, ct);
        if (company.IsDeleted) throw Invalid("شرکت حذف شده است.");
        if (await PersonnelRepository.Personnel.AnyAsync(x => x.CompanyId == person.CompanyId && x.Id != person.Id && x.Status != PersonnelStatus.Deleted
                && x.NationalCode == person.NationalCode, ct))
            throw Invalid("فرد دیگری با همین کد ملی در شرکت ثبت شده و بازگردانی ممکن نیست.");
        // پرسنل دیگر چرخهٔ تأیید ندارد؛ فرد بازگردانده فعال است.
        person.Undelete(PersonnelStatus.Approved, Me, Now);
        return company;
    }

    private async Task<CompanyEntity?> BasicInfoAsync(BasicInfoRestorePayload p, CancellationToken ct)
    {
        // اطلاعات پایه سراسری است؛ دامنهٔ بازگردانی باید سراسری باشد (فقط ادمین).
        if (!Permissions.Can(K.AuditRestore, FacilityResource.None)) throw FacilityDomainException.Forbidden(FacilityAccess.ForbiddenMessage);
        var settings = await SettingsAsync(p.SchemeId, ct);
        if (settings.Version != p.AfterVersion) throw Invalid(Conflict);
        p.Values.ApplyTo(settings);
        if (p.Title != null || p.IsActive != null)
        {
            var scheme = await SchemeRepository.Schemes.FirstAsync(s => s.Id == p.SchemeId, ct);
            if (p.Title != null) scheme.Rename(p.Title);
            if (p.IsActive is { } active) scheme.SetActive(active);
        }
        return null;
    }
}
