using MediatR;
using Microsoft.Extensions.DependencyInjection;
using OmidBank.Common.Requests;
using Microsoft.AspNetCore.Mvc;

namespace OmidBank.Common.Controllers;

public class BaseController : Controller
{
    public BaseRequest BaseRequest { get; set; } = new();
    protected IMediator Mediator => HttpContext.RequestServices.GetRequiredService<IMediator>();
}
