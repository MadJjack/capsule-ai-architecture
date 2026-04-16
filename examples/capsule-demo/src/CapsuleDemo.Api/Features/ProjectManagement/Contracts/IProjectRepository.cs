using CapsuleDemo.Api.Features.ProjectManagement.Domain;

namespace CapsuleDemo.Api.Features.ProjectManagement.Contracts;

/// <summary>
/// Internal contract — used only within ProjectManagement.
/// Nothing outside this capsule references this interface.
/// </summary>
public interface IProjectRepository
{
    Task AddAsync(Project project, CancellationToken ct = default);
    Task<Project?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken ct = default);
}
