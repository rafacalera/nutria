using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Nutria.Application.Commons;
using Nutria.Application.Commons.Exceptions;

namespace Nutria.Adapters.Ai;

/// <summary>Asks the saved agent configured for one task and reads its answer as JSON.</summary>
public class AiTask(AgentSessions sessions, AiTaskOptions options)
{
    private const string Provider = "OpenAI";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) }
    };

    public async Task<AiAnswer<T>> AskAsync<T>(string input, JsonElement schema, CancellationToken cancellationToken)
        where T : class
    {
        var source = new AiSource(Provider, "unknown", options.AgentId);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(options.TimeoutSeconds));

        try
        {
            if (string.IsNullOrEmpty(options.AgentId))
                throw new InvalidOperationException(
                    "The AgentId of this AI task is not configured. README.md explains how to create the agents.");

            var answer = await sessions.AskAsync(options.AgentId, input, schema, timeout.Token);
            source = new AiSource(Provider, answer.Model, $"{options.AgentId}@{Fingerprint(answer.Instructions)}");

            return new AiAnswer<T>(
                answer.Text is null ? null : JsonSerializer.Deserialize<T>(answer.Text, Json), source);
        }
        catch (JsonException)
        {
            return new AiAnswer<T>(null, source);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new AiAnswer<T>(null, source);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new UnavailableException("The AI service is not available. Try again in a few minutes.", exception);
        }
    }

    /// <summary>OpenAI keeps no version of a saved agent, so this tells which instructions wrote an answer.</summary>
    private static string Fingerprint(string instructions) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(instructions)))[..8];
}
