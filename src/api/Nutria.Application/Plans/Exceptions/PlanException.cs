using Nutria.Application.Commons.Exceptions;

namespace Nutria.Application.Plans.Exceptions;

public class PlanException(string message) : EntityException(message);
