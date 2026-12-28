using Nutria.Application.Commons.Commands;

namespace Nutria.Application.Commons.Handlers;

public interface ICommandHandler<in TCommand, TOutput>
    where TCommand : Command<TOutput>
{
    Task<TOutput> HandleAsync(TCommand command, CancellationToken cancellationToken);
}
