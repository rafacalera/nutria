namespace Nutria.Application.Commons;

/// <summary>The value is null when the model refused, ran out of tokens, or returned something unreadable.</summary>
public record AiAnswer<T>(T? Value, AiSource Source)
    where T : class;
