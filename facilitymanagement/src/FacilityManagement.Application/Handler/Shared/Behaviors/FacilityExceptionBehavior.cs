using MediatR;
using Microsoft.EntityFrameworkCore;
using static OmidBank.Common.Enums;

namespace FacilityManagement.Application.Handler.Shared;

/// <summary>
/// FacilityDomainException و خطای همزمانی EF را به BaseMessageResponse با کد مناسب تبدیل می‌کند
/// تا Handlerها با throw قاعده را اعلام کنند. ثبت در DependencyInjection.AddApplicationService.
/// </summary>
public sealed class FacilityExceptionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        try
        {
            return await next();
        }
        catch (FacilityDomainException ex) when (IsMessageResponse)
        {
            return Fail(FacilityStatus.ToCode(ex.StatusCode), ex.Message);
        }
        catch (DbUpdateConcurrencyException) when (IsMessageResponse)
        {
            return Fail(FacilityStatus.ToCode(409), FacilityDomainException.Conflict().Message);
        }
    }

    private static readonly bool IsMessageResponse =
        typeof(TResponse).IsGenericType && typeof(TResponse).GetGenericTypeDefinition() == typeof(BaseMessageResponse<>);

    /// <summary>پاسخ خطا با همان نوع پاسخ Handler (BaseMessageResponse&lt;T&gt;)؛ Data خالی.</summary>
    private static TResponse Fail(EResponseStatusCode code, string message)
    {
        var response = Activator.CreateInstance(typeof(TResponse))!;
        Set(response, "StatusCode", code);
        Set(response, "IsSuccess", false);
        Set(response, "Message", message);
        return (TResponse)response;
    }

    private static void Set(object target, string name, object value)
    {
        var property = target.GetType().GetProperty(name);
        if (property != null && property.CanWrite) property.SetValue(target, value);
    }
}
