using System.Net.Http.Json;
using System.Net.ServerSentEvents;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Nutria.Adapters.Ai;

/// <summary>
/// Asks one question to an agent saved at OpenAI, through the Agents API. OpenAI keeps every session, and ours carry
/// health data, so each question gets its own session, deleted as soon as it ends.
/// https://developers.openai.com/api/docs/guides/agents-api/sessions
/// </summary>
public class AgentSessions(HttpClient http, ILogger<AgentSessions> logger)
{
    private const string SessionsPath = "agents/sessions";

    /// <summary>OpenAI deletes the session by itself after this long, in case our request to delete it fails.</summary>
    private const int ExpirationMinutes = 10;

    private static readonly TimeSpan CleanUpTimeout = TimeSpan.FromSeconds(5);

    private static readonly string[] RefusedOrCut =
        ["max_output_tokens", "cyber_policy", "misalignment_policy_violation"];

    public async Task<AgentAnswer> AskAsync(
        string agentId, string input, JsonElement schema, CancellationToken cancellationToken)
    {
        using var response = await StartAsync(agentId, input, schema, cancellationToken);
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        string? sessionId = null;
        var hasEnded = false;

        try
        {
            var answer = new AgentAnswer(Text: null, Model: string.Empty, Instructions: string.Empty);

            await foreach (var message in SseParser.Create(stream).EnumerateAsync(cancellationToken))
            {
                var data = JsonElement.Parse(message.Data);

                var type = data.GetProperty("type").GetString();

                switch (type)
                {
                    case "agent.session.created":
                        var session = data.GetProperty("session");
                        var agent = session.GetProperty("agent");
                        sessionId = session.GetProperty("id").GetString();
                        answer = answer with
                        {
                            Model = agent.GetProperty("model").GetString()!,
                            Instructions = agent.GetProperty("instructions").GetString() ?? string.Empty
                        };
                        break;

                    case "agent.session.turn.item.done" when IsAnswer(data.GetProperty("item")):
                        answer = answer with { Text = ReadText(data.GetProperty("item")) };
                        break;

                    case "agent.session.turn.completed":
                        hasEnded = true;
                        return answer;

                    case "agent.session.turn.failed":
                        hasEnded = true;
                        return answer with { Text = RequireRefusedOrCut(data.GetProperty("turn").GetProperty("error")) };

                    case "error":
                        return answer with { Text = RequireRefusedOrCut(data.GetProperty("error")) };

                    case "agent.session.turn.cancelled" or "agent.session.failed":
                        hasEnded = true;
                        throw new HttpRequestException($"The OpenAI agent stopped with '{type}'.");
                }
            }

            throw new HttpRequestException("OpenAI closed the stream before the agent finished.");
        }
        finally
        {
            if (sessionId is not null)
                await CleanUpAsync(sessionId, hasEnded);
        }
    }

    private async Task<HttpResponseMessage> StartAsync(
        string agentId, string input, JsonElement schema, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, SessionsPath)
        {
            Content = JsonContent.Create(new
            {
                agent_id = agentId,
                agent = new { text = new { format = new { type = "json_schema", schema } } },
                environment = new { type = "none" },
                expires_after = new { anchor = "last_active_at", minutes = ExpirationMinutes },
                input,
                stream = true
            })
        };
        var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        if (response.IsSuccessStatusCode)
            return response;

        using (response)
            throw new HttpRequestException(
                $"OpenAI refused the request with status {(int)response.StatusCode}: " +
                await response.Content.ReadAsStringAsync(cancellationToken));
    }

    private static bool IsAnswer(JsonElement item) =>
        item.GetProperty("type").GetString() == "message" && item.GetProperty("phase").GetString() != "commentary";

    private static string ReadText(JsonElement item) => string.Concat(
        item.GetProperty("content").EnumerateArray().Select(part => part.GetProperty("text").GetString()));

    private static string? RequireRefusedOrCut(JsonElement error) =>
        RefusedOrCut.Contains(error.GetProperty("code").GetString())
            ? null
            : throw new HttpRequestException($"The OpenAI agent failed: {error}");

    private async Task CleanUpAsync(string sessionId, bool hasEnded)
    {
        using var timeout = new CancellationTokenSource(CleanUpTimeout);

        try
        {
            if (!hasEnded)
                await CancelAsync(sessionId, timeout.Token);

            using var response = await http.DeleteAsync($"{SessionsPath}/{sessionId}", timeout.Token);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            logger.LogWarning(
                exception, "Could not delete the OpenAI session {SessionId}. It expires in {Minutes} minutes.",
                sessionId, ExpirationMinutes);
        }
    }

    private async Task CancelAsync(string sessionId, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync(
            $"{SessionsPath}/{sessionId}/events",
            new { events = new[] { new { type = "agent.session.input.cancel" } } },
            cancellationToken);
    }
}
