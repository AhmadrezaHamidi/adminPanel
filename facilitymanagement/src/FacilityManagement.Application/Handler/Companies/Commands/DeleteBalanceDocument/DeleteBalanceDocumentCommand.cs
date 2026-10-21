using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;

namespace FacilityManagement.Application.Handler.Companies.Commands.DeleteBalanceDocument;

/// <summary>فقط ادمین (معیار پذیرش ۳).</summary>
public sealed record DeleteBalanceDocumentCommand(long CompanyId, long DocumentId) : BaseCommand<BaseMessageResponse<bool>>;
