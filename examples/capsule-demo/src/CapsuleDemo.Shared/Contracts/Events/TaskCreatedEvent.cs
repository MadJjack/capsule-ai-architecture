namespace CapsuleDemo.Shared.Contracts.Events;

/// <summary>
/// Published by:  TaskManagement       — when a task is successfully created.
/// Consumed by:   NotificationManagement — to notify the assignee (Phase 4).
///
/// AssigneeId is the user identifier carried over from the creation context.
/// Title is the task title at creation time — consumers must not assume it
/// stays in sync with later edits (no TaskUpdatedEvent in this demo).
///
/// Breaking change rule: fields may be added (non-breaking).
/// Renaming, removing, or changing semantics requires TaskCreatedEventV2.
/// </summary>
public record TaskCreatedEvent(
    Guid TaskId,
    Guid ProjectId,
    string Title,
    string AssigneeId,
    DateTimeOffset OccurredAt);
