namespace OmidBank.FacilityContracts.Api.Contracts;

/// <summary>فیلترهای صفحه، همان‌طور که از Query String می‌آیند.</summary>
public sealed record ContractFilter(
    string? FacilityType,
    string? BranchCode,
    string? NationalCode,
    string? Mobile,
    string? FacilityNumber,
    int? Page,
    int? PageSize);
