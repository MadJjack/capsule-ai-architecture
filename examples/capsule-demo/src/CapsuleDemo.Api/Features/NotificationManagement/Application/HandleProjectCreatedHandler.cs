using CapsuleDemo.Api.Features.NotificationManagement.Contracts;
using CapsuleDemo.Api.Features.NotificationManagement.Domain;
using CapsuleDemo.Shared.Contracts.Events;
using CapsuleDemo.Shared.Contracts.Interfaces;
using Microsoft.Extensions.Logging;

namespace CapsuleDemo.Api.Features.NotificationManagement.Application;

/// <summary>
/// Consumes ProjectCreatedEvent (published by ProjectManagement) and sends a
/// notification announcing the new project.
///
/// This is the second consumer of ProjectCreatedEvent — TaskManagement also
/// consumes it, independently. Adding this consumer required ZERO changes to
/// ProjectManagement, demonstrating §6 of the manifesto.
///
/// Idempotency: keyed on "ProjectCreated:{ProjectId}". A retried event whose
/// correlation key already has a notification is silently skipped.
/// </summary>
public sealed class HandleProjectCreatedHandler(
    INotificationRepository repository,
    INotificationSender sender,
    IEventPublisher eventPublisher,
    ILogger<HandleProjectCreatedHandler> logger)
    : IEventHandler<ProjectCreatedEvent>
{
    public async Task HandleAsync(ProjectCreatedEvent @event, CancellationToken ct = default)
    {
        var correlationKey = $"ProjectCreated:{@event.ProjectId}";

        if (await repository.ExistsForCorrelationKeyAsync(correlationKey, ct))
        {
            logger.LogDebug(
                "ProjectCreatedEvent for {ProjectId} already produced a notification — skipping.",
                @event.ProjectId);
            return;
        }

        var notification = Notification.Create(
            id: Guid.NewGuid(),
            recipient: @event.OwnerId,
            channel: "log",
            message: $"Project '{@event.Name}' was created.",
            correlationKey: correlationKey,
            sentAt: DateTimeOffset.UtcNow);

        await repository.AddAsync(notification, ct);
        await sender.SendAsync(notification, ct);

        await eventPublisher.PublishAsync(
            new NotificationSentEvent(
                NotificationId: notification.Id,
                Recipient: notification.Recipient,
                Channel: notification.Channel,
                OccurredAt: notification.SentAt),
            ct);
    }
}
