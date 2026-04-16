using CapsuleDemo.Api.Features.NotificationManagement.Contracts;
using CapsuleDemo.Api.Features.NotificationManagement.Domain;
using MediatR;

namespace CapsuleDemo.Api.Features.NotificationManagement.Application;

public sealed class GetNotificationByIdHandler(INotificationRepository repository)
    : IRequestHandler<GetNotificationByIdQuery, NotificationDto?>
{
    public async Task<NotificationDto?> Handle(GetNotificationByIdQuery query, CancellationToken ct)
    {
        var n = await repository.GetByIdAsync(query.Id, ct);
        return n is null ? null : NotificationMapping.ToDto(n);
    }
}

public sealed class ListNotificationsHandler(INotificationRepository repository)
    : IRequestHandler<ListNotificationsQuery, IReadOnlyList<NotificationDto>>
{
    public async Task<IReadOnlyList<NotificationDto>> Handle(ListNotificationsQuery query, CancellationToken ct)
    {
        var ns = await repository.ListRecentAsync(query.Max, ct);
        return ns.Select(NotificationMapping.ToDto).ToList();
    }
}

internal static class NotificationMapping
{
    public static NotificationDto ToDto(Notification n) =>
        new(n.Id, n.Recipient, n.Channel, n.Message, n.SentAt);
}
