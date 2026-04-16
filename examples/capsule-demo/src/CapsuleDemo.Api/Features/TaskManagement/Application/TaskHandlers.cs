using CapsuleDemo.Api.Features.TaskManagement.Contracts;
using CapsuleDemo.Api.Features.TaskManagement.Domain;
using CapsuleDemo.Shared.Contracts.Events;
using CapsuleDemo.Shared.Contracts.Interfaces;
using MediatR;

namespace CapsuleDemo.Api.Features.TaskManagement.Application;

/// <summary>
/// Handles task creation.
/// Authorization enforced by AuthorizationBehavior via [RequiresRole] on CreateTaskCommand.
/// Validation enforced by ValidationBehavior via CreateTaskValidator.
/// Reads project existence from the local ProjectSummaryForTasks read model —
/// never queries ProjectManagement directly.
/// Publishes TaskCreatedEvent on success — fire-and-forget via the in-process
/// publisher; consumers (NotificationManagement) react asynchronously and
/// independently. A handler failure does NOT roll back task creation.
/// </summary>
public sealed class CreateTaskHandler(
    ITaskRepository taskRepository,
    IProjectSummaryStore projectSummaryStore,
    ICurrentUser currentUser,
    IEventPublisher eventPublisher)
    : IRequestHandler<CreateTaskCommand, Guid>
{
    public async Task<Guid> Handle(CreateTaskCommand command, CancellationToken cancellationToken)
    {
        // Validate that the project is known to this capsule via local read model
        var projectExists = await projectSummaryStore.ExistsAsync(command.ProjectId, cancellationToken);
        if (!projectExists)
            throw new InvalidOperationException($"Project {command.ProjectId} is not known to TaskManagement.");

        var task = TaskItem.Create(command.Title, command.ProjectId, currentUser.UserId);
        await taskRepository.AddAsync(task, cancellationToken);

        await eventPublisher.PublishAsync(
            new TaskCreatedEvent(
                TaskId: task.Id,
                ProjectId: task.ProjectId,
                Title: task.Title,
                AssigneeId: task.AssigneeId,
                OccurredAt: task.CreatedAt),
            cancellationToken);

        return task.Id;
    }
}

public sealed class GetTasksByProjectHandler(ITaskRepository taskRepository)
    : IRequestHandler<GetTasksByProjectQuery, IReadOnlyList<TaskDto>>
{
    public async Task<IReadOnlyList<TaskDto>> Handle(
        GetTasksByProjectQuery query, CancellationToken cancellationToken)
    {
        var tasks = await taskRepository.GetByProjectIdAsync(query.ProjectId, cancellationToken);
        return tasks.Select(t => new TaskDto(t.Id, t.Title, t.ProjectId, t.AssigneeId, t.CreatedAt))
                    .ToList();
    }
}
