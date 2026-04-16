namespace CapsuleDemo.Shared.Infrastructure;

/// <summary>
/// Marks a role requirement on a MediatR request.
/// AuthorizationBehavior reads this attribute and enforces it before the handler runs.
/// Capsule handlers declare [RequiresRole("...")] instead of calling _currentUser.IsInRole() directly.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public sealed class RequiresRoleAttribute : Attribute
{
    public string Role { get; }
    public RequiresRoleAttribute(string role) => Role = role;
}
