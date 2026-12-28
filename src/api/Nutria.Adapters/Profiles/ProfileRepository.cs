using Marten;
using Nutria.Adapters.Commons;
using Nutria.Application.Profiles;
using Nutria.Application.Profiles.Ports;

namespace Nutria.Adapters.Profiles;

public class ProfileRepository(IDocumentSession session) : Repository<Profile>(session), IProfileRepository
{
    public Task<Profile?> GetCurrentAsync(Guid userId, CancellationToken cancellationToken) =>
        Session
            .Query<Profile>()
            .Where(profile => profile.UserId == userId)
            .OrderByDescending(profile => profile.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
}
