namespace OmidBank.FacilityContracts.Api.Contracts;

public sealed record ContractPage(IReadOnlyList<FacilityContract> Items, int Total, int Page, int PageSize);
