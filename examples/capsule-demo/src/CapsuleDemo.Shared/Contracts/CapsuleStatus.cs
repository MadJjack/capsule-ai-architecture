namespace CapsuleDemo.Shared.Contracts;

/// <summary>
/// Declared status of a capsule. Every capsule's CapsuleRegistration sets this explicitly.
/// The host surfaces all statuses via GET /capsules.
/// </summary>
public enum CapsuleStatus
{
    /// <summary>
    /// Fully implemented. Real infrastructure wired. Endpoints and event handlers active.
    /// </summary>
    Active,

    /// <summary>
    /// Scaffolded but not yet implemented. Only stub repositories registered.
    /// No real DB connections or outbound calls.
    /// </summary>
    Stub,

    /// <summary>
    /// Explicitly disabled. CapsuleRegistration returns without registering anything.
    /// Controllable via appsettings.json: Capsules:{Name}:Enabled = false
    /// </summary>
    Disabled
}
