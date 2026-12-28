using Nutria.Application.Commons.Commands;

namespace Nutria.Application.Users.DeleteData;

public record DeleteUserDataCommand(Guid UserId) : Command<UserDataDeleted>(UserId);
