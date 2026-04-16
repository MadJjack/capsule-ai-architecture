using CapsuleDemo.Api.Features.TaskManagement.Api;
using CapsuleDemo.Api.Features.TaskManagement.Application;
using CapsuleDemo.Api.Features.TaskManagement.Contracts;
using CapsuleDemo.Api.Features.TaskManagement.Data;
using CapsuleDemo.Api.Features.TaskManagement.Validation;
using CapsuleDemo.Shared.Contracts;
using CapsuleDemo.Shared.Contracts.Events;
using CapsuleDemo.Shared.Contracts.Interfaces;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CapsuleDemo.Api.Features.TaskManagement;

public static class TaskManagementCapsule
{
    public static CapsuleManifest Manifest => new(
        Name: "TaskManagement",
        Status: CapsuleStatus.Active,
        HttpRoutes: ["POST /tasks", "GET /tasks/by-project/{projectId}"],
        PublishedEvents: [typeof(TaskCreatedEvent)],
        ConsumedEvents: [typeof(ProjectCreatedEvent)]);

    public static IServiceCollection AddTaskManagement(
        this IServiceCollection services,
        IConfiguration config)
    {
        if (Manifest.Status == CapsuleStatus.Disabled)
            return services;

        // Internal wiring — nothing outside this capsule references these concrete types
        services.AddSingleton<ITaskRepository, InMemoryTaskRepository>();
        services.AddSingleton<IProjectSummaryStore, InMemoryProjectSummaryStore>();

        // Event consumer registered here in the consuming capsule — not in the host
        services.AddSingleton<IEventHandler<ProjectCreatedEvent>, HandleProjectCreatedHandler>();

        services.AddValidatorsFromAssemblyContaining<CreateTaskValidator>();

        // Register manifest for host discovery (GET /capsules)
        services.AddSingleton(Manifest);

        return services;
    }

    public static IEndpointRouteBuilder MapTaskManagement(this IEndpointRouteBuilder app)
    {
        if (Manifest.Status == CapsuleStatus.Disabled)
            return app;

        app.MapTaskEndpoints();
        return app;
    }
}
