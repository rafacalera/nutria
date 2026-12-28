using Nutria.Application.Chats.Ports;
using Nutria.Application.Chats.Send;
using Nutria.Application.Commons;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Ports;
using Nutria.Application.Plans.Swaps;

namespace Nutria.Tests.Fakes;

/// <summary>Answers each AI port with the next scripted value. The last one repeats.</summary>
public class ScriptedAi : IDayComposer, ISwapSuggester, IChatResponder
{
    private static readonly AiSource Source = new("Fake", "fake-model", "v1");

    public List<DayRequest> DayRequests { get; } = [];
    public List<SwapRequest> SwapRequests { get; } = [];
    public List<ChatRequest> ChatRequests { get; } = [];

    public List<Func<DayRequest, IReadOnlyList<DraftMeal>?>> Days { get; } = [TestDrafts.OnTarget];
    public List<IReadOnlyList<DraftItem>?> Swaps { get; } = [[]];
    public List<ChatReply?> Replies { get; } = [new ChatReply(ChatTopic.Plan, "Sure.", null)];

    /// <summary>Runs before each answer, to test what changes while the AI is working.</summary>
    public Action WhileWorking { get; set; } = () => { };

    public Task<AiAnswer<IReadOnlyList<DraftMeal>>> ComposeAsync(
        DayRequest request, CancellationToken cancellationToken)
    {
        DayRequests.Add(request);
        return Answer(Next(Days, DayRequests.Count)(request));
    }

    public Task<AiAnswer<IReadOnlyList<DraftItem>>> SuggestAsync(
        SwapRequest request, CancellationToken cancellationToken)
    {
        SwapRequests.Add(request);
        return Answer(Next(Swaps, SwapRequests.Count));
    }

    public Task<AiAnswer<ChatReply>> RespondAsync(ChatRequest request, CancellationToken cancellationToken)
    {
        ChatRequests.Add(request);
        return Answer(Next(Replies, ChatRequests.Count));
    }

    private static T Next<T>(List<T> script, int call) => script[Math.Min(call, script.Count) - 1];

    private Task<AiAnswer<T>> Answer<T>(T? value) where T : class
    {
        WhileWorking();
        return Task.FromResult(new AiAnswer<T>(value, Source));
    }
}
