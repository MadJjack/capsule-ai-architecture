using CapsuleDemo.Api.Features.TaskManagement.Contracts;
using CapsuleDemo.Api.Features.TaskManagement.Domain;
using System.Collections.Concurrent;

namespace CapsuleDemo.Api.Features.TaskManagement.Data;

public sealed class InMemoryTaskRepository : ITaskRepository
{
    private readonly ConcurrentDictionary<Guid, TaskItem> _store = new();

    public Task AddAsync(TaskItem task, CancellationToken ct = default)
    {
        _store[task.Id] = task;
        return Task.CompletedTask;
    }

    public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_store.TryGetValue(id, out var task) ? task : null);

    public Task<IReadOnlyList<TaskItem>> GetByProjectIdAsync(Guid projectId, CancellationToken ct = default)
    {
        IReadOnlyList<TaskItem> results = _store.Values
            .Where(t => t.ProjectId == projectId)
            .ToList();
        return Task.FromResult(results);
    }
}
