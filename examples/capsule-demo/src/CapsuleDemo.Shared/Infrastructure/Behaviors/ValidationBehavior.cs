using FluentValidation;
using MediatR;

namespace CapsuleDemo.Shared.Infrastructure.Behaviors;

/// <summary>
/// Runs before every MediatR handler.
/// Discovers all IValidator&lt;TRequest&gt; implementations for the request type,
/// runs them, and throws ValidationException if any fail.
/// Capsule validators (FluentValidation AbstractValidator subclasses) are auto-discovered
/// via DI — no manual wiring needed in handlers.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!validators.Any())
            return await next();

        var context = new ValidationContext<TRequest>(request);

        var failures = validators
            .Select(v => v.Validate(context))
            .SelectMany(r => r.Errors)
            .Where(f => f != null)
            .ToList();

        if (failures.Count > 0)
            throw new ValidationException(failures);

        return await next();
    }
}
