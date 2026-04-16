using CapsuleDemo.Api.Features.ProjectManagement.Contracts;
using CapsuleDemo.Api.Features.ProjectManagement.Domain;

namespace CapsuleDemo.Api.Features.ProjectManagement.Data;

/// <summary>
/// In-memory repository for development and testing.
/// Swap for an EF Core implementation backed by a real database in production.
/// </summary>
public sealed class InMemoryProjectRepository : IProjectRepository
{
    private readonly Dictionary<Guid, Project> _store = new();

    public Task AddAsync(Project project, CancellationToken ct = default)
    {
        _store[project.Id] = project;
        return Task.CompletedTask;
    }

    public Task<Project?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        _store.TryGetValue(id, out var project);
        return Task.FromResult(project);
    }

    public Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken ct = default)
    {
        IReadOnlyList<Project> all = _store.Values.ToList();
        return Task.FromResult(all);
    }
}
