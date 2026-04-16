using CapsuleDemo.Api.Features.NotificationManagement.Contracts;
using CapsuleDemo.Api.Features.NotificationManagement.Domain;
using CapsuleDemo.Shared.Contracts.Events;
using CapsuleDemo.Shared.Contracts.Interfaces;
using Microsoft.Extensions.Logging;

namespace CapsuleDemo.Api.Features.NotificationManagement.Application;

/// <summary>
/// Consumes TaskCreatedEvent (published by TaskManagement) and notifies the
/// task's assignee that they have a new task.
///
/// Idempotency: keyed on "TaskCreated:{TaskId}" — at-least-once delivery safe.
/// </summary>
public sealed class HandleTaskCreatedHandler(
    INotificationRepository repository,
    INotificationSender sender,
    IEventPublisher eventPublisher,
    ILogger<HandleTaskCreatedHandler> logger)
    : IEventHandler<TaskCreatedEvent>
{
    public async Task HandleAsync(TaskCreatedEvent @event, CancellationToken ct = default)
    {
        var correlationKey = $"TaskCreated:{@event.TaskId}";

        if (await repository.ExistsForCorrelationKeyAsync(correlationKey, ct))
        {
            logger.LogDebug(
                "TaskCreatedEvent for {TaskId} already produced a notification — skipping.",
                @event.TaskId);
            return;
        }

        var notification = Notification.Create(
            id: Guid.NewGuid(),
            recipient: @event.AssigneeId,
            channel: "log",
            message: $"You have a new task: '{@event.Title}'.",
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
