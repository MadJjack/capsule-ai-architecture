using CapsuleDemo.Api.Features.ProjectManagement.Contracts;
using CapsuleDemo.Api.Features.ProjectManagement.Domain;
using CapsuleDemo.Shared.Contracts.Events;
using CapsuleDemo.Shared.Contracts.Interfaces;
using MediatR;

namespace CapsuleDemo.Api.Features.ProjectManagement.Application;

/// <summary>
/// Handles project creation.
/// Authorization enforced by AuthorizationBehavior via [RequiresRole] on CreateProjectCommand.
/// Validation enforced by ValidationBehavior via CreateProjectValidator.
/// This handler contains only domain logic.
/// </summary>
public sealed class CreateProjectHandler(
    IProjectRepository repository,
    IEventPublisher publisher,
    ICurrentUser currentUser)
    : IRequestHandler<CreateProjectCommand, Guid>
{
    public async Task<Guid> Handle(CreateProjectCommand command, CancellationToken cancellationToken)
    {
        var project = Project.Create(command.Name, currentUser.UserId);

        await repository.AddAsync(project, cancellationToken);

        // Signal to other capsules — no direct coupling to TaskManagement
        await publisher.PublishAsync(new ProjectCreatedEvent(
            project.Id,
            project.Name,
            project.OwnerId,
            project.CreatedAt), cancellationToken);

        return project.Id;
    }
}

public sealed class GetProjectHandler(IProjectRepository repository)
    : IRequestHandler<GetProjectQuery, ProjectDto?>
{
    public async Task<ProjectDto?> Handle(GetProjectQuery query, CancellationToken cancellationToken)
    {
        var project = await repository.GetByIdAsync(query.Id, cancellationToken);
        return project is null ? null
            : new ProjectDto(project.Id, project.Name, project.OwnerId, project.CreatedAt);
    }
}
