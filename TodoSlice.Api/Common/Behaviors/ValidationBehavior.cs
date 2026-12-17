using System.Reflection;
using FluentValidation;
using MediatR;
using TodoSlice.Api.Common.Results;

namespace TodoSlice.Api.Common.Behaviors;

public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
    where TResponse : Result
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
        {
            return await next();
        }

        var context = new ValidationContext<TRequest>(request);

        var validationResults = await Task.WhenAll(
            validators.Select(v => v.ValidateAsync(context, cancellationToken)));

        var failures = validationResults
            .SelectMany(r => r.Errors)
            .Where(f => f is not null)
            .GroupBy(f => f.PropertyName)
            .ToDictionary(
                g => g.Key,
                g => g.Select(f => f.ErrorMessage).Distinct().ToArray());

        if (failures.Count == 0)
        {
            return await next();
        }

        var validationError = Error.Validation(
            "Validation.Error",
            "Se produjeron uno o más errores de validación.",
            failures);

        return CreateValidationResult(validationError);
    }

    private static TResponse CreateValidationResult(Error error)
    {
        if (typeof(TResponse) == typeof(Result))
        {
            return (TResponse)Result.Failure(error);
        }

        var validationFailureMethod = typeof(TResponse)
            .GetMethod(nameof(Result<object>.ValidationFailure), BindingFlags.Public | BindingFlags.Static);

        if (validationFailureMethod is not null)
        {
            return (TResponse)validationFailureMethod.Invoke(null, [error])!;
        }

        throw new InvalidOperationException(
            $"El tipo de respuesta '{typeof(TResponse).Name}' no es compatible con ValidationBehavior.");
    }
}
