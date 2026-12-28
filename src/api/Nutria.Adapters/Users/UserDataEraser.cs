using Marten;
using Nutria.Application.Chats;
using Nutria.Application.DayLogs;
using Nutria.Application.Plans;
using Nutria.Application.Profiles;
using Nutria.Application.Users;
using Nutria.Application.Users.Ports;

namespace Nutria.Adapters.Users;

public class UserDataEraser(IDocumentSession session) : IUserDataEraser
{
    public Task EraseAsync(Guid userId, CancellationToken cancellationToken)
    {
        session.DeleteWhere<ChatMessage>(message => message.UserId == userId);
        session.DeleteWhere<DayLog>(day => day.UserId == userId);
        session.DeleteWhere<Plan>(plan => plan.UserId == userId);
        session.DeleteWhere<Profile>(profile => profile.UserId == userId);
        session.Delete<User>(userId);

        return session.SaveChangesAsync(cancellationToken);
    }
}
