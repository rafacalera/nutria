namespace Nutria.Application.Commons.Commands;

public abstract record Command<TOutput>(Guid UserId);
