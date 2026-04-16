using CapsuleDemo.Api.Features.NotificationManagement.Application;
using MediatR;

namespace CapsuleDemo.Api.Features.NotificationManagement.Api;

public static class NotificationEndpoints
{
    public static IEndpointRouteBuilder MapNotificationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/notifications");

        group.MapGet("/", async (IMediator mediator, CancellationToken ct, int max = 50) =>
        {
            var notifications = await mediator.Send(new ListNotificationsQuery(max), ct);
            return Results.Ok(notifications);
        });

        group.MapGet("/{id:guid}", async (Guid id, IMediator mediator, CancellationToken ct) =>
        {
            var notification = await mediator.Send(new GetNotificationByIdQuery(id), ct);
            return notification is null ? Results.NotFound() : Results.Ok(notification);
        });

        return app;
    }
}
