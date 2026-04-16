using CapsuleDemo.Api.Features.TaskManagement.Application;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CapsuleDemo.Api.Features.TaskManagement.Api;

public static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/tasks");

        group.MapPost("/", async (
            [FromBody] CreateTaskRequest request,
            IMediator mediator,
            CancellationToken ct) =>
        {
            var id = await mediator.Send(new CreateTaskCommand(request.Title, request.ProjectId), ct);
            return Results.Created($"/tasks/{id}", new { taskId = id });
        });

        group.MapGet("/by-project/{projectId:guid}", async (
            Guid projectId,
            IMediator mediator,
            CancellationToken ct) =>
        {
            var tasks = await mediator.Send(new GetTasksByProjectQuery(projectId), ct);
            return Results.Ok(tasks);
        });

        return app;
    }
}

public record CreateTaskRequest(string Title, Guid ProjectId);
