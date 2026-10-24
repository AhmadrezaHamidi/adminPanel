namespace FacilityManagement.Common.Authorization;

/// <summary>دامنهٔ دادهٔ کاربر پنل (از Role.AllowedScopeType).</summary>
public enum PanelScopeType : byte
{
    Global = 0,
    Branch = 1,
    Company = 2,
}
