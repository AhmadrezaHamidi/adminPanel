namespace OmidBank.FacilityContracts.Api.Contracts;

/// <summary>یک zip آماده برای stream: فهرست قراردادها و نام فایل خروجی.</summary>
public sealed record ContractArchive(IReadOnlyList<FacilityContract> Contracts, string FileName);
