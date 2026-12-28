using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;
using Nutria.Application.Users.Ports;

namespace Nutria.Application.Users.DeleteData;

public class DeleteUserDataCommandHandler(ISender sender, IUserDataEraser eraser)
    : CommandHandler<DeleteUserDataCommand, UserDataDeleted>(sender)
{
    protected override async Task<(UserDataDeleted Output, IReadOnlyList<Event> Events)> ExecuteAsync(
        DeleteUserDataCommand command, CancellationToken cancellationToken)
    {
        await eraser.EraseAsync(command.UserId, cancellationToken);

        return (new UserDataDeleted(), []);
    }
}
