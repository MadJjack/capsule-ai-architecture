using CapsuleDemo.Api.Features.ProjectManagement;
using CapsuleDemo.Api.Features.TaskManagement;
using FluentAssertions;
using NetArchTest.Rules;
using System.Reflection;
using Xunit;

namespace CapsuleDemo.Tests.Architecture;

/// <summary>
/// Verifies that capsule boundaries are respected at the type-dependency level.
/// TaskManagement must not reference any type from ProjectManagement.
/// All cross-capsule data must flow through Shared contracts.
/// </summary>
public sealed class BoundaryTests
{
    private static readonly Assembly ApiAssembly = typeof(ProjectManagementCapsule).Assembly;

    [Fact]
    public void TaskManagement_HasNoDependencyOn_ProjectManagement()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace("CapsuleDemo.Api.Features.TaskManagement")
            .ShouldNot()
            .HaveDependencyOn("CapsuleDemo.Api.Features.ProjectManagement")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: "TaskManagement must not reference ProjectManagement types directly. " +
                     "Cross-capsule data flows through CapsuleDemo.Shared.Contracts only. " +
                     "Failing types: " + string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void ProjectManagement_HasNoDependencyOn_TaskManagement()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace("CapsuleDemo.Api.Features.ProjectManagement")
            .ShouldNot()
            .HaveDependencyOn("CapsuleDemo.Api.Features.TaskManagement")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: "ProjectManagement must not reference TaskManagement types directly. " +
                     "Failing types: " + string.Join(", ", result.FailingTypeNames ?? []));
    }

    // ── NotificationManagement boundary checks ───────────────────────────────
    // Same rule: cross-capsule data flows only through CapsuleDemo.Shared.Contracts.

    [Fact]
    public void NotificationManagement_HasNoDependencyOn_ProjectManagement()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace("CapsuleDemo.Api.Features.NotificationManagement")
            .ShouldNot()
            .HaveDependencyOn("CapsuleDemo.Api.Features.ProjectManagement")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: "NotificationManagement must not reference ProjectManagement types directly. " +
                     "Failing types: " + string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void ProjectManagement_HasNoDependencyOn_NotificationManagement()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace("CapsuleDemo.Api.Features.ProjectManagement")
            .ShouldNot()
            .HaveDependencyOn("CapsuleDemo.Api.Features.NotificationManagement")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: "ProjectManagement must not reference NotificationManagement types directly. " +
                     "Failing types: " + string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void NotificationManagement_HasNoDependencyOn_TaskManagement()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace("CapsuleDemo.Api.Features.NotificationManagement")
            .ShouldNot()
            .HaveDependencyOn("CapsuleDemo.Api.Features.TaskManagement")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: "NotificationManagement must not reference TaskManagement types directly. " +
                     "Failing types: " + string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void TaskManagement_HasNoDependencyOn_NotificationManagement()
    {
        var result = Types.InAssembly(ApiAssembly)
            .That()
            .ResideInNamespace("CapsuleDemo.Api.Features.TaskManagement")
            .ShouldNot()
            .HaveDependencyOn("CapsuleDemo.Api.Features.NotificationManagement")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: "TaskManagement must not reference NotificationManagement types directly. " +
                     "Failing types: " + string.Join(", ", result.FailingTypeNames ?? []));
    }
}
