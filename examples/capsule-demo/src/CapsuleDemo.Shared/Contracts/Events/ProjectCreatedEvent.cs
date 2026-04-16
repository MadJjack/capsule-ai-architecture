namespace CapsuleDemo.Shared.Contracts.Events;

/// <summary>
/// Published by:  ProjectManagement — when a project is successfully created.
/// Consumed by:   TaskManagement   — to project a local ProjectSummary read model.
///
/// Breaking change rule: fields may be added (non-breaking).
/// Renaming, removing, or changing semantics requires ProjectCreatedEventV2.
/// </summary>
public record ProjectCreatedEvent(
    Guid ProjectId,
    string Name,
    string OwnerId,
    DateTimeOffset OccurredAt);
