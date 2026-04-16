using CapsuleDemo.Api.Features.NotificationManagement.Contracts;
using CapsuleDemo.Api.Features.NotificationManagement.Domain;

namespace CapsuleDemo.Api.Features.NotificationManagement.Data;

/// <summary>
/// Stub repository — used while the capsule's manifest Status is Stub.
/// Reads return empty/null so the host stays bootable. Writes throw, because
/// no production code path should be storing notifications until the capsule
/// is promoted to Active in Phase 2.
/// </summary>
public sealed class StubNotificationRepository : INotificationRepository
{
    public Task AddAsync(Notification notification, CancellationToken ct = default) =>
        throw new InvalidOperationException(
            "NotificationManagement is currently a Stub. Promote the manifest to Active before writing notifications.");

    public Task<Notification?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult<Notification?>(null);

    public Task<IReadOnlyList<Notification>> ListRecentAsync(int max, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Notification>>([]);

    public Task<bool> ExistsForCorrelationKeyAsync(string correlationKey, CancellationToken ct = default) =>
        Task.FromResult(false);
}
