namespace OmidBank.IdentityAdmin.Core.Domain.Common.Exceptions;

public enum EBusinessErrorKind
{
    /// <summary>A business rule refused the operation.</summary>
    Rejected = 1,

    /// <summary>The input itself is not valid.</summary>
    Invalid = 2
}
