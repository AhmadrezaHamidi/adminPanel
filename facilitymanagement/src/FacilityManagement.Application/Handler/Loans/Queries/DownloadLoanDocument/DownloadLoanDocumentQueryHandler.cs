using FacilityManagement.Contracts.Services.Storage;
using Microsoft.EntityFrameworkCore;
using K = FacilityManagement.Application.Authorization.FacilityPermissionKeys;

namespace FacilityManagement.Application.Handler.Loans.Queries.DownloadLoanDocument;

public sealed class DownloadLoanDocumentQueryHandler : FacilityPanelHandlerBase, IBaseHandler<DownloadLoanDocumentQuery, BaseMessageResponse<FileContentDto>>
{
    private readonly IFacilityFileStorage _storage;

    public DownloadLoanDocumentQueryHandler(FacilityHandlerServices services, IFacilityFileStorage storage) : base(services)
    {
        _storage = storage;
    }

    public async Task<BaseMessageResponse<FileContentDto>> Handle(DownloadLoanDocumentQuery request, CancellationToken ct)
    {
        // همان قاعدهٔ دیدن درخواست: خارج از دامنه «یافت نشد» می‌گیرد تا وجودش لو نرود.
        var loan = await LoanRepository.Requests.Include(l => l.Documents).ThenInclude(d => d.File)
            .FirstOrDefaultAsync(l => l.Id == request.RequestId, ct);
        if (loan == null || !CanOn(K.LoansView, loan) || !CanSeeStage(loan))
            throw FacilityDomainException.NotFound("درخواست یافت نشد.");

        var doc = loan.Documents.FirstOrDefault(d => d.FileId == request.FileId)
                  ?? throw FacilityDomainException.NotFound("مستند یافت نشد.");
        return Ok(await ReadFileAsync(_storage, doc.File, ct));
    }
}
