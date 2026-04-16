using CapsuleDemo.Shared.Contracts.Interfaces;
using CapsuleDemo.Shared.Kernel;
using MediatR;

namespace CapsuleDemo.Shared.Infrastructure.Behaviors;

/// <summary>
/// Runs before every MediatR handler.
/// Reads [RequiresRole] attributes from the request type and enforces them against ICurrentUser.
/// Throws ForbiddenException if the current user lacks any required role.
/// Capsule handlers must NOT call _currentUser.IsInRole() directly — this behavior handles it.
/// </summary>
public sealed class AuthorizationBehavior<TRequest, TResponse>(ICurrentUser currentUser)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requiredRoles = request
            .GetType()
            .GetCustomAttributes(typeof(RequiresRoleAttribute), inherit: true)
            .Cast<RequiresRoleAttribute>()
            .Select(a => a.Role)
            .ToList();

        foreach (var role in requiredRoles)
        {
            if (!currentUser.IsInRole(role))
                throw new ForbiddenException($"Role '{role}' is required.");
        }

        return await next();
    }
}
