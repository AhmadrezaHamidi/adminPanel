using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Companies.Commands.UploadBalanceDocuments;

public sealed record UploadBalanceDocumentsCommand : BaseCommand<BaseMessageResponse<IReadOnlyList<BalanceDocumentDto>>>
{
    [JsonIgnore, BindNever] public long CompanyId { get; init; }
    [RegularExpression(@"^\d{4}/\d{2}$")] public string? Month { get; init; }

    /// <summary>فیلد ۲۶۱: نوع مستند از اطلاعات پایه (ReasonType.DocumentType)</summary>
    [Required, Range(1, int.MaxValue)] public int DocumentTypeId { get; init; }

    /// <summary>فیلد ۲۰۱: تا ۵۰۰ حرف</summary>
    [StringLength(500)] public string? Description { get; init; }

    /// <summary>یک یا چند فایل؛ pdf, doc, docx, xls, xlsx, zip, jpg, png تا ۵ مگابایت</summary>
    [JsonIgnore, BindNever] public IReadOnlyList<IFormFile> Files { get; init; } = new List<IFormFile>();
}
