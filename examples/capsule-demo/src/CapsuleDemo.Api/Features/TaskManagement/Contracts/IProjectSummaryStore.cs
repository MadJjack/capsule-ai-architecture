using CapsuleDemo.Api.Features.TaskManagement.Domain;

namespace CapsuleDemo.Api.Features.TaskManagement.Contracts;

/// <summary>
/// Local contract for accessing the ProjectSummaryForTasks read model.
/// Populated by HandleProjectCreatedHandler; queried by CreateTaskHandler.
/// </summary>
public interface IProjectSummaryStore
{
    Task<bool> ExistsAsync(Guid projectId, CancellationToken ct = default);
    Task AddAsync(ProjectSummaryForTasks summary, CancellationToken ct = default);
    Task<ProjectSummaryForTasks?> GetByIdAsync(Guid projectId, CancellationToken ct = default);
}
