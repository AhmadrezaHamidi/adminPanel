using Microsoft.AspNetCore.Mvc;
using OmidBank.Common.Controllers;
using OmidBank.Common.Models.Read.Results;

namespace OmidBank.BackOffice.Identity.Endpoints.WebApi.Controllers.Common;

/// <summary>Shared controller base: one mapping from a <see cref="Result{T}"/> to an HTTP status.</summary>
[ApiController]
public abstract class BackOfficeIdentityController : BaseController
{
    protected IActionResult Respond<TData>(Result<TData> result) => result switch
    {
        { IsSuccess: true } => Ok(result),
        { Error.Category: EErrorCategory.NotFound } => NotFound(result),
        { Error.Category: EErrorCategory.Unauthorized } => Unauthorized(result),
        _ => BadRequest(result)
    };
}
