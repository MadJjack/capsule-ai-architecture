using CapsuleDemo.Api.Features.ProjectManagement.Application;
using Xunit;
using CapsuleDemo.Api.Features.ProjectManagement.Contracts;
using CapsuleDemo.Api.Features.ProjectManagement.Domain;
using CapsuleDemo.Shared.Contracts.Events;
using CapsuleDemo.Shared.Contracts.Interfaces;
using FluentAssertions;
using NSubstitute;

namespace CapsuleDemo.Tests.ProjectManagement;

public sealed class CreateProjectHandlerTests
{
    private readonly IProjectRepository _repository = Substitute.For<IProjectRepository>();
    private readonly IEventPublisher _publisher = Substitute.For<IEventPublisher>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    private CreateProjectHandler CreateSut()
    {
        _currentUser.UserId.Returns("user-1");
        return new CreateProjectHandler(_repository, _publisher, _currentUser);
    }

    [Fact]
    public async Task Handle_ValidCommand_ReturnsNonEmptyGuid()
    {
        var sut = CreateSut();

        var result = await sut.Handle(new CreateProjectCommand("Alpha Project"), CancellationToken.None);

        result.Should().NotBeEmpty();
    }

    [Fact]
    public async Task Handle_ValidCommand_PersistsProject()
    {
        var sut = CreateSut();

        await sut.Handle(new CreateProjectCommand("Beta Project"), CancellationToken.None);

        await _repository.Received(1).AddAsync(
            Arg.Is<Project>(p => p.Name == "Beta Project" && p.OwnerId == "user-1"),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ValidCommand_PublishesProjectCreatedEvent()
    {
        var sut = CreateSut();

        await sut.Handle(new CreateProjectCommand("Gamma Project"), CancellationToken.None);

        await _publisher.Received(1).PublishAsync(
            Arg.Is<ProjectCreatedEvent>(e => e.Name == "Gamma Project" && e.OwnerId == "user-1"),
            Arg.Any<CancellationToken>());
    }
}
