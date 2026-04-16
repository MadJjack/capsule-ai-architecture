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

public sealed class HandleTaskCreatedHandlerTests
{
    private readonly InMemoryNotificationRepository _repository = new();
    private readonly INotificationSender _sender = Substitute.For<INotificationSender>();
    private readonly IEventPublisher _eventPublisher = Substitute.For<IEventPublisher>();

    private HandleTaskCreatedHandler CreateSut() =>
        new(_repository, _sender, _eventPublisher,
            NullLogger<HandleTaskCreatedHandler>.Instance);

    [Fact]
    public async Task HandleAsync_NewTask_NotifiesAssignee()
    {
        var sut = CreateSut();
        var taskId = Guid.NewGuid();
        var @event = new TaskCreatedEvent(
            TaskId: taskId,
            ProjectId: Guid.NewGuid(),
            Title: "Write the case study",
            AssigneeId: "user-7",
            OccurredAt: DateTimeOffset.UtcNow);

        await sut.HandleAsync(@event);

        var stored = await _repository.ListRecentAsync(10);
        stored.Should().HaveCount(1);
        stored[0].Recipient.Should().Be("user-7");
        stored[0].Channel.Should().Be("log");
        stored[0].Message.Should().Contain("Write the case study");
        stored[0].CorrelationKey.Should().Be($"TaskCreated:{taskId}");
    }

    [Fact]
    public async Task HandleAsync_NewTask_PublishesNotificationSentEvent()
    {
        var sut = CreateSut();
        var @event = new TaskCreatedEvent(
            TaskId: Guid.NewGuid(),
            ProjectId: Guid.NewGuid(),
            Title: "Ship Phase 4",
            AssigneeId: "user-7",
            OccurredAt: DateTimeOffset.UtcNow);

        await sut.HandleAsync(@event);

        await _sender.Received(1).SendAsync(Arg.Any<Notification>(), Arg.Any<CancellationToken>());
        await _eventPublisher.Received(1).PublishAsync(
            Arg.Is<NotificationSentEvent>(e =>
                e.Recipient == "user-7" && e.Channel == "log"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_DuplicateEvent_IsIdempotent()
    {
        var sut = CreateSut();
        var @event = new TaskCreatedEvent(
            TaskId: Guid.NewGuid(),
            ProjectId: Guid.NewGuid(),
            Title: "Same task delivered twice",
            AssigneeId: "user-7",
            OccurredAt: DateTimeOffset.UtcNow);

        await sut.HandleAsync(@event);
        await sut.HandleAsync(@event);

        var stored = await _repository.ListRecentAsync(10);
        stored.Should().HaveCount(1, because: "the second delivery must be skipped via correlation key");

        await _sender.Received(1).SendAsync(Arg.Any<Notification>(), Arg.Any<CancellationToken>());
        await _eventPublisher.Received(1).PublishAsync(
            Arg.Any<NotificationSentEvent>(), Arg.Any<CancellationToken>());
    }
}
