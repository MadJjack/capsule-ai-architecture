namespace CapsuleDemo.Shared.Kernel;

/// <summary>
/// Thrown when the current user does not have the required role.
/// Handled globally by the host — capsule handlers never catch it.
/// </summary>
public sealed class ForbiddenException : Exception
{
    public ForbiddenException() : base("Access denied.") { }
    public ForbiddenException(string message) : base(message) { }
}
