using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Nutria.Tests.Fakes;

/// <summary>Answers the Agents API: one session per question, streamed as server-sent events.</summary>
public sealed class FakeOpenAi(params string[] turnEvents) : HttpMessageHandler
{
    public const string AgentId = "agent_1";

    private const string SessionCreated =
        """
        {"type":"agent.session.created","session":{"id":"sess_1","agent":{"id":"agent_1","model":"test-model","instructions":"Pick foods."}}}
        """;

    public List<string> Requests { get; } = [];

    public HttpRequestHeaders? Headers { get; private set; }

    public JsonElement CreatedSession { get; private set; }

    public string Input => CreatedSession.GetProperty("input").GetString()!;

    public JsonElement Schema => CreatedSession
        .GetProperty("agent").GetProperty("text").GetProperty("format").GetProperty("schema");

    public HttpStatusCode CreateStatus { get; init; } = HttpStatusCode.Created;

    public HttpStatusCode DeleteStatus { get; init; } = HttpStatusCode.OK;

    /// <summary>When set, runs after the scripted events, and the stream stays open like an agent still working.</summary>
    public Action? WhileWorking { get; init; }

    public static FakeOpenAi Answering(string text) => new(Message(text), Completed);

    public const string Completed = """{"type":"agent.session.turn.completed","turn":{"error":null}}""";

    public static string Failed(string code) =>
        $$$$"""{"type":"agent.session.turn.failed","turn":{"error":{"code":"{{{{code}}}}","message":"Details"}}}""";

    public static string Message(string text, string phase = "final_answer") => JsonSerializer.Serialize(new
    {
        type = "agent.session.turn.item.done",
        item = new { type = "message", role = "assistant", phase, content = new[] { new { type = "output_text", text } } }
    });

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Requests.Add($"{request.Method} {request.RequestUri!.AbsolutePath}");
        Headers = request.Headers;

        if (request.Method == HttpMethod.Delete)
            return new HttpResponseMessage(DeleteStatus) { Content = new StringContent("{}") };

        if (request.RequestUri.AbsolutePath != "/v1/agents/sessions")
            return new HttpResponseMessage(HttpStatusCode.Accepted) { Content = new StringContent("{}") };

        CreatedSession = JsonElement.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));

        return new HttpResponseMessage(CreateStatus)
        {
            Content = CreateStatus == HttpStatusCode.Created
                ? new StreamContent(CreateStream())
                : new StringContent("""{"error":{"code":"unauthorized","message":"Wrong key"}}""")
        };
    }

    private Stream CreateStream()
    {
        var events = string.Concat(new[] { SessionCreated.Trim() }.Concat(turnEvents).Select(data => $"data: {data}\n\n"));
        var bytes = new MemoryStream(Encoding.UTF8.GetBytes(events));

        return WhileWorking is null ? bytes : new OpenEndedStream(bytes, WhileWorking);
    }

    private sealed class OpenEndedStream(MemoryStream start, Action whileWorking) : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override async ValueTask<int> ReadAsync(
            Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var read = await start.ReadAsync(buffer, cancellationToken);
            if (read == 0)
            {
                whileWorking();
                await Task.Delay(Timeout.Infinite, cancellationToken);
            }

            return read;
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
