using CapsuleDemo.Shared.Infrastructure;
using MediatR;

namespace CapsuleDemo.Api.Features.ProjectManagement.Application;

[RequiresRole("ProjectManager")]
public record CreateProjectCommand(string Name) : IRequest<Guid>;

public record GetProjectQuery(Guid Id) : IRequest<ProjectDto?>;

public record ProjectDto(Guid Id, string Name, string OwnerId, DateTimeOffset CreatedAt);
