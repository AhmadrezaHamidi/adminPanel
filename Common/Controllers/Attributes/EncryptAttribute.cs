using Microsoft.AspNetCore.Mvc.Filters;

namespace OmidBank.Common.Controllers.Attributes;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class EncryptAttribute : ActionFilterAttribute
{
}
