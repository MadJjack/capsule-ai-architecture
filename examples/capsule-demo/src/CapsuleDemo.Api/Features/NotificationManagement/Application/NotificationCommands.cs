using MediatR;

namespace CapsuleDemo.Api.Features.NotificationManagement.Application;

// Read access is open in this demo — no [RequiresRole] on queries.
public record GetNotificationByIdQuery(Guid Id) : IRequest<NotificationDto?>;

public record ListNotificationsQuery(int Max = 50) : IRequest<IReadOnlyList<NotificationDto>>;

public record NotificationDto(
    Guid Id,
    string Recipient,
    string Channel,
    string Message,
    DateTimeOffset SentAt);
