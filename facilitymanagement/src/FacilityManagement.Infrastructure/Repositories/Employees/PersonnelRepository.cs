using FacilityManagement.Domain.Services.Employees;

namespace FacilityManagement.Infrastructure.Repositories.Employees;

public sealed class PersonnelRepository : IPersonnelRepository
{
    private readonly FacilityDBContext _db;

    public PersonnelRepository(FacilityDBContext db)
    {
        _db = db;
    }

    public IQueryable<PersonnelEntity> Personnel => _db.Personnel;

    public IQueryable<PersonnelImportBatchEntity> Imports => _db.PersonnelImports;

    public void Add(PersonnelEntity person) => _db.Personnel.Add(person);

    public void Add(PersonnelImportBatchEntity batch) => _db.PersonnelImports.Add(batch);
}
