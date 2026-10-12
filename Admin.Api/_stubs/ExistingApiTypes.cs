// stub: انواع موجود Admin.Api — فقط برای کامپایل (جزو تحویلی نیست)
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OmidBank.Common.Base.Shared;

namespace Microsoft.AspNetCore.Mvc
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public sealed class ApiVersionAttribute(string version) : Attribute { public string Version { get; } = version; }
}

namespace OmidBank.Common.Attribute
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class AnonymousAttribute : System.Attribute, IFilterMetadata { }
}
namespace OmidBank.Common.Attribute.V2 { public static class Placeholder { } }

namespace Admin.Api.Presentation.Attributes
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class AuthenticationUserAdminByCookieAttribute : Attribute, IFilterMetadata { }
}

namespace Admin.Api
{
    public class BaseRequest { public OmidBank.Common.Interface.RequestInfo RequestInfo { get; set; } = new(); }

    public abstract class BaseIdentityApplicationApi : ControllerBase
    {
        protected IMediator _mediator => HttpContext.RequestServices.GetService(typeof(IMediator)) as IMediator;
        protected BaseRequest _baseRequest { get; } = new();
        protected IActionResult BaseResult<T>(BaseMessageResponse<T> response) => Ok(response);
    }
}
