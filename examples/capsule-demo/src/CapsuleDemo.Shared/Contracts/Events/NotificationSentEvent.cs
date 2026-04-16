namespace CapsuleDemo.Shared.Contracts.Events;

/// <summary>
/// Published by:  NotificationManagement — after a notification is successfully dispatched.
/// Consumed by:   (no consumers yet) — declared up-front so future consumers depend on a
///                stable contract from day one.
///
/// Channel: a free-form identifier of the delivery medium ("log", "email", "sms", …).
/// Recipient: a user id, email address, or phone number — opaque to consumers.
///
/// Breaking change rule: fields may be added (non-breaking).
/// Renaming, removing, or changing semantics requires NotificationSentEventV2.
/// </summary>
public record NotificationSentEvent(
    Guid NotificationId,
    string Recipient,
    string Channel,
    DateTimeOffset OccurredAt);
