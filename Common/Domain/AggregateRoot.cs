namespace OmidBank.Common.Domain;

/// <summary>
/// Persistence keeps a surrogate <see cref="Id"/>. Other aggregates, and callers outside this service,
/// use <see cref="BusinessId"/>. Creation stamps <see cref="CreatedAt"/> and <see cref="ModifiedAt"/> together.
/// </summary>
public abstract class AggregateRoot<TId>
    where TId : struct
{
    public TId Id { get; protected set; }

    public Guid BusinessId { get; protected set; }

    public DateTime CreatedAt { get; protected set; }

    public DateTime ModifiedAt { get; protected set; }

    protected AggregateRoot()
    {
        BusinessId = BusinessIds.New();
    }

    protected void StampCreated(DateTime now)
    {
        RequireTimestamp(now);
        CreatedAt = now;
        ModifiedAt = now;
    }

    protected void Touch(DateTime now)
    {
        RequireTimestamp(now);
        ModifiedAt = now;
    }

    protected void RestoreTimestamps(DateTime createdAt, DateTime modifiedAt)
    {
        RequireTimestamp(createdAt);
        RequireTimestamp(modifiedAt);
        CreatedAt = createdAt;
        ModifiedAt = modifiedAt;
    }

    private static void RequireTimestamp(DateTime value)
    {
        if (value == default)
            throw new ArgumentException("A timestamp is required.", nameof(value));
    }
}
