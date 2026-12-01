using Microsoft.AspNetCore.Mvc.Filters;

namespace OmidBank.Common.Controllers.Attributes;

public class AppUserWithNewMobileNumberAttribute(AppAuthorization appAuthorization) : ActionFilterAttribute
{
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!await appAuthorization.ExecuteAuthorization(context, true, default))
            return;
        await next();
    }
}
