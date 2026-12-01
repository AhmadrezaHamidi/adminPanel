namespace OmidBank.Common.Data.Abstraction;

public interface IUnitOfWork : IDisposable, IAsyncDisposable
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<int> SaveChangesWithRetriesAsync(CancellationToken cancellationToken = default);
    Task SaveChangesWithOptimisticRetriesAsync(
        Func<CancellationToken, Task> operation,
        int maxRetries = 2,
        CancellationToken cancellationToken = default);
}
