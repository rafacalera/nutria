namespace Nutria.Application.Users.Ports;

public interface IUserDataEraser
{
    Task EraseAsync(Guid userId, CancellationToken cancellationToken);
}
