namespace OmidBank.Common.Domain;

/// <summary>
/// <see cref="Id"/> is the identity other aggregates and callers use.
/// The database surrogate key stays in infrastructure as a shadow property.
/// Creation stamps <see cref="CreatedAt"/> and <see cref="ModifiedAt"/> together.
/// </summary>
public abstract class AggregateRoot<TId>
    where TId : struct
{
    public TId Id { get; protected set; }

    public DateTime CreatedAt { get; protected set; }

    public DateTime ModifiedAt { get; protected set; }

    protected AggregateRoot()
    {
        if (typeof(TId) == typeof(Guid))
            Id = (TId)(object)BusinessIds.New();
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
