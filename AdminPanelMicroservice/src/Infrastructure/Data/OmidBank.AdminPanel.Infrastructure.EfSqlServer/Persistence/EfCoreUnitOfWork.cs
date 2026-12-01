using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using OmidBank.Common.Data.Abstraction;
using OmidBank.AdminPanel.Core.Contracts.DAL;
using OmidBank.AdminPanel.Core.Contracts.DAL.DomainEvents;

namespace OmidBank.AdminPanel.Infrastructure.EfSqlServer.Persistence;

/// <remarks>
/// Template: after a successful save the events of the aggregates the repositories registered in
/// <see cref="AggregateTracker"/> are published; a failed save publishes nothing (the exception leaves first).
/// </remarks>
public class EfCoreUnitOfWork(
    AppDbContext dbContext,
    AggregateTracker? tracker = null,
    IDomainEventDispatcher? dispatcher = null) : IUnitOfWork
{
    /// <summary>Forgets every read and unsaved change, so the next read comes fresh from the database.</summary>
    public void DiscardChanges() => dbContext.ChangeTracker.Clear();

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        const string activityName = "UnitOfWork.SaveChanges";
        using var span = Activity.Current?.Source.StartActivity(activityName);
        var response = await SaveOrReportConflictAsync(cancellationToken);
        span?.SetStatus(ActivityStatusCode.Ok);
        await PublishEventsAsync(cancellationToken);
        return response;
    }

    private async Task PublishEventsAsync(CancellationToken cancellationToken)
    {
        if (tracker is null || dispatcher is null)
            return;

        var events = tracker.TakeEvents();
        if (events.Count > 0)
            await dispatcher.DispatchAsync(events, cancellationToken);
    }

    private async Task<int> SaveOrReportConflictAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new ConcurrencyConflictException(exception);
        }
        catch (DbUpdateException exception) when (IsUniqueViolation(exception))
        {
            throw new DuplicateRecordException(exception);
        }
    }

    /// <summary>SQL Server 2601: duplicate key in a unique index. 2627: unique constraint violation.</summary>
    private static bool IsUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };

    public async Task<int> SaveChangesWithRetriesAsync(CancellationToken cancellationToken = default)
    {
        const string activityName = "UnitOfWork.SaveChangesWithRetries";
        using var span = Activity.Current?.Source.StartActivity(activityName);
        var strategy = dbContext.Database.CreateExecutionStrategy();
        var response = await strategy.ExecuteAsync(
            async ct => await SaveOrReportConflictAsync(ct),
            cancellationToken);
        span?.SetStatus(ActivityStatusCode.Ok);
        await PublishEventsAsync(cancellationToken);
        return response;
    }

    public async Task SaveChangesWithOptimisticRetriesAsync(Func<CancellationToken, Task> operation, int maxRetries = 2, CancellationToken cancellationToken = default)
    {
        const string activityName = "UnitOfWork.SaveChangesWithOptimisticRetries";
        using var span = Activity.Current?.Source.StartActivity(activityName);
        var strategy = dbContext.Database.CreateExecutionStrategy();
        DbUpdateConcurrencyException? lastEx = null;
        await strategy.ExecuteAsync(async ct =>
        {
            for (var attempt = 0; ; attempt++)
            {
                span?.AddEvent(new ActivityEvent(
                    "ef.unit_of_work.retry",
                    tags: new ActivityTagsCollection
                    {
                        ["retry.attempt"] = attempt,
                        ["retry.exception.type"] = lastEx?.GetType().FullName ?? "unknown",
                        ["context.type"] = dbContext.GetType().FullName ?? "unknown"
                    }));
                dbContext.ChangeTracker.Clear();

                try
                {
                    await operation(ct);
                    await dbContext.SaveChangesAsync(ct);
                    span?.SetStatus(ActivityStatusCode.Ok);
                    break;
                }
                catch (DbUpdateConcurrencyException ex) when (attempt < maxRetries)
                {
                    lastEx = ex;
                    continue;
                }
            }
        }, cancellationToken);
    }

    public void Dispose()
    {
        dbContext.Dispose();
    }

    public async ValueTask DisposeAsync()
    {
        await dbContext.DisposeAsync();
    }
}
