using CapsuleDemo.Api.Features.NotificationManagement.Api;
using CapsuleDemo.Api.Features.NotificationManagement.Application;
using CapsuleDemo.Api.Features.NotificationManagement.Contracts;
using CapsuleDemo.Api.Features.NotificationManagement.Data;
using CapsuleDemo.Shared.Contracts;
using CapsuleDemo.Shared.Contracts.Events;
using CapsuleDemo.Shared.Contracts.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace CapsuleDemo.Api.Features.NotificationManagement;

public static class NotificationManagementCapsule
{
    public static CapsuleManifest Manifest => new(
        Name: "NotificationManagement",
        Status: CapsuleStatus.Active,
        HttpRoutes: ["GET /notifications", "GET /notifications/{id}"],
        PublishedEvents: [typeof(NotificationSentEvent)],
        ConsumedEvents: [typeof(ProjectCreatedEvent), typeof(TaskCreatedEvent)]);

    public static IServiceCollection AddNotificationManagement(
        this IServiceCollection services,
        IConfiguration config)
    {
        if (Manifest.Status == CapsuleStatus.Disabled)
            return services;

        // Internal wiring
        services.AddSingleton<INotificationRepository, InMemoryNotificationRepository>();
        services.AddSingleton<INotificationSender, LogNotificationSender>();

        // Event consumers registered here in the consuming capsule — not in the host
        services.AddSingleton<IEventHandler<ProjectCreatedEvent>, HandleProjectCreatedHandler>();
        services.AddSingleton<IEventHandler<TaskCreatedEvent>, HandleTaskCreatedHandler>();

        // Register manifest for host discovery (GET /capsules)
        services.AddSingleton(Manifest);

        return services;
    }

    public static IEndpointRouteBuilder MapNotificationManagement(this IEndpointRouteBuilder app)
    {
        if (Manifest.Status == CapsuleStatus.Disabled)
            return app;

        app.MapNotificationEndpoints();
        return app;
    }
}
