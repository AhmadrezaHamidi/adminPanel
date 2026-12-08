using OmidBank.Common.Models.Read.Results;

namespace OmidBank.BackOffice.Identity.IntegrationTest.Infrastructure;

public sealed class ApiError
{
    public EErrorCategory Category { get; set; }
    public string? Code { get; set; }
    public string? Message { get; set; }
}
