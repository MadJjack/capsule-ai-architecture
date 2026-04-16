namespace CapsuleDemo.Shared.Contracts;

/// <summary>
/// Machine-readable declaration of a capsule's public surface.
/// Replaces the doc-comment pattern. Registered as a singleton so the host
/// can collect all manifests and serve them from GET /capsules.
/// </summary>
public record CapsuleManifest(
    string Name,
    CapsuleStatus Status,
    IReadOnlyList<string> HttpRoutes,
    IReadOnlyList<Type> PublishedEvents,
    IReadOnlyList<Type> ConsumedEvents);
