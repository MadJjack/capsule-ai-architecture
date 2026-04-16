using CapsuleDemo.Api.Features.TaskManagement.Contracts;
using CapsuleDemo.Api.Features.TaskManagement.Domain;
using CapsuleDemo.Shared.Contracts.Events;
using CapsuleDemo.Shared.Contracts.Interfaces;
using Microsoft.Extensions.Logging;

namespace CapsuleDemo.Api.Features.TaskManagement.Application;

/// <summary>
/// Consumes ProjectCreatedEvent (published by ProjectManagement) and builds
/// the local ProjectSummaryForTasks read model.
///
/// Idempotency: if the project summary already exists the event is silently skipped —
/// safe to replay under at-least-once delivery.
/// </summary>
public sealed class HandleProjectCreatedHandler(
    IProjectSummaryStore store,
    ILogger<HandleProjectCreatedHandler> logger)
    : IEventHandler<ProjectCreatedEvent>
{
    public async Task HandleAsync(ProjectCreatedEvent @event, CancellationToken ct = default)
    {
        // Idempotency guard — event may be delivered more than once
        var alreadyExists = await store.ExistsAsync(@event.ProjectId, ct);
        if (alreadyExists)
        {
            logger.LogDebug(
                "ProjectCreatedEvent for {ProjectId} already processed — skipping.",
                @event.ProjectId);
            return;
        }

        var summary = ProjectSummaryForTasks.Create(@event.ProjectId, @event.Name);
        await store.AddAsync(summary, ct);

        logger.LogInformation(
            "Project summary created for {ProjectId} ({ProjectName}).",
            @event.ProjectId, @event.Name);
    }
}
