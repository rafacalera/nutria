using Nutria.Application.Commons.Commands;
using Nutria.Application.Commons.Events;

namespace Nutria.Application.Commons.Ports;

public interface ISender
{
    Task<TOutput> SendAsync<TOutput>(Command<TOutput> command, CancellationToken cancellationToken);

    Task PublishAsync(IReadOnlyList<Event> events, CancellationToken cancellationToken);
}
