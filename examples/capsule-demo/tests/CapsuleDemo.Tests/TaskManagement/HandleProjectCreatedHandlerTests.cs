using CapsuleDemo.Api.Features.TaskManagement.Application;
using Xunit;
using CapsuleDemo.Api.Features.TaskManagement.Data;
using CapsuleDemo.Api.Features.TaskManagement.Domain;
using CapsuleDemo.Shared.Contracts.Events;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;

namespace CapsuleDemo.Tests.TaskManagement;

public sealed class HandleProjectCreatedHandlerTests
{
    private HandleProjectCreatedHandler CreateSut(InMemoryProjectSummaryStore store) =>
        new(store, NullLogger<HandleProjectCreatedHandler>.Instance);

    [Fact]
    public async Task HandleAsync_NewProject_CreatesSummary()
    {
        var store = new InMemoryProjectSummaryStore();
        var sut = CreateSut(store);
        var projectId = Guid.NewGuid();
        var @event = new ProjectCreatedEvent(projectId, "My Project", "owner-1", DateTimeOffset.UtcNow);

        await sut.HandleAsync(@event);

        var summary = await store.GetByIdAsync(projectId);
        summary.Should().NotBeNull();
        summary!.ProjectId.Should().Be(projectId);
        summary.ProjectName.Should().Be("My Project");
    }

    [Fact]
    public async Task HandleAsync_DuplicateEvent_IsIdempotent()
    {
        var store = new InMemoryProjectSummaryStore();
        var sut = CreateSut(store);
        var projectId = Guid.NewGuid();
        var @event = new ProjectCreatedEvent(projectId, "My Project", "owner-1", DateTimeOffset.UtcNow);

        // Deliver the same event twice (at-least-once delivery simulation)
        await sut.HandleAsync(@event);
        await sut.HandleAsync(@event);

        // Only one summary should exist — no duplicate or exception
        var summary = await store.GetByIdAsync(projectId);
        summary.Should().NotBeNull();
        summary!.ProjectName.Should().Be("My Project");
    }
}
