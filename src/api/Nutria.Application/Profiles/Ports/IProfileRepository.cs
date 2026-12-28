using Nutria.Application.Commons.Ports;

namespace Nutria.Application.Profiles.Ports;

public interface IProfileRepository : IRepository<Profile>
{
    Task<Profile?> GetCurrentAsync(Guid userId, CancellationToken cancellationToken);
}
