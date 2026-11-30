namespace OmidBank.IdentityAdmin.Core.Contracts.DAL;

/// <summary>
/// The stored aggregate changed after it was read, so saving it would have overwritten someone else's change.
/// Raised by the unit of work so the application layer does not depend on the persistence technology.
/// </summary>
public sealed class ConcurrencyConflictException : Exception
{
    public ConcurrencyConflictException()
        : base("The data was changed by another request after it was read.")
    {
    }

    public ConcurrencyConflictException(Exception innerException)
        : base("The data was changed by another request after it was read.", innerException)
    {
    }
}
