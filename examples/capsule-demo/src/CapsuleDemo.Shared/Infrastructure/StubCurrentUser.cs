using CapsuleDemo.Shared.Contracts.Interfaces;

namespace CapsuleDemo.Shared.Infrastructure;

/// <summary>
/// Stub ICurrentUser for development and testing.
/// Returns a hardcoded user with ProjectManager and TaskManager roles.
/// Replace with a real implementation backed by JWT / session claims in production.
/// </summary>
public sealed class StubCurrentUser : ICurrentUser
{
    public string UserId => "user-001";
    public string TenantId => "tenant-001";
    public IReadOnlyList<string> Roles => ["ProjectManager", "TaskManager"];
    public bool IsInRole(string role) => Roles.Contains(role);
}
