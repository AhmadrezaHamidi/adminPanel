using FacilityManagement.Domain.Services.Companies;

namespace FacilityManagement.Infrastructure.Repositories.Companies;

public sealed class CompanyRepository : ICompanyRepository
{
    private readonly FacilityDBContext _db;

    public CompanyRepository(FacilityDBContext db)
    {
        _db = db;
    }

    public IQueryable<CompanyEntity> Companies => _db.Companies;

    public IQueryable<CompanyEntity> CompaniesWithDetails => _db.Companies
        .Include(c => c.Plans)
        .Include(c => c.Balances)
        .Include(c => c.Cancellation!).ThenInclude(x => x.LetterFile)
        .Include(c => c.AgreementFile);

    public IQueryable<BalanceDocumentEntity> BalanceDocuments => _db.BalanceDocuments;

    public void Add(CompanyEntity company) => _db.Companies.Add(company);

    public void Add(BalanceDocumentEntity document) => _db.BalanceDocuments.Add(document);

    public void Remove(BalanceDocumentEntity document) => _db.BalanceDocuments.Remove(document);
}
