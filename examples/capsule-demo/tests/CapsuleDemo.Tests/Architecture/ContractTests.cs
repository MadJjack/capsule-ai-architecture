using CapsuleDemo.Shared.Contracts.Events;
using FluentAssertions;
using Xunit;

namespace CapsuleDemo.Tests.Architecture;

/// <summary>
/// Verifies that shared event contracts have the expected shape.
/// Catches accidental breaking changes to cross-capsule event types.
/// </summary>
public sealed class ContractTests
{
    [Fact]
    public void ProjectCreatedEvent_IsRecord()
    {
        typeof(ProjectCreatedEvent).IsValueType.Should().BeFalse();
        // Records generate an Equals method based on value semantics;
        // checking for the compiler-generated EqualityContract property confirms it is a record.
        typeof(ProjectCreatedEvent).GetProperty("EqualityContract",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Should().NotBeNull(because: "ProjectCreatedEvent must be declared as a record");
    }

    [Fact]
    public void ProjectCreatedEvent_LivesInSharedContracts_NotInAFeatureCapsule()
    {
        typeof(ProjectCreatedEvent).Namespace
            .Should().StartWith("CapsuleDemo.Shared",
                because: "Events are cross-capsule contracts and must reside in Shared, " +
                         "never inside a feature capsule namespace.");
    }

    [Fact]
    public void ProjectCreatedEvent_HasRequiredProperties()
    {
        var props = typeof(ProjectCreatedEvent).GetProperties();
        var names = props.Select(p => p.Name).ToHashSet();

        names.Should().Contain("ProjectId");
        names.Should().Contain("Name");
        names.Should().Contain("OwnerId");
        names.Should().Contain("OccurredAt");
    }

    [Fact]
    public void ProjectCreatedEvent_ProjectId_IsGuid()
    {
        var prop = typeof(ProjectCreatedEvent).GetProperty("ProjectId");
        prop!.PropertyType.Should().Be(typeof(Guid));
    }

    [Fact]
    public void ProjectCreatedEvent_OccurredAt_IsDateTimeOffset()
    {
        var prop = typeof(ProjectCreatedEvent).GetProperty("OccurredAt");
        prop!.PropertyType.Should().Be(typeof(DateTimeOffset));
    }

    // ── NotificationSentEvent ────────────────────────────────────────────────
    // Published by NotificationManagement after each notification is dispatched.
    // No consumers in this demo yet — defined here so future consumers depend on
    // a stable contract from day one.

    [Fact]
    public void NotificationSentEvent_IsRecord()
    {
        typeof(NotificationSentEvent).IsValueType.Should().BeFalse();
        typeof(NotificationSentEvent).GetProperty("EqualityContract",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Should().NotBeNull(because: "NotificationSentEvent must be declared as a record");
    }

    [Fact]
    public void NotificationSentEvent_LivesInSharedContracts_NotInAFeatureCapsule()
    {
        typeof(NotificationSentEvent).Namespace
            .Should().StartWith("CapsuleDemo.Shared",
                because: "Events are cross-capsule contracts and must reside in Shared, " +
                         "never inside a feature capsule namespace.");
    }

    [Fact]
    public void NotificationSentEvent_HasRequiredProperties()
    {
        var names = typeof(NotificationSentEvent).GetProperties().Select(p => p.Name).ToHashSet();

        names.Should().Contain("NotificationId");
        names.Should().Contain("Recipient");
        names.Should().Contain("Channel");
        names.Should().Contain("OccurredAt");
    }

    [Fact]
    public void NotificationSentEvent_NotificationId_IsGuid()
    {
        var prop = typeof(NotificationSentEvent).GetProperty("NotificationId");
        prop!.PropertyType.Should().Be(typeof(Guid));
    }

    [Fact]
    public void NotificationSentEvent_OccurredAt_IsDateTimeOffset()
    {
        var prop = typeof(NotificationSentEvent).GetProperty("OccurredAt");
        prop!.PropertyType.Should().Be(typeof(DateTimeOffset));
    }

    // ── TaskCreatedEvent ─────────────────────────────────────────────────────
    // Published by TaskManagement when a task is created. Consumed by
    // NotificationManagement in Phase 4.

    [Fact]
    public void TaskCreatedEvent_IsRecord()
    {
        typeof(TaskCreatedEvent).IsValueType.Should().BeFalse();
        typeof(TaskCreatedEvent).GetProperty("EqualityContract",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .Should().NotBeNull(because: "TaskCreatedEvent must be declared as a record");
    }

    [Fact]
    public void TaskCreatedEvent_LivesInSharedContracts_NotInAFeatureCapsule()
    {
        typeof(TaskCreatedEvent).Namespace
            .Should().StartWith("CapsuleDemo.Shared",
                because: "Events are cross-capsule contracts and must reside in Shared, " +
                         "never inside a feature capsule namespace.");
    }

    [Fact]
    public void TaskCreatedEvent_HasRequiredProperties()
    {
        var names = typeof(TaskCreatedEvent).GetProperties().Select(p => p.Name).ToHashSet();

        names.Should().Contain("TaskId");
        names.Should().Contain("ProjectId");
        names.Should().Contain("Title");
        names.Should().Contain("AssigneeId");
        names.Should().Contain("OccurredAt");
    }

    [Fact]
    public void TaskCreatedEvent_TaskId_IsGuid()
    {
        var prop = typeof(TaskCreatedEvent).GetProperty("TaskId");
        prop!.PropertyType.Should().Be(typeof(Guid));
    }

    [Fact]
    public void TaskCreatedEvent_OccurredAt_IsDateTimeOffset()
    {
        var prop = typeof(TaskCreatedEvent).GetProperty("OccurredAt");
        prop!.PropertyType.Should().Be(typeof(DateTimeOffset));
    }
}
