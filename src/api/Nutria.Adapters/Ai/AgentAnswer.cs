namespace Nutria.Adapters.Ai;

/// <summary>The text is null when the agent refused, was cut, or finished without an answer.</summary>
public record AgentAnswer(string? Text, string Model, string Instructions);
