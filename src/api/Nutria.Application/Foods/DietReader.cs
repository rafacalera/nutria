using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Foods.Ports;
using Nutria.Application.Profiles.Exceptions;
using Nutria.Application.Profiles.Ports;
using Nutria.Application.Users.Ports;

namespace Nutria.Application.Foods;

public class DietReader(IUserRepository users, IProfileRepository profiles, IFoodRepository foods)
{
    public async Task<Diet> ReadAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken);
        var profile = await profiles.GetCurrentAsync(userId, cancellationToken);
        if (profile is null || user is null || !user.HasCurrentConsent())
            throw new ProfileRequiredException();

        var active = await foods.GetActiveAsync(cancellationToken);

        return new Diet(profile, [.. active.Where(food => food.Fits(profile.Restrictions))]);
    }

    /// <summary>
    /// The AI can take minutes. In the meantime the user may delete everything or change the profile, and an answer
    /// based on the old data must not be saved.
    /// </summary>
    public async Task RequireSameProfileAsync(Diet diet, CancellationToken cancellationToken)
    {
        var current = await profiles.GetCurrentAsync(diet.Profile.UserId, cancellationToken);
        if (current?.Id != diet.Profile.Id)
            throw new ConflictException("Your profile changed while the AI was working. Try again.");
    }
}
