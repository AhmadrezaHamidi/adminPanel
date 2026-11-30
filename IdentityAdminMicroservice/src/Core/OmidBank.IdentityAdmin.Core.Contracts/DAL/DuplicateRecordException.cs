namespace OmidBank.IdentityAdmin.Core.Contracts.DAL;

/// <summary>
/// Saving would have broken a uniqueness rule because another request stored the same record first.
/// Raised by the unit of work so the application layer does not depend on the persistence technology.
/// </summary>
public sealed class DuplicateRecordException : Exception
{
    public DuplicateRecordException()
        : base("An identical record was stored by another request.")
    {
    }

    public DuplicateRecordException(Exception innerException)
        : base("An identical record was stored by another request.", innerException)
    {
    }
}
