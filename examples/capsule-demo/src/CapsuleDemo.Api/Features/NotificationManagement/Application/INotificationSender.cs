using CapsuleDemo.Api.Features.NotificationManagement.Domain;

namespace CapsuleDemo.Api.Features.NotificationManagement.Application;

/// <summary>
/// Capsule-internal abstraction for actually delivering a notification.
/// LogNotificationSender writes to ILogger in this demo; production implementations
/// would be EmailNotificationSender, SmsNotificationSender, etc.
/// Keeps the event handler ignorant of the delivery mechanism.
/// </summary>
public interface INotificationSender
{
    Task SendAsync(Notification notification, CancellationToken ct = default);
}
