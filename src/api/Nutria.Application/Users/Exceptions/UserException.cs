using Nutria.Application.Commons.Exceptions;

namespace Nutria.Application.Users.Exceptions;

public class UserException(string message) : EntityException(message);
