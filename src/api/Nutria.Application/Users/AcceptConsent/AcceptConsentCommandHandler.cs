using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;
using Nutria.Application.Users.Builders;
using Nutria.Application.Users.Ports;

namespace Nutria.Application.Users.AcceptConsent;

public class AcceptConsentCommandHandler(ISender sender, IUserRepository users, TimeProvider timeProvider)
    : CommandHandler<AcceptConsentCommand, ConsentOutput>(sender)
{
    protected override async Task<(ConsentOutput Output, IReadOnlyList<Event> Events)> ExecuteAsync(
        AcceptConsentCommand command, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var user = await users.GetByIdAsync(command.UserId, cancellationToken) ?? CreateUser(command, now);

        user.AcceptConsent(command.TextVersion, now);

        users.Store(user);
        await users.SaveChangesAsync(cancellationToken);

        var consent = user.GetCurrentConsent()!;

        return (new ConsentOutput(consent.TextVersion, consent.AcceptedAt), user.GetEvents());
    }

    private static User CreateUser(AcceptConsentCommand command, DateTimeOffset now) => new(
        UserBuilder
            .Create()
            .SetUserId(command.UserId)
            .SetName(command.UserName)
            .SetEmail(command.UserEmail)
            .SetTimestamp(now));
}
