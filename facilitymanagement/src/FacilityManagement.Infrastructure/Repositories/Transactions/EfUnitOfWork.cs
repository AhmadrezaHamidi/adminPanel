using FacilityManagement.Contracts.Transaction;

namespace FacilityManagement.Infrastructure.Repositories.Transactions;

/// <summary>ذخیرهٔ یکجای تغییرات همهٔ Repositoryهای همین درخواست (همه روی یک FacilityDBContext Scoped).</summary>
public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly FacilityDBContext _db;
    private readonly IServiceProvider _services;

    public EfUnitOfWork(FacilityDBContext db, IServiceProvider services)
    {
        _db = db;
        _services = services;
    }

    /// <summary>
    /// پیش از ذخیره، رویدادهای دامین Entityهای tracked به ترتیب وقوع به Handlerها می‌رسند (همان DbContext و همان تراکنش)،
    /// پس ChangeLog و مانند آن همراه تغییر اصلی ذخیره می‌شود. Handler که خودش رویداد تازه بسازد، دور بعد پردازش می‌شود.
    /// </summary>
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await DomainEventDispatcher.DispatchAsync(_db, _services, cancellationToken);
        return await _db.SaveChangesAsync(cancellationToken);
    }
}
