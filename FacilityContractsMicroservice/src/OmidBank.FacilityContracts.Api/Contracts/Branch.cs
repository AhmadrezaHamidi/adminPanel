namespace OmidBank.FacilityContracts.Api.Contracts;

/// <summary>شعبه برای فیلتر؛ در صفحه «کد + نام» نمایش داده می‌شود (مثلاً «001 شعبه مرکزی»).</summary>
public sealed record Branch(string Code, string Name)
{
    public string Display => $"{Code} {Name}";
}
