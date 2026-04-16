using CapsuleDemo.Api.Features.ProjectManagement.Application;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CapsuleDemo.Api.Features.ProjectManagement.Api;

public static class ProjectEndpoints
{
    public static IEndpointRouteBuilder MapProjectEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/projects");

        group.MapPost("/", async (
            [FromBody] CreateProjectRequest request,
            IMediator mediator,
            CancellationToken ct) =>
        {
            var id = await mediator.Send(new CreateProjectCommand(request.Name), ct);
            return Results.Created($"/projects/{id}", new { projectId = id });
        });

        group.MapGet("/{id:guid}", async (
            Guid id,
            IMediator mediator,
            CancellationToken ct) =>
        {
            var project = await mediator.Send(new GetProjectQuery(id), ct);
            return project is null ? Results.NotFound() : Results.Ok(project);
        });

        return app;
    }
}

public record CreateProjectRequest(string Name);
