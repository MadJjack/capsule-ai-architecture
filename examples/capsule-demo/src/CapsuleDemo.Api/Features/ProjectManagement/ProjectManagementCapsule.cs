using CapsuleDemo.Api.Features.ProjectManagement.Api;
using CapsuleDemo.Api.Features.ProjectManagement.Contracts;
using CapsuleDemo.Api.Features.ProjectManagement.Data;
using CapsuleDemo.Api.Features.ProjectManagement.Validation;
using CapsuleDemo.Shared.Contracts;
using CapsuleDemo.Shared.Contracts.Events;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CapsuleDemo.Api.Features.ProjectManagement;

public static class ProjectManagementCapsule
{
    public static CapsuleManifest Manifest => new(
        Name: "ProjectManagement",
        Status: CapsuleStatus.Active,
        HttpRoutes: ["POST /projects", "GET /projects/{id}"],
        PublishedEvents: [typeof(ProjectCreatedEvent)],
        ConsumedEvents: []);

    public static IServiceCollection AddProjectManagement(
        this IServiceCollection services,
        IConfiguration config)
    {
        if (Manifest.Status == CapsuleStatus.Disabled)
            return services;

        // Internal wiring — nothing outside this capsule references these concrete types
        services.AddSingleton<IProjectRepository, InMemoryProjectRepository>();
        services.AddValidatorsFromAssemblyContaining<CreateProjectValidator>();

        // Register manifest for host discovery (GET /capsules)
        services.AddSingleton(Manifest);

        return services;
    }

    public static IEndpointRouteBuilder MapProjectManagement(this IEndpointRouteBuilder app)
    {
        if (Manifest.Status == CapsuleStatus.Disabled)
            return app;

        app.MapProjectEndpoints();
        return app;
    }
}
