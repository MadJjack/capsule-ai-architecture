using CapsuleDemo.Api.Features.NotificationManagement.Domain;

namespace CapsuleDemo.Api.Features.NotificationManagement.Contracts;

/// <summary>
/// Local contract for notification persistence. Only referenced within this capsule.
/// ExistsForCorrelationKeyAsync supports idempotent event handling: a retried
/// event whose CorrelationKey already exists must be a no-op.
/// </summary>
public interface INotificationRepository
{
    Task AddAsync(Notification notification, CancellationToken ct = default);
    Task<Notification?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Notification>> ListRecentAsync(int max, CancellationToken ct = default);
    Task<bool> ExistsForCorrelationKeyAsync(string correlationKey, CancellationToken ct = default);
}
