using CapsuleDemo.Api.Features.NotificationManagement.Contracts;
using CapsuleDemo.Api.Features.NotificationManagement.Data;
using CapsuleDemo.Shared.Contracts;
using CapsuleDemo.Shared.Contracts.Events;
using Microsoft.Extensions.DependencyInjection;

namespace CapsuleDemo.Api.Features.NotificationManagement;

public static class NotificationManagementCapsule
{
    public static CapsuleManifest Manifest => new(
        Name: "NotificationManagement",
        Status: CapsuleStatus.Stub,
        HttpRoutes: [],
        PublishedEvents: [typeof(NotificationSentEvent)],
        ConsumedEvents: []);

    public static IServiceCollection AddNotificationManagement(
        this IServiceCollection services,
        IConfiguration config)
    {
        if (Manifest.Status == CapsuleStatus.Disabled)
            return services;

        // Stub status: register the manifest for discovery, plus a stub repository
        // so anything resolving INotificationRepository fails fast on writes.
        // No event consumers, no validators, no endpoints — those land in Phase 2+.
        services.AddSingleton<INotificationRepository, StubNotificationRepository>();
        services.AddSingleton(Manifest);

        return services;
    }

    public static IEndpointRouteBuilder MapNotificationManagement(this IEndpointRouteBuilder app)
    {
        if (Manifest.Status == CapsuleStatus.Disabled)
            return app;

        // Stub status: no endpoints to map yet.
        return app;
    }
}
