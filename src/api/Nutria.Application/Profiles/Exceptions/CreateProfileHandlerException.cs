using Nutria.Application.Commons.Exceptions;

namespace Nutria.Application.Profiles.Exceptions;

public class CreateProfileHandlerException(string message) : HandlerException(message);
