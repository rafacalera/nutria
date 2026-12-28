using Microsoft.Extensions.DependencyInjection;
using Nutria.Application.Commons.Commands;
using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;

namespace Nutria.Adapters.Commons;

public class Sender(IServiceProvider services, EventQueue queue) : ISender
{
    public Task<TOutput> SendAsync<TOutput>(Command<TOutput> command, CancellationToken cancellationToken) =>
        HandleAsync((dynamic)command, command, cancellationToken);

    public async Task PublishAsync(IReadOnlyList<Event> events, CancellationToken cancellationToken)
    {
        foreach (var @event in events)
            await queue.EnqueueAsync(@event, cancellationToken);
    }

    private Task<TOutput> HandleAsync<TCommand, TOutput>(
        TCommand command, Command<TOutput> _, CancellationToken cancellationToken)
        where TCommand : Command<TOutput> =>
        services
            .GetRequiredService<ICommandHandler<TCommand, TOutput>>()
            .HandleAsync(command, cancellationToken);
}
