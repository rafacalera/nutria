using Nutria.Application.Commons.Commands;
using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Ports;

namespace Nutria.Application.Commons.Handlers;

public abstract class CommandHandler<TCommand, TOutput>(ISender sender) : ICommandHandler<TCommand, TOutput>
    where TCommand : Command<TOutput>
{
    public async Task<TOutput> HandleAsync(TCommand command, CancellationToken cancellationToken)
    {
        var (output, events) = await ExecuteAsync(command, cancellationToken);

        await sender.PublishAsync(events, cancellationToken);

        return output;
    }

    protected abstract Task<(TOutput Output, IReadOnlyList<Event> Events)> ExecuteAsync(
        TCommand command, CancellationToken cancellationToken);
}
