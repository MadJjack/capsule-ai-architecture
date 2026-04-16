using CapsuleDemo.Shared.Infrastructure;
using MediatR;

namespace CapsuleDemo.Api.Features.TaskManagement.Application;

[RequiresRole("TaskManager")]
public record CreateTaskCommand(string Title, Guid ProjectId) : IRequest<Guid>;

public record GetTasksByProjectQuery(Guid ProjectId) : IRequest<IReadOnlyList<TaskDto>>;

public record TaskDto(Guid Id, string Title, Guid ProjectId, string AssigneeId, DateTimeOffset CreatedAt);
