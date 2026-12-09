using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OmidBank.BackOffice.Identity.Core.Contracts.Services.PanelAccess.Response;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Security;

public sealed class RequireStepUpFilter(Microsoft.Extensions.Options.IOptions<Core.Contracts.Services.Authentication.Options.LoginOptions> options)
    : IAuthorizationFilter, Microsoft.AspNetCore.Mvc.Filters.IOrderedFilter
{
    public const string ErrorCode = "Session-StepUpRequired";

    public int Order => 1;

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (options.Value.StepUpMinutes <= 0)
            return;

        if (context.HttpContext.Items[HttpRequestContext.AccessItemKey] is PanelAccessResponse { StepUpExpiresInSeconds: > 0 })
            return;

        var body = Result<object>.Failure(EErrorCategory.Business, ErrorCode, "برای این کار رمز عبور خود را دوباره وارد کنید.");
        context.Result = new ObjectResult(body) { StatusCode = StatusCodes.Status403Forbidden };
    }
}
