namespace FacilityService.Domain.Events.BasicInfo;

public sealed record SchemeSettingsSnapshot(int MaxPlansPerCompany, decimal QardHasanRate, int ContractDurationMonths, int Plans);

public sealed record SchemeSettingsChanged(int SchemeId, SchemeSettingsSnapshot Before, SchemeSettingsSnapshot After,
    Registrar By, DateTime At) : DomainEvent;

public sealed record ReasonCreated(string Title, Registrar By, DateTime At) : DomainEvent;

public sealed record ReasonUpdated(int ReasonId, string TitleBefore, string Title, bool IsActive, Registrar By, DateTime At) : DomainEvent;

public sealed record ReasonDeactivated(int ReasonId, string Title, Registrar By, DateTime At) : DomainEvent;
