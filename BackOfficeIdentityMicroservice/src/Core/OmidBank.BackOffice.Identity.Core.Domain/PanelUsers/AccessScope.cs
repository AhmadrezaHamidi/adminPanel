using OmidBank.BackOffice.Identity.Core.Domain.Roles;

namespace OmidBank.BackOffice.Identity.Core.Domain.PanelUsers;

/// <summary>
/// محدوده داده‌ای که کاربر می‌بیند: <see cref="ERoleScope.Global"/> (همه چیز، بدون شناسه)، یک شعبه
/// (<see cref="ScopeId"/> = کد شعبه) یا یک شرکت (<see cref="ScopeId"/> = شناسه شرکت در Facility).
/// </summary>
public sealed record AccessScope(ERoleScope Type, string? ScopeId)
{
    /// <summary>دسترسی سراسری؛ بدون شناسه.</summary>
    public static readonly AccessScope Global = new(ERoleScope.Global, null);
}
