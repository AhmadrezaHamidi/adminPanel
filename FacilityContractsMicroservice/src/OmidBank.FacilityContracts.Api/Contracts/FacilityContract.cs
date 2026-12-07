namespace OmidBank.FacilityContracts.Api.Contracts;

/// <summary>یک قرارداد تسهیلات یک نفر، همان‌طور که سامانهٔ صادرکنندهٔ قرارداد برمی‌گرداند.</summary>
public sealed record FacilityContract(
    string Id,
    string NationalCode,
    string Mobile,
    string FirstName,
    string LastName,
    string FacilityNumber,
    string FacilityTypeCode,
    string FacilityTypeTitle,
    string BranchCode,
    string BranchName,
    decimal Amount,
    string ContractNumber,
    long? FileSize);
