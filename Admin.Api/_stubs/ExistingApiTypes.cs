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
    /// <summary>stub توسعه: توکن کوکی را در RequestInfo می‌گذارد (همان کار Attribute واقعی پروژه).</summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class AuthenticationUserAdminByCookieAttribute : Attribute, IActionFilter
    {
        public void OnActionExecuting(ActionExecutingContext context)
        {
            if (context.Controller is Admin.Api.BaseIdentityApplicationApi api)
                api.CurrentRequest.RequestInfo.Token = context.HttpContext.Request.Cookies[OmidBank.Common.Cookie.CookieKey.Token];
        }

        public void OnActionExecuted(ActionExecutedContext context) { }
    }
}

namespace Admin.Api
{
    public class BaseRequest { public OmidBank.Common.Interface.RequestInfo RequestInfo { get; set; } = new(); }

    public abstract class BaseIdentityApplicationApi : ControllerBase
    {
        protected IMediator _mediator => HttpContext.RequestServices.GetService(typeof(IMediator)) as IMediator;
        protected BaseRequest _baseRequest { get; } = new();
        public BaseRequest CurrentRequest => _baseRequest;
        protected IActionResult BaseResult<T>(BaseMessageResponse<T> response) => Ok(response);
    }
}
