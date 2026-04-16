namespace CapsuleDemo.Shared.Contracts.Interfaces;

/// <summary>
/// Implemented by capsules that handle a specific event type.
/// Registered in the consuming capsule's own CapsuleRegistration — never in the host.
/// Handlers must be idempotent (assume at-least-once delivery).
/// </summary>
public interface IEventHandler<TEvent> where TEvent : class
{
    Task HandleAsync(TEvent @event, CancellationToken ct = default);
}
