using CapsuleDemo.Api.Features.TaskManagement.Domain;

namespace CapsuleDemo.Api.Features.TaskManagement.Contracts;

/// <summary>
/// Local contract for task persistence. Only referenced within this capsule.
/// </summary>
public interface ITaskRepository
{
    Task AddAsync(TaskItem task, CancellationToken ct = default);
    Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<TaskItem>> GetByProjectIdAsync(Guid projectId, CancellationToken ct = default);
}
