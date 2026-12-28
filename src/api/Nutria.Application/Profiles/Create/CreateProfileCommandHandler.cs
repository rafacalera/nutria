using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Extensions;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;
using Nutria.Application.Profiles.Builders;
using Nutria.Application.Profiles.Exceptions;
using Nutria.Application.Profiles.Outputs;
using Nutria.Application.Profiles.Ports;
using Nutria.Application.Users.Ports;

namespace Nutria.Application.Profiles.Create;

public class CreateProfileCommandHandler(
    ISender sender,
    IProfileRepository profiles,
    IUserRepository users,
    TimeProvider timeProvider) : CommandHandler<CreateProfileCommand, ProfileOutput>(sender)
{
    protected override async Task<(ProfileOutput Output, IReadOnlyList<Event> Events)> ExecuteAsync(
        CreateProfileCommand command, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(command.UserId, cancellationToken);
        if (user is null || !user.HasCurrentConsent())
            throw new CreateProfileHandlerException("Accept the use of health data before saving a profile.");

        var profile = new Profile(
            ProfileBuilder
                .Create(command.Body)
                .SetRestrictions(command.Restrictions)
                .SetMealsPerDay(command.MealsPerDay)
                .SetUserId(command.UserId)
                .SetTimestamp(timeProvider.GetUtcNow()));

        profiles.Store(profile);
        await profiles.SaveChangesAsync(cancellationToken);

        return (
            ProfileOutput.Create(profile, hasConsent: true, timeProvider.GetToday()),
            profile.GetEvents());
    }
}
