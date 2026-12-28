using Nutria.Application.Commons.Events;

namespace Nutria.Application.Commons.Handlers;

public interface IEventHandler<in TEvent>
    where TEvent : Event
{
    Task HandleAsync(TEvent @event, CancellationToken cancellationToken);
}
