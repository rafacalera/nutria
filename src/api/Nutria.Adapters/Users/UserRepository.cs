using Marten;
using Nutria.Adapters.Commons;
using Nutria.Application.Users;
using Nutria.Application.Users.Ports;

namespace Nutria.Adapters.Users;

public class UserRepository(IDocumentSession session) : Repository<User>(session), IUserRepository;
