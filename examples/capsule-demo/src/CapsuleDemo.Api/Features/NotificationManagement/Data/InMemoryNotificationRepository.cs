using CapsuleDemo.Api.Features.NotificationManagement.Contracts;
using CapsuleDemo.Api.Features.NotificationManagement.Domain;
using System.Collections.Concurrent;

namespace CapsuleDemo.Api.Features.NotificationManagement.Data;

public sealed class InMemoryNotificationRepository : INotificationRepository
{
    private readonly ConcurrentDictionary<Guid, Notification> _byId = new();
    private readonly ConcurrentDictionary<string, Guid> _byCorrelationKey = new();

    public Task AddAsync(Notification notification, CancellationToken ct = default)
    {
        _byId[notification.Id] = notification;
        _byCorrelationKey[notification.CorrelationKey] = notification.Id;
        return Task.CompletedTask;
    }

    public Task<Notification?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_byId.TryGetValue(id, out var n) ? n : null);

    public Task<IReadOnlyList<Notification>> ListRecentAsync(int max, CancellationToken ct = default)
    {
        IReadOnlyList<Notification> results = _byId.Values
            .OrderByDescending(n => n.SentAt)
            .Take(max)
            .ToList();
        return Task.FromResult(results);
    }

    public Task<bool> ExistsForCorrelationKeyAsync(string correlationKey, CancellationToken ct = default) =>
        Task.FromResult(_byCorrelationKey.ContainsKey(correlationKey));
}
