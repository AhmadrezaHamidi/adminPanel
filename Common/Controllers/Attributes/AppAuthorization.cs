using Microsoft.AspNetCore.Mvc.Filters;
using OmidBank.Common.Helper;
using OmidBank.Common.Identity;
using OmidBank.Common.Models.Read.Results;
using OmidBank.Common.Requests;

namespace OmidBank.Common.Controllers.Attributes;

public class AppAuthorization(IUserAuthenticator userAuthenticator, UnAuthorizeResponseHelper authorizeResponseHelper)
{
    private BaseRequest _baseRequest = null!;

    public async Task<bool> ExecuteAuthorization(ActionExecutingContext context, bool isNewUserWithMobileNumber, CancellationToken ct)
    {
        _baseRequest = ((BaseController)context.Controller).BaseRequest;
        _baseRequest.RequestInfo = CommonHelper.GetRequestHeaders(context.HttpContext);
        var authenticateResponse = await AuthenticateAsync(_baseRequest.RequestInfo.Token, _baseRequest.RequestInfo.MobileNumber, isNewUserWithMobileNumber, ct);

        if (!authenticateResponse.IsSuccess)
        {
            await authorizeResponseHelper.SendAsync(context, authenticateResponse, _baseRequest.RequestInfo, ct);
            return false;
        }

        if (authenticateResponse.Data is not null)
            _baseRequest.CurrentUser = authenticateResponse.Data;
        return true;
    }

    protected virtual Task<Result<CurrentUserModel>> AuthenticateAsync(
        string activeToken,
        string mobileNumber,
        bool isNewUserWithMobileNumber,
        CancellationToken ct) =>
        userAuthenticator.AuthenticateAsync(mobileNumber, activeToken, isNewUserWithMobileNumber, ct);
}
