using Nutria.Application.Commons.Exceptions;

namespace Nutria.Application.Profiles.Exceptions;

public class ProfileException(string message) : EntityException(message);
