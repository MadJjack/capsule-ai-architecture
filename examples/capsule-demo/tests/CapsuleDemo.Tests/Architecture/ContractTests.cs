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
}
