namespace OmidBank.Common.Models.Read.Results;

public enum EErrorCategory
{
    Validation,
    Business,
    ExternalService,
    NotFound,
    Unauthorized,
    Internal
}
