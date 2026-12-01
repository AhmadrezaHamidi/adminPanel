using Microsoft.AspNetCore.Mvc.Filters;
using OmidBank.Common.Cache.Abstraction;
using OmidBank.Common.Cache.Constants;
using OmidBank.Common.Models.Read.Results;
using OmidBank.Common.Requests;

namespace OmidBank.Common.Controllers.Attributes;

public class UmAuthorizationAttribute(ICacheService cacheService, UnAuthorizeResponseHelper authorizeResponseHelper) : ActionFilterAttribute
{
    private BaseRequest _baseRequest = null!;
    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        _baseRequest = ((BaseController)context.Controller).BaseRequest;
        var getTosanToken = await cacheService.ReadAsync(string.Format(CacheKey.TosanUserSessionId, _baseRequest.RequestInfo.Token));
        if (getTosanToken is null)
        {
            var response = Result<object>.UnAuthorize();
            await authorizeResponseHelper.SendAsync(context, response, _baseRequest.RequestInfo, default);
            return;
        }

        _baseRequest.CurrentUser!.TosanToken = getTosanToken;
        await next();
    }
}
