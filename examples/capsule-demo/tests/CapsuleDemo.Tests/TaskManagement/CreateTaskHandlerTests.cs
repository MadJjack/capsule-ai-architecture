using CapsuleDemo.Api.Features.TaskManagement.Application;
using Xunit;
using CapsuleDemo.Api.Features.TaskManagement.Contracts;
using CapsuleDemo.Api.Features.TaskManagement.Domain;
using CapsuleDemo.Shared.Contracts.Events;
using CapsuleDemo.Shared.Contracts.Interfaces;
using FluentAssertions;
using NSubstitute;

namespace CapsuleDemo.Tests.TaskManagement;

public sealed class CreateTaskHandlerTests
{
    private readonly ITaskRepository _taskRepository = Substitute.For<ITaskRepository>();
    private readonly IProjectSummaryStore _projectSummaryStore = Substitute.For<IProjectSummaryStore>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly IEventPublisher _eventPublisher = Substitute.For<IEventPublisher>();

    private CreateTaskHandler CreateSut()
    {
        _currentUser.UserId.Returns("user-2");
        return new CreateTaskHandler(_taskRepository, _projectSummaryStore, _currentUser, _eventPublisher);
    }

    [Fact]
    public async Task Handle_KnownProject_ReturnsNonEmptyGuid()
    {
        var projectId = Guid.NewGuid();
        _projectSummaryStore.ExistsAsync(projectId, Arg.Any<CancellationToken>()).Returns(true);
        var sut = CreateSut();

        var result = await sut.Handle(new CreateTaskCommand("Write tests", projectId), CancellationToken.None);

        result.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Handle_KnownProject_PersistsTask()
    {
        var projectId = Guid.NewGuid();
        _projectSummaryStore.ExistsAsync(projectId, Arg.Any<CancellationToken>()).Returns(true);
        var sut = CreateSut();

        await sut.Handle(new CreateTaskCommand("Write tests", projectId), CancellationToken.None);

        await _taskRepository.Received(1).AddAsync(
            Arg.Is<TaskItem>(t => t.Title == "Write tests" && t.ProjectId == projectId),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnknownProject_ThrowsInvalidOperationException()
    {
        var projectId = Guid.NewGuid();
        _projectSummaryStore.ExistsAsync(projectId, Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        var act = () => sut.Handle(new CreateTaskCommand("Write tests", projectId), CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage($"*{projectId}*");
    }

    [Fact]
    public async Task Handle_UnknownProject_DoesNotPersistTask()
    {
        var projectId = Guid.NewGuid();
        _projectSummaryStore.ExistsAsync(projectId, Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        try { await sut.Handle(new CreateTaskCommand("Write tests", projectId), CancellationToken.None); }
        catch (InvalidOperationException) { /* expected */ }

        await _taskRepository.DidNotReceive().AddAsync(Arg.Any<TaskItem>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_KnownProject_PublishesTaskCreatedEvent()
    {
        var projectId = Guid.NewGuid();
        _projectSummaryStore.ExistsAsync(projectId, Arg.Any<CancellationToken>()).Returns(true);
        var sut = CreateSut();

        await sut.Handle(new CreateTaskCommand("Write tests", projectId), CancellationToken.None);

        await _eventPublisher.Received(1).PublishAsync(
            Arg.Is<TaskCreatedEvent>(e =>
                e.ProjectId == projectId &&
                e.Title == "Write tests" &&
                e.AssigneeId == "user-2" &&
                e.TaskId != Guid.Empty),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_UnknownProject_DoesNotPublishTaskCreatedEvent()
    {
        var projectId = Guid.NewGuid();
        _projectSummaryStore.ExistsAsync(projectId, Arg.Any<CancellationToken>()).Returns(false);
        var sut = CreateSut();

        try { await sut.Handle(new CreateTaskCommand("Write tests", projectId), CancellationToken.None); }
        catch (InvalidOperationException) { /* expected */ }

        await _eventPublisher.DidNotReceive().PublishAsync(
            Arg.Any<TaskCreatedEvent>(), Arg.Any<CancellationToken>());
    }
}
