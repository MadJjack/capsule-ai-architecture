namespace CapsuleDemo.Api.Features.NotificationManagement.Domain;

/// <summary>
/// Aggregate owned by NotificationManagement.
/// CorrelationKey is the idempotency key — derived by the consumer from the
/// triggering event (e.g. "ProjectCreated:{ProjectId}"). It guarantees a
/// retried event will not produce a duplicate notification.
/// </summary>
public class Notification
{
    public Guid Id { get; private set; }
    public string Recipient { get; private set; } = default!;
    public string Channel { get; private set; } = default!;
    public string Message { get; private set; } = default!;
    public string CorrelationKey { get; private set; } = default!;
    public DateTimeOffset SentAt { get; private set; }

    private Notification() { }

    public static Notification Create(
        Guid id,
        string recipient,
        string channel,
        string message,
        string correlationKey,
        DateTimeOffset sentAt)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(recipient))
            throw new ArgumentException("Recipient is required.", nameof(recipient));
        if (string.IsNullOrWhiteSpace(channel))
            throw new ArgumentException("Channel is required.", nameof(channel));
        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("Message is required.", nameof(message));
        if (string.IsNullOrWhiteSpace(correlationKey))
            throw new ArgumentException("CorrelationKey is required.", nameof(correlationKey));

        return new Notification
        {
            Id = id,
            Recipient = recipient.Trim(),
            Channel = channel.Trim(),
            Message = message.Trim(),
            CorrelationKey = correlationKey.Trim(),
            SentAt = sentAt
        };
    }
}
