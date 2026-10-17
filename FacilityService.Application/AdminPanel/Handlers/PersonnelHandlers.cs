using System.Text.Json;
using FacilityService.Application.AdminPanel.Contracts;
using FacilityService.Application.AdminPanel.Contracts.Personnel;
using FacilityService.Application.AdminPanel.Data;
using FacilityService.Application.Authorization;
using FacilityService.Application.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using K = FacilityService.Application.Authorization.FacilityPermissionKeys;

namespace FacilityService.Application.AdminPanel.Handlers;

/// <summary>
/// تب «پرسنل شرکت» — US-E1..E3، US-D1.
/// پرسنل در انتظار/ردشده فقط برای ادمین، منابع انسانی و مدیر همان شرکت؛ تأییدشده برای همهٔ نقش‌های دارای دسترسی (معیار پرسنل ۳).
/// </summary>
public sealed class PersonnelHandlers(IFacilityPanelDbContext db, IFacilityCurrentUser user, TimeProvider time, IFacilityFileStorage storage)
    : FacilityPanelHandlerBase(db, user, time),
      IRequestHandler<SearchPersonnelQuery, FacilityBaseMessageResponse<FacilityPagedResponse<PersonnelListItemDto>>>,
      IRequestHandler<GetPersonnelQuery, FacilityBaseMessageResponse<PersonnelDetailsDto>>,
      IRequestHandler<CreatePersonnelCommand, FacilityBaseMessageResponse<PersonnelDetailsDto>>,
      IRequestHandler<UpdatePersonnelCommand, FacilityBaseMessageResponse<PersonnelDetailsDto>>,
      IRequestHandler<DeletePersonnelCommand, FacilityBaseMessageResponse<bool>>,
      IRequestHandler<GetPersonnelImportTemplateQuery, FacilityBaseMessageResponse<FileUpload>>,
      IRequestHandler<ImportPersonnelCommand, FacilityBaseMessageResponse<PersonnelImportResultDto>>,
      IRequestHandler<GetPersonnelImportQuery, FacilityBaseMessageResponse<PersonnelImportResultDto>>,
      IRequestHandler<DecidePersonnelCommand, FacilityBaseMessageResponse<int>>
{
    public const string RestorePersonnelDelete = "personnel-delete";

    public async Task<FacilityBaseMessageResponse<FacilityPagedResponse<PersonnelListItemDto>>> Handle(SearchPersonnelQuery request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.PersonnelView, K.LoansCreate);
        var query = Db.Personnel.Where(p => p.CompanyId == company.Id && p.Status != PersonnelStatus.Deleted);
        if (!SeesUnapproved(company)) query = query.Where(p => p.Status == PersonnelStatus.Approved);
        if (request.Status != null) query = query.Where(p => p.Status == request.Status);
        var term = request.Term?.Trim();
        if (!string.IsNullOrEmpty(term))
            query = query.Where(p => p.FullName.Contains(term) || p.NationalCode.Contains(term) || p.Mobile.Contains(term) || p.PersonnelCode.Contains(term));
        if (request.HireDateFrom != null) query = query.Where(p => p.HireDate >= request.HireDateFrom);
        if (request.HireDateTo != null) query = query.Where(p => p.HireDate <= request.HireDateTo);
        if (request.OnlyAvailableForLoan)
            query = query.Where(p => p.Status == PersonnelStatus.Approved &&
                                     !Db.LoanRequests.Any(l => l.PersonnelId == p.Id && LoanRequest.OpenStatuses.Contains(l.Status)));

        var (page, size) = Paging(request.Page, request.PageSize, defaultSize: 100);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(p => p.Priority).ThenBy(p => p.Id).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var locked = await LockedAsync(items.Select(p => p.Id).ToList(), ct);
        return Ok(Page(items.Select(p => p.ToListItem(locked.Contains(p.Id))).ToList(), total, page, size));
    }

    public async Task<FacilityBaseMessageResponse<PersonnelDetailsDto>> Handle(GetPersonnelQuery request, CancellationToken ct)
    {
        var (person, company) = await PersonAsync(request.Id, ct, K.PersonnelView);
        if (person.Status != PersonnelStatus.Approved && !SeesUnapproved(company)) throw FacilityDomainException.NotFound("پرسنل یافت نشد.");
        return Ok(person.ToDetails(await IsLockedAsync(person.Id, ct)));
    }

    public async Task<FacilityBaseMessageResponse<PersonnelDetailsDto>> Handle(CreatePersonnelCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.PersonnelCreate);
        EnsureActive(company);
        var data = new PersonnelData(request.FullName, request.NationalCode, request.Mobile, request.PersonnelCode, request.HireDate, request.Priority).Normalize(Today);
        await EnsureUniqueAsync(company.Id, data.NationalCode, null, ct);
        var person = Personnel.Create(company.Id, data, Me, Now);
        Db.Personnel.Add(person);
        Log(ChangeLogCategory.Personnel, "معرفی پرسنل", $"{person.FullName} ({company.Name})", company);
        await Db.SaveChangesAsync(ct);
        return Ok(person.ToDetails(false));
    }

    public async Task<FacilityBaseMessageResponse<PersonnelDetailsDto>> Handle(UpdatePersonnelCommand request, CancellationToken ct)
    {
        var (person, company) = await PersonAsync(request.Id, ct, K.PersonnelEdit);
        person.EnsureRowVersion(request.RowVersion);
        var data = new PersonnelData(request.FullName, request.NationalCode, request.Mobile, request.PersonnelCode, request.HireDate, request.Priority).Normalize(Today);
        await EnsureUniqueAsync(company.Id, data.NationalCode, person.Id, ct);
        var before = new { person.FullName, person.NationalCode, person.Mobile, person.PersonnelCode, person.HireDate, person.Priority, person.Status };
        person.Edit(data, await IsLockedAsync(person.Id, ct), Me, Now);
        Log(ChangeLogCategory.Personnel, before.Status == PersonnelStatus.Rejected ? "اصلاح و ارسال دوبارهٔ پرسنل" : "ویرایش پرسنل", person.FullName, company,
            before, new { person.FullName, person.NationalCode, person.Mobile, person.PersonnelCode, person.HireDate, person.Priority, person.Status });
        await Db.SaveChangesAsync(ct);
        return Ok(person.ToDetails(false));
    }

    public async Task<FacilityBaseMessageResponse<bool>> Handle(DeletePersonnelCommand request, CancellationToken ct)
    {
        var (person, company) = await PersonAsync(request.Id, ct, K.PersonnelDelete);
        var locked = await IsLockedAsync(person.Id, ct);
        if (locked) throw Invalid("این فرد در درخواست وام استفاده شده و حذف او ممکن نیست.");
        var file = await StoreAsync(storage, request.File, FileRules.LetterExtensions, FileRules.FiveMb, required: true, ct);
        var before = person.Delete(request.Description, file!, locked, Me, Now);
        Log(ChangeLogCategory.Personnel, "حذف پرسنل", $"{person.FullName} — {request.Description.Trim()}", company,
            new { status = before }, new { status = PersonnelStatus.Deleted }, RestorePersonnelDelete, new PersonnelRestorePayload(person.Id, before));
        await Db.SaveChangesAsync(ct);
        return Ok(true);
    }

    public Task<FacilityBaseMessageResponse<FileUpload>> Handle(GetPersonnelImportTemplateQuery request, CancellationToken ct) =>
        Task.FromResult(Ok(new FileUpload(PersonnelSheetReader.TemplateCsv(), "personnel-sample.csv", "text/csv")));

    public async Task<FacilityBaseMessageResponse<PersonnelImportResultDto>> Handle(ImportPersonnelCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.PersonnelUpload);
        EnsureActive(company);
        var fileError = FileRules.Validate(request.File, FileRules.PersonnelImportExtensions, FileRules.TenMb, required: true, minSize: 1);
        if (fileError != null) throw Invalid(fileError);
        var rows = PersonnelSheetReader.Read(request.File!);
        if (rows.Count == 0) throw Invalid("فایل هیچ ردیف داده‌ای ندارد.");
        if (rows.Count > 5000) throw Invalid("حداکثر ۵۰۰۰ ردیف در هر فایل.");

        var existing = (await Db.Personnel.Where(p => p.CompanyId == company.Id && p.Status != PersonnelStatus.Deleted)
            .Select(p => p.NationalCode).ToListAsync(ct)).ToHashSet();
        var batch = new PersonnelImportBatch(company.Id, request.File!.FileName, Me, Now);
        Db.PersonnelImports.Add(batch);
        var errors = new List<PersonnelImportErrorDto>();
        var accepted = new List<Personnel>();
        foreach (var (row, cells) in rows)
        {
            string Cell(int i) => i < cells.Length ? cells[i] : "";
            var hire = PersonnelSheetReader.ParseDate(Cell(4));
            if (hire == null) { errors.Add(new(row, PersonnelSheetReader.Header[4], "تاریخ استخدام نامعتبر است (مثال: 1403/02/15).")); continue; }
            var priorityText = PersonnelSheetReader.Latin(Cell(5));
            var priority = string.IsNullOrEmpty(priorityText) ? 1 : int.TryParse(priorityText, out var pr) ? pr : -1;
            try
            {
                var data = new PersonnelData(Cell(0), PersonnelSheetReader.Latin(Cell(1)), PersonnelSheetReader.Latin(Cell(2)),
                    PersonnelSheetReader.Latin(Cell(3)), hire.Value, priority).Normalize(Today);
                if (!existing.Add(data.NationalCode)) { errors.Add(new(row, PersonnelSheetReader.Header[1], "این کد ملی قبلاً در این شرکت ثبت شده است.")); continue; }
                accepted.Add(Personnel.Create(company.Id, data, Me, Now));
            }
            catch (FacilityDomainException ex)
            {
                errors.Add(new(row, "", ex.Message));
            }
        }
        foreach (var p in accepted) Db.Personnel.Add(p);
        batch.Complete(rows.Count, accepted.Count, JsonSerializer.Serialize(errors, Json));
        Log(ChangeLogCategory.Personnel, "بارگذاری گروهی پرسنل",
            $"{company.Name}: {PersianText.Number(accepted.Count)} نفر از {PersianText.Number(rows.Count)} ردیف", company);
        await Db.SaveChangesAsync(ct);
        return Ok(new PersonnelImportResultDto(batch.Id, rows.Count, accepted.Count, errors.Count, errors));
    }

    public async Task<FacilityBaseMessageResponse<PersonnelImportResultDto>> Handle(GetPersonnelImportQuery request, CancellationToken ct)
    {
        var batch = await Db.PersonnelImports.FirstOrDefaultAsync(b => b.Id == request.BatchId, ct) ?? throw FacilityDomainException.NotFound("بارگذاری یافت نشد.");
        await CompanyInScopeAsync(batch.CompanyId, ct, K.PersonnelUpload);
        var errors = JsonSerializer.Deserialize<List<PersonnelImportErrorDto>>(batch.ErrorsJson, Json) ?? [];
        return Ok(new PersonnelImportResultDto(batch.Id, batch.TotalRows, batch.Accepted, batch.Rejected, errors));
    }

    public async Task<FacilityBaseMessageResponse<int>> Handle(DecidePersonnelCommand request, CancellationToken ct)
    {
        var approve = request.Decision == DecisionType.Approve;
        string? reasonTitle = null;
        if (!approve)
            reasonTitle = (await ReasonAsync(request.ReasonId, ReasonType.PersonnelReject, "برای رد، انتخاب دلیل الزامی است.", ct)).Title;

        var ids = request.PersonnelIds.Distinct().ToList();
        var people = await Db.Personnel.Include(p => p.History).Where(p => ids.Contains(p.Id)).ToListAsync(ct);
        var companyIds = people.Select(p => p.CompanyId).Distinct().ToList();
        var companies = await Db.Companies.Where(c => companyIds.Contains(c.Id) && c.DeletedAt == null).ToDictionaryAsync(c => c.Id, ct);
        var processed = 0;
        foreach (var person in people)
        {
            if (!companies.TryGetValue(person.CompanyId, out var company) || !CanOn(K.PersonnelApprove, company)) continue;
            if (!person.TryDecide(approve, reasonTitle, request.Description?.Trim(), Me, Now)) continue;
            processed++;
            Log(ChangeLogCategory.Personnel, approve ? "تأیید پرسنل" : "رد پرسنل", person.FullName + (reasonTitle != null ? $" — {reasonTitle}" : ""), company);
        }
        await Db.SaveChangesAsync(ct);
        return Ok(processed, $"{PersianText.Number(processed)} نفر {(approve ? "تأیید" : "رد")} شد.");
    }

    // ── کمکی ──

    private bool SeesUnapproved(Company company) => CanOnAny(company, K.PersonnelCreate, K.PersonnelApprove, K.PersonnelEdit);

    private async Task<(Personnel, Company)> PersonAsync(long id, CancellationToken ct, params string[] keys)
    {
        var person = await Db.Personnel.Include(p => p.History).FirstOrDefaultAsync(p => p.Id == id && p.Status != PersonnelStatus.Deleted, ct)
                     ?? throw FacilityDomainException.NotFound("پرسنل یافت نشد.");
        try
        {
            return (person, await CompanyInScopeAsync(person.CompanyId, ct, keys));
        }
        catch (FacilityDomainException ex) when (ex.StatusCode == 404)
        {
            throw FacilityDomainException.NotFound("پرسنل یافت نشد.");
        }
    }

    private static void EnsureActive(Company company)
    {
        if (company.Status != CompanyStatus.Active) throw new FacilityDomainException("قرارداد این شرکت فعال نیست.");
    }

    private async Task EnsureUniqueAsync(long companyId, string nationalCode, long? exceptId, CancellationToken ct)
    {
        if (await Db.Personnel.AnyAsync(p => p.CompanyId == companyId && p.Id != exceptId && p.Status != PersonnelStatus.Deleted && p.NationalCode == nationalCode, ct))
            throw Invalid("این کد ملی قبلاً در این شرکت ثبت شده است.");
    }

    /// <summary>فردی که در درخواست وام (هر وضعیتی جز لغو) استفاده شده ← ویرایش و حذف مسدود.</summary>
    private async Task<HashSet<long>> LockedAsync(IReadOnlyList<long> ids, CancellationToken ct) =>
        (await Db.LoanRequests.Where(l => ids.Contains(l.PersonnelId) && l.Status != LoanRequestStatus.Cancelled)
            .Select(l => l.PersonnelId).Distinct().ToListAsync(ct)).ToHashSet();

    private Task<bool> IsLockedAsync(long id, CancellationToken ct) =>
        Db.LoanRequests.AnyAsync(l => l.PersonnelId == id && l.Status != LoanRequestStatus.Cancelled, ct);
}

public sealed record PersonnelRestorePayload(long PersonnelId, PersonnelStatus Status);
