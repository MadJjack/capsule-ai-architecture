using CapsuleDemo.Api.Features.NotificationManagement.Application;
using CapsuleDemo.Api.Features.NotificationManagement.Data;
using CapsuleDemo.Api.Features.NotificationManagement.Domain;
using FluentAssertions;
using Xunit;

namespace CapsuleDemo.Tests.NotificationManagement;

public sealed class NotificationQueryHandlerTests
{
    private static Notification SeedNotification(string suffix, DateTimeOffset sentAt) =>
        Notification.Create(
            id: Guid.NewGuid(),
            recipient: $"user-{suffix}",
            channel: "log",
            message: $"Hello {suffix}",
            correlationKey: $"Test:{suffix}",
            sentAt: sentAt);

    [Fact]
    public async Task GetById_ExistingNotification_ReturnsDto()
    {
        var repo = new InMemoryNotificationRepository();
        var n = SeedNotification("a", DateTimeOffset.UtcNow);
        await repo.AddAsync(n);
        var sut = new GetNotificationByIdHandler(repo);

        var dto = await sut.Handle(new GetNotificationByIdQuery(n.Id), CancellationToken.None);

        dto.Should().NotBeNull();
        dto!.Id.Should().Be(n.Id);
        dto.Recipient.Should().Be("user-a");
        dto.Message.Should().Be("Hello a");
    }

    [Fact]
    public async Task GetById_UnknownNotification_ReturnsNull()
    {
        var repo = new InMemoryNotificationRepository();
        var sut = new GetNotificationByIdHandler(repo);

        var dto = await sut.Handle(new GetNotificationByIdQuery(Guid.NewGuid()), CancellationToken.None);

        dto.Should().BeNull();
    }

    [Fact]
    public async Task List_ReturnsNotifications_OrderedByMostRecentFirst()
    {
        var repo = new InMemoryNotificationRepository();
        var older = SeedNotification("old", DateTimeOffset.UtcNow.AddMinutes(-10));
        var newer = SeedNotification("new", DateTimeOffset.UtcNow);
        await repo.AddAsync(older);
        await repo.AddAsync(newer);
        var sut = new ListNotificationsHandler(repo);

        var dtos = await sut.Handle(new ListNotificationsQuery(50), CancellationToken.None);

        dtos.Should().HaveCount(2);
        dtos[0].Id.Should().Be(newer.Id);
        dtos[1].Id.Should().Be(older.Id);
    }
}
