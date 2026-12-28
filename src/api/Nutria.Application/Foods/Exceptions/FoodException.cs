using Nutria.Application.Commons.Exceptions;

namespace Nutria.Application.Foods.Exceptions;

public class FoodException(string message) : EntityException(message);
