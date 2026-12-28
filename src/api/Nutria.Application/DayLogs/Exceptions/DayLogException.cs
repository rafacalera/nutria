using Nutria.Application.Commons.Exceptions;

namespace Nutria.Application.DayLogs.Exceptions;

public class DayLogException(string message) : EntityException(message);
