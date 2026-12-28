using System.Threading.Channels;
using Nutria.Application.Commons.Events;

namespace Nutria.Adapters.Commons;

public class EventQueue
{
    private readonly Channel<Event> _channel = Channel.CreateUnbounded<Event>(
        new UnboundedChannelOptions { SingleReader = true });

    public ValueTask EnqueueAsync(Event @event, CancellationToken cancellationToken) =>
        _channel.Writer.WriteAsync(@event, cancellationToken);

    public IAsyncEnumerable<Event> DequeueAllAsync(CancellationToken cancellationToken) =>
        _channel.Reader.ReadAllAsync(cancellationToken);
}
