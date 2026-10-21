namespace FacilityManagement.Contracts.Transaction;

/// <summary>
/// ذخیرهٔ یکجای تغییرات Repositoryها (مثل IdentityService.Contracts.Transaction.IUnitOfWork).
/// هر Command فقط یک بار SaveChanges می‌کند ← اتمیک است (قاعدهٔ ۳: تصمیم گروهی همه یا هیچ).
/// پیاده‌سازی: Infrastructure/Repositories/Transactions/EfUnitOfWork.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
