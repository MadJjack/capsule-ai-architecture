using CapsuleDemo.Api.Features.NotificationManagement.Application;
using CapsuleDemo.Api.Features.NotificationManagement.Data;
using CapsuleDemo.Api.Features.NotificationManagement.Domain;
using CapsuleDemo.Shared.Contracts.Events;
using CapsuleDemo.Shared.Contracts.Interfaces;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Xunit;

namespace CapsuleDemo.Tests.NotificationManagement;

public sealed class HandleProjectCreatedHandlerTests
{
    private readonly InMemoryNotificationRepository _repository = new();
    private readonly INotificationSender _sender = Substitute.For<INotificationSender>();
    private readonly IEventPublisher _eventPublisher = Substitute.For<IEventPublisher>();

    private HandleProjectCreatedHandler CreateSut() =>
        new(_repository, _sender, _eventPublisher,
            NullLogger<HandleProjectCreatedHandler>.Instance);

    [Fact]
    public async Task HandleAsync_NewProject_CreatesNotification()
    {
        var sut = CreateSut();
        var projectId = Guid.NewGuid();
        var @event = new ProjectCreatedEvent(projectId, "Launch Plan", "owner-1", DateTimeOffset.UtcNow);

        await sut.HandleAsync(@event);

        var stored = await _repository.ListRecentAsync(10);
        stored.Should().HaveCount(1);
        stored[0].Recipient.Should().Be("owner-1");
        stored[0].Channel.Should().Be("log");
        stored[0].Message.Should().Contain("Launch Plan");
        stored[0].CorrelationKey.Should().Be($"ProjectCreated:{projectId}");
    }

    [Fact]
    public async Task HandleAsync_NewProject_InvokesSenderAndPublishesNotificationSentEvent()
    {
        var sut = CreateSut();
        var projectId = Guid.NewGuid();
        var @event = new ProjectCreatedEvent(projectId, "Launch Plan", "owner-1", DateTimeOffset.UtcNow);

        await sut.HandleAsync(@event);

        await _sender.Received(1).SendAsync(Arg.Any<Notification>(), Arg.Any<CancellationToken>());
        await _eventPublisher.Received(1).PublishAsync(
            Arg.Is<NotificationSentEvent>(e =>
                e.Recipient == "owner-1" && e.Channel == "log"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_DuplicateEvent_IsIdempotent()
    {
        var sut = CreateSut();
        var projectId = Guid.NewGuid();
        var @event = new ProjectCreatedEvent(projectId, "Launch Plan", "owner-1", DateTimeOffset.UtcNow);

        // Deliver the same event twice (at-least-once delivery simulation)
        await sut.HandleAsync(@event);
        await sut.HandleAsync(@event);

        var stored = await _repository.ListRecentAsync(10);
        stored.Should().HaveCount(1, because: "the second delivery must be skipped via correlation key");

        // Sender and publisher must each have been invoked exactly once
        await _sender.Received(1).SendAsync(Arg.Any<Notification>(), Arg.Any<CancellationToken>());
        await _eventPublisher.Received(1).PublishAsync(
            Arg.Any<NotificationSentEvent>(), Arg.Any<CancellationToken>());
    }
}
