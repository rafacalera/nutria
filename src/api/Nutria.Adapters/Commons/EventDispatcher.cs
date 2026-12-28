using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Handlers;

namespace Nutria.Adapters.Commons;

public class EventDispatcher(
    EventQueue queue, IServiceScopeFactory scopes, ILogger<EventDispatcher> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var @event in queue.DequeueAllAsync(stoppingToken))
            await TryDispatchAsync(@event, stoppingToken);
    }

    private async Task TryDispatchAsync(Event @event, CancellationToken cancellationToken)
    {
        try
        {
            await DispatchAsync((dynamic)@event, cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(
                exception,
                "The handlers of {Event} for entity {EntityId} could not be created.",
                @event.GetType().Name,
                @event.EntityId);
        }
    }

    private async Task DispatchAsync<TEvent>(TEvent @event, CancellationToken cancellationToken)
        where TEvent : Event
    {
        await using var scope = scopes.CreateAsyncScope();

        foreach (var handler in scope.ServiceProvider.GetServices<IEventHandler<TEvent>>())
        {
            try
            {
                await handler.HandleAsync(@event, cancellationToken);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                logger.LogError(
                    exception,
                    "Event handler {Handler} failed for {Event} of entity {EntityId}.",
                    handler.GetType().Name,
                    typeof(TEvent).Name,
                    @event.EntityId);
            }
        }
    }
}
