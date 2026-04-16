using CapsuleDemo.Shared.Contracts.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CapsuleDemo.Shared.Infrastructure;

/// <summary>
/// In-process event publisher. Default implementation of IEventPublisher.
/// Fire-and-forget semantics: handler failure does not roll back the caller's transaction.
/// Resolves all registered IEventHandler&lt;TEvent&gt; from DI and invokes them sequentially.
/// For production reliability, replace with an outbox-backed distributed publisher.
/// </summary>
public sealed class InProcessEventPublisher(IServiceProvider services, ILogger<InProcessEventPublisher> logger)
    : IEventPublisher
{
    public async Task PublishAsync<TEvent>(TEvent @event, CancellationToken ct = default)
        where TEvent : class
    {
        var handlers = services.GetServices<IEventHandler<TEvent>>();

        foreach (var handler in handlers)
        {
            try
            {
                await handler.HandleAsync(@event, ct);
            }
            catch (Exception ex)
            {
                // Handler failure is logged and swallowed — does not roll back the publisher's transaction.
                // In production, route to a dead-letter store instead of swallowing.
                logger.LogError(ex,
                    "Event handler {Handler} failed for event {Event}",
                    handler.GetType().Name,
                    typeof(TEvent).Name);
            }
        }
    }
}
