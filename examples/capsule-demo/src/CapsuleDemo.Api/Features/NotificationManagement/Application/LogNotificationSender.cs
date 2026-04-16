using CapsuleDemo.Api.Features.NotificationManagement.Domain;
using Microsoft.Extensions.Logging;

namespace CapsuleDemo.Api.Features.NotificationManagement.Application;

/// <summary>
/// Demo sender: logs the notification at Information level.
/// </summary>
public sealed class LogNotificationSender(ILogger<LogNotificationSender> logger) : INotificationSender
{
    public Task SendAsync(Notification notification, CancellationToken ct = default)
    {
        logger.LogInformation(
            "Notification {NotificationId} via {Channel} to {Recipient}: {Message}",
            notification.Id, notification.Channel, notification.Recipient, notification.Message);
        return Task.CompletedTask;
    }
}
