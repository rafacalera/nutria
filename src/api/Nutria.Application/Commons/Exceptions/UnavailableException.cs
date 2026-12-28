namespace Nutria.Application.Commons.Exceptions;

public class UnavailableException(string message, Exception? innerException = null) : Exception(message, innerException);
