using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using OmidBank.Common.Requests;

namespace OmidBank.IdentityAdmin.Endpoints.Host.IoC;

/// <summary>
/// CurrentUser and RequestInfo are filled by the authorization filters after model validation.
/// They stay off the JSON contract and must not fail <c>[ApiController]</c> as missing body fields.
/// </summary>
internal sealed class BaseRequestValidationSuppressor : IValidationMetadataProvider
{
    public void CreateValidationMetadata(ValidationMetadataProviderContext context)
    {
        if (context.Key.ContainerType is null || !typeof(BaseRequest).IsAssignableFrom(context.Key.ContainerType))
            return;

        if (context.Key.Name is not ("RequestInfo" or "CurrentUser" or "IsLogin"))
            return;

        context.ValidationMetadata.IsRequired = false;
        context.ValidationMetadata.ValidatorMetadata.Clear();
    }
}
