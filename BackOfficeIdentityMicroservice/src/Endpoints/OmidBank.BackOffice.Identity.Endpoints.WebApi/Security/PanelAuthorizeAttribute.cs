using Microsoft.AspNetCore.Mvc;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

/// <summary>
/// A valid panel session, and every listed permission key. With no keys, any signed-in user passes, also one who
/// still has to change a temporary password («تغییر رمز من»).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class PanelAuthorizeAttribute : TypeFilterAttribute
{
    public PanelAuthorizeAttribute(params string[] keys) : base(typeof(PanelAuthorizationFilter))
    {
        Arguments = [keys];
    }
}
