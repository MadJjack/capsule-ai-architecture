using CapsuleDemo.Api.Features.TaskManagement.Contracts;
using CapsuleDemo.Api.Features.TaskManagement.Domain;
using System.Collections.Concurrent;

namespace CapsuleDemo.Api.Features.TaskManagement.Data;

public sealed class InMemoryProjectSummaryStore : IProjectSummaryStore
{
    private readonly ConcurrentDictionary<Guid, ProjectSummaryForTasks> _store = new();

    public Task<bool> ExistsAsync(Guid projectId, CancellationToken ct = default) =>
        Task.FromResult(_store.ContainsKey(projectId));

    public Task AddAsync(ProjectSummaryForTasks summary, CancellationToken ct = default)
    {
        _store[summary.ProjectId] = summary;
        return Task.CompletedTask;
    }

    public Task<ProjectSummaryForTasks?> GetByIdAsync(Guid projectId, CancellationToken ct = default) =>
        Task.FromResult(_store.TryGetValue(projectId, out var summary) ? summary : null);
}
