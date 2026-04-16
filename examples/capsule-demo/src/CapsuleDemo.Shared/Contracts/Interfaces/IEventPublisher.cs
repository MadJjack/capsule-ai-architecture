namespace CapsuleDemo.Shared.Contracts.Interfaces;

/// <summary>
/// Cross-capsule event bus abstraction.
/// Capsules publish domain events via this interface.
/// The host provides the implementation (InProcessEventPublisher or distributed).
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default)
        where TEvent : class;
}
