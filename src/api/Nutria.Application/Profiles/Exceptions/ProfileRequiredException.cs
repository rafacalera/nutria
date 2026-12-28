using Nutria.Application.Commons.Exceptions;

namespace Nutria.Application.Profiles.Exceptions;

public class ProfileRequiredException()
    : HandlerException("Save your profile and accept the use of health data first.");
