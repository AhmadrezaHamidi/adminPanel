using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Employees.Commands.ImportPersonnel;

public sealed class ImportPersonnelCommandHandler : PersonnelHandlerBase, IBaseHandler<ImportPersonnelCommand, BaseMessageResponse<PersonnelImportResultDto>>
{
    public ImportPersonnelCommandHandler(FacilityHandlerServices services) : base(services)
    {
    }

    public async Task<BaseMessageResponse<PersonnelImportResultDto>> Handle(ImportPersonnelCommand request, CancellationToken ct)
    {
        var company = await CompanyInScopeAsync(request.CompanyId, ct, K.PersonnelUpload);
        EnsureActive(company);
        var fileError = FileRules.Validate(request.File, FileRules.PersonnelImportExtensions, FileRules.TenMb, required: true, minSize: 1);
        if (fileError != null) throw Invalid(fileError);
        var rows = PersonnelSheetReader.Read(request.File!);
        if (rows.Count == 0) throw Invalid("فایل هیچ ردیف داده‌ای ندارد.");
        if (rows.Count > 5000) throw Invalid("حداکثر ۵۰۰۰ ردیف در هر فایل.");

        var existing = (await PersonnelRepository.Personnel.Where(p => p.CompanyId == company.Id && p.Status != PersonnelStatus.Deleted)
            .Select(p => p.NationalCode).ToListAsync(ct)).ToHashSet();
        var batch = PersonnelImportRules.Create(company.Id, SafeFileName.Of(request.File!.FileName), Me, Now);
        PersonnelRepository.Add(batch);
        var errors = new List<PersonnelImportErrorDto>();
        var accepted = new List<PersonnelEntity>();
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
                accepted.Add(PersonnelRules.Create(company.Id, data, Me, Now));
            }
            catch (FacilityDomainException ex)
            {
                errors.Add(new(row, "", ex.Message));
            }
        }
        // همه یا هیچ: با حتی یک ردیف خطادار کل فایل رد می‌شود و هیچ فردی ثبت نمی‌شود.
        // نتیجه (با خطای همهٔ ردیف‌ها) ذخیره می‌شود تا GET Personnel/Import/{batchId} آن را نشان دهد.
        var fileName = batch.FileName;
        if (errors.Count > 0)
        {
            batch.Complete(rows.Count, 0, JsonSerializer.Serialize(errors, Json));
            Log(ChangeLogCategory.Personnel, "رد فایل بارگذاری گروهی پرسنل",
                $"{company.Name}: {fileName} — {PersianText.Number(errors.Count)} ردیف خطادار از {PersianText.Number(rows.Count)}", company);
            await UnitOfWork.SaveChangesAsync(ct);
            // 422 (InvalidOperation): فایل رد شد، ولی Data خطای همهٔ ردیف‌ها را دارد.
            var rejected = MessageResponse.GenerateMessageResponse<PersonnelImportResultDto>(FacilityStatus.ToCode(422),
                new PersonnelImportResultDto(batch.Id, rows.Count, 0, errors.Count, errors));
            rejected.Message = $"فایل رد شد: {PersianText.Number(errors.Count)} ردیف خطا دارد و هیچ فردی ثبت نشد. خطاها را اصلاح و کل فایل را دوباره بارگذاری کنید.";
            return rejected;
        }

        foreach (var p in accepted) PersonnelRepository.Add(p);
        batch.Complete(rows.Count, accepted.Count, "[]");
        Log(ChangeLogCategory.Personnel, "بارگذاری گروهی پرسنل",
            $"{company.Name}: {PersianText.Number(accepted.Count)} نفر ({fileName})", company);
        await UnitOfWork.SaveChangesAsync(ct);
        return Ok(new PersonnelImportResultDto(batch.Id, rows.Count, accepted.Count, 0, errors),
            $"{PersianText.Number(accepted.Count)} نفر ثبت شد.");
    }
}
