using Microsoft.AspNetCore.Mvc.Filters;

namespace OmidBank.Common.Controllers.Attributes;

public class AppAuthorizationAttribute(AppAuthorization appAuthorization) : ActionFilterAttribute
{
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!await appAuthorization.ExecuteAuthorization(context, false, default))
            return;
        await next();
    }
}
