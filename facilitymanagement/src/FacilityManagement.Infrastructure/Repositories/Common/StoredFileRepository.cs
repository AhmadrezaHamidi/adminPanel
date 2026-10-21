using FacilityManagement.Domain.Services.Common;

namespace FacilityManagement.Infrastructure.Repositories.Common;

public sealed class StoredFileRepository : IStoredFileRepository
{
    private readonly FacilityDBContext _db;

    public StoredFileRepository(FacilityDBContext db)
    {
        _db = db;
    }

    public IQueryable<StoredFileEntity> Files => _db.Files;

    public void Add(StoredFileEntity file) => _db.Files.Add(file);

    public void Remove(StoredFileEntity file) => _db.Files.Remove(file);
}
