using Microsoft.AspNetCore.Mvc;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

/// <summary>
/// Sensitive admin action: besides <see cref="PanelAuthorizeAttribute"/> the session needs a fresh step-up
/// (POST Authentication/step-up, password re-entry). Without it: 403 with code <c>Session-StepUpRequired</c>.
/// Runs after PanelAuthorize (Order 1), so an unauthenticated request still gets 401.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireStepUpAttribute : TypeFilterAttribute
{
    public RequireStepUpAttribute() : base(typeof(RequireStepUpFilter))
    {
        Order = 1;
    }
}
