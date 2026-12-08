using System.Reflection;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using OmidBank.Common.Models.Read.Results;
using OmidBank.BackOffice.Identity.Resource.Globals.Errors;

namespace OmidBank.BackOffice.Identity.Core.ApplicationService.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private static readonly MethodInfo? FailureFactory = ResolveFailureFactory();

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next(cancellationToken);

        var context = new ValidationContext<TRequest>(request);
        var failures = (await Task.WhenAll(validators.Select(v => v.ValidateAsync(context, cancellationToken))))
            .SelectMany(result => result.Errors)
            .Where(failure => failure is not null)
            .ToList();

        if (failures.Count > 0)
            return Reject(failures);

        return await next(cancellationToken);
    }

    /// <summary>
    /// Handlers answer with <see cref="Result{T}"/>, so an invalid request becomes a failed result and reaches
    /// the caller as a bad request. Throwing here would leave the pipeline as a server error instead.
    /// </summary>
    private static TResponse Reject(List<ValidationFailure> failures)
    {
        if (FailureFactory is null)
            throw new ValidationException(failures);

        var validationErrors = failures
            .Select(failure => new ValidationError(failure.PropertyName, failure.ErrorMessage))
            .ToList();

        return (TResponse)FailureFactory.Invoke(
            null,
            [
                EErrorCategory.Validation,
                BackOfficeIdentityErrorCodes.RequestInvalid,
                BackOfficeIdentityErrorMessages.RequestInvalid,
                validationErrors
            ])!;
    }

    private static MethodInfo? ResolveFailureFactory()
    {
        var response = typeof(TResponse);
        if (!response.IsGenericType || response.GetGenericTypeDefinition() != typeof(Result<>))
            return null;

        return response.GetMethod(
            nameof(Result<object>.Failure),
            BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy,
            [
                typeof(EErrorCategory),
                typeof(string),
                typeof(string),
                typeof(IEnumerable<ValidationError>)
            ]);
    }
}
