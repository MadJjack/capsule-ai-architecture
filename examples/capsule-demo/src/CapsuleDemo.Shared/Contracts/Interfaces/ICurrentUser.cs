namespace CapsuleDemo.Shared.Contracts.Interfaces;

/// <summary>
/// Ambient host service providing the identity of the currently authenticated user.
/// Implemented by the host infrastructure and injected into all capsule handlers.
/// Capsules never implement this interface.
/// </summary>
public interface ICurrentUser
{
    string UserId { get; }
    string TenantId { get; }
    IReadOnlyList<string> Roles { get; }
    bool IsInRole(string role);
}
