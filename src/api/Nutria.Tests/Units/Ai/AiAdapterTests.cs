using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Nutria.Adapters.Ai;
using Nutria.Adapters.Chats;
using Nutria.Adapters.Plans;
using Nutria.Application.Chats;
using Nutria.Application.Chats.Send;
using Nutria.Application.Commons;
using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Foods;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Swaps;
using Nutria.Application.Profiles;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.Ai;

public class AiAdapterTests
{
    private const string ValidDay =
        """{"meals":[{"slot":"Lunch","items":[{"foodCode":"white-rice","measure":"tablespoon","quantity":4.5}]}]}""";

    private readonly RecordingLoggerProvider _logs = new();

    private static readonly CancellationToken Cancellation = TestContext.Current.CancellationToken;

    private static readonly DayRequest DayRequest = new(
        Goal.LoseWeight, [Restriction.Lactose], TestPlans.Targets, MinimumCalories: 1200, [TestFoods.Rice],
        PreviousAttempt: null);

    [Fact]
    public async Task Reads_a_day_by_food_code()
    {
        var openAi = FakeOpenAi.Answering(ValidDay);

        var answer = await new DayComposer(Task(openAi)).ComposeAsync(DayRequest, Cancellation);

        var meal = Assert.Single(answer.Value!);
        Assert.Equal(MealSlot.Lunch, meal.Slot);
        Assert.Equal(new DraftItem("white-rice", "tablespoon", 4.5m), Assert.Single(meal.Items));
        Assert.Equal(new AiSource("OpenAI", "test-model", "agent_1@42c9846f"), answer.Source);
    }

    [Fact]
    public async Task Describes_ranges_restrictions_and_foods_per_measure()
    {
        var openAi = FakeOpenAi.Answering(ValidDay);

        await new DayComposer(Task(openAi)).ComposeAsync(DayRequest, Cancellation);

        Assert.Contains("Restrictions: no lactose", openAi.Input);
        Assert.Contains("- 1900 to 2100 kcal, as close as possible to 2000", openAi.Input);
        Assert.Contains("- Lunch: 850 to 1150 kcal", openAi.Input);
        Assert.Contains(
            "white-rice | White rice, cooked | Grain | 1 tablespoon = 32 kcal, P 0.6, C 7, F 0.1", openAi.Input);
        Assert.DoesNotContain("previous answer", openAi.Input);
    }

    [Fact]
    public async Task Never_asks_for_fewer_calories_than_the_minimum()
    {
        var openAi = FakeOpenAi.Answering(ValidDay);

        await new DayComposer(Task(openAi)).ComposeAsync(DayRequest with { MinimumCalories = 2000 }, Cancellation);

        Assert.Contains("- 2000 to 2100 kcal, as close as possible to 2000", openAi.Input);
    }

    [Fact]
    public async Task Explains_why_the_previous_draft_was_refused()
    {
        var openAi = FakeOpenAi.Answering(ValidDay);
        var failed = new FailedDraft(
            [new DraftMeal(MealSlot.Lunch, [new DraftItem("white-rice", "tablespoon", 1)])], ["Day fat is 2 g."]);

        await new DayComposer(Task(openAi)).ComposeAsync(DayRequest with { PreviousAttempt = failed }, Cancellation);

        Assert.Contains("- Day fat is 2 g.", openAi.Input);
        Assert.Contains("\"Slot\":\"Lunch\"", openAi.Input);
    }

    [Fact]
    public async Task Asks_the_saved_agent_and_keeps_no_session()
    {
        var openAi = FakeOpenAi.Answering(ValidDay);

        await new DayComposer(Task(openAi)).ComposeAsync(DayRequest, Cancellation);

        var session = openAi.CreatedSession;
        Assert.Equal(FakeOpenAi.AgentId, session.GetProperty("agent_id").GetString());
        Assert.Equal("none", session.GetProperty("environment").GetProperty("type").GetString());
        Assert.Equal(10, session.GetProperty("expires_after").GetProperty("minutes").GetInt32());
        Assert.Equal(["text"], session.GetProperty("agent").EnumerateObject().Select(property => property.Name));
        Assert.Equal(["POST /v1/agents/sessions", "DELETE /v1/agents/sessions/sess_1"], openAi.Requests);
    }

    [Theory]
    [InlineData("Here is your day!")]
    [InlineData("""{"meals":[{"slot":"Brunch","items":[]}]}""")]
    [InlineData("""{"meals":null}""")]
    [InlineData("{}")]
    public async Task Returns_no_value_for_an_unreadable_answer(string text)
    {
        var answer = await new DayComposer(Task(FakeOpenAi.Answering(text))).ComposeAsync(DayRequest, Cancellation);

        Assert.Null(answer.Value);
    }

    [Fact]
    public async Task Returns_no_value_when_the_agent_finishes_without_an_answer()
    {
        var openAi = new FakeOpenAi(FakeOpenAi.Completed);

        var answer = await new DayComposer(Task(openAi)).ComposeAsync(DayRequest, Cancellation);

        Assert.Null(answer.Value);
    }

    [Fact]
    public async Task Ignores_what_the_agent_says_while_it_works()
    {
        var openAi = new FakeOpenAi(
            FakeOpenAi.Message(ValidDay), FakeOpenAi.Message("Adding it up.", "commentary"), FakeOpenAi.Completed);

        var answer = await new DayComposer(Task(openAi)).ComposeAsync(DayRequest, Cancellation);

        Assert.Single(answer.Value!);
    }

    [Theory]
    [InlineData("max_output_tokens")]
    [InlineData("cyber_policy")]
    [InlineData("misalignment_policy_violation")]
    public async Task Returns_no_value_for_a_cut_or_refused_answer(string code)
    {
        var openAi = new FakeOpenAi(FakeOpenAi.Message(ValidDay), FakeOpenAi.Failed(code));

        var answer = await new DayComposer(Task(openAi)).ComposeAsync(DayRequest, Cancellation);

        Assert.Null(answer.Value);
        Assert.Equal("DELETE /v1/agents/sessions/sess_1", openAi.Requests[^1]);
    }

    [Theory]
    [InlineData("""{"type":"agent.session.turn.failed","turn":{"error":{"code":"server_overloaded","message":"Busy"}}}""")]
    [InlineData("""{"type":"agent.session.turn.cancelled","turn":{"error":null}}""")]
    [InlineData("""{"type":"agent.session.failed","session":{"error":"Broken"}}""")]
    [InlineData("""{"type":"error","error":{"code":null,"message":"Broken"}}""")]
    [InlineData("""{"type":"agent.session.idle"}""")]
    public async Task Reports_a_run_that_did_not_finish_as_unavailable(string lastEvent)
    {
        var openAi = new FakeOpenAi(lastEvent);

        var exception = await Record.ExceptionAsync(
            () => new DayComposer(Task(openAi)).ComposeAsync(DayRequest, Cancellation));

        Assert.IsType<UnavailableException>(exception);
        Assert.Equal("DELETE /v1/agents/sessions/sess_1", openAi.Requests[^1]);
    }

    [Fact]
    public async Task Reports_a_refused_request_with_the_reason_from_openai()
    {
        var openAi = new FakeOpenAi { CreateStatus = HttpStatusCode.Unauthorized };

        var exception = await Record.ExceptionAsync(
            () => new DayComposer(Task(openAi)).ComposeAsync(DayRequest, Cancellation));

        Assert.Contains("Wrong key", Assert.IsType<UnavailableException>(exception).InnerException!.Message);
    }

    [Fact]
    public async Task Says_which_setting_is_missing_without_calling_openai()
    {
        var openAi = FakeOpenAi.Answering(ValidDay);

        var exception = await Record.ExceptionAsync(
            () => new DayComposer(Task(openAi, agentId: "")).ComposeAsync(DayRequest, Cancellation));

        Assert.Contains("AgentId", Assert.IsType<UnavailableException>(exception).InnerException!.Message);
        Assert.Empty(openAi.Requests);
    }

    [Fact]
    public async Task Returns_no_value_when_the_agent_takes_too_long()
    {
        var openAi = new FakeOpenAi { WhileWorking = () => { } };

        var answer = await new DayComposer(Task(openAi, timeoutSeconds: 0)).ComposeAsync(DayRequest, Cancellation);

        Assert.Null(answer.Value);
    }

    [Fact]
    public async Task Stops_the_agent_and_deletes_the_session_when_the_wait_is_cut()
    {
        using var userLeft = new CancellationTokenSource();
        var openAi = new FakeOpenAi { WhileWorking = userLeft.Cancel };

        var exception = await Record.ExceptionAsync(
            () => new DayComposer(Task(openAi)).ComposeAsync(DayRequest, userLeft.Token));

        Assert.IsAssignableFrom<OperationCanceledException>(exception);
        Assert.Equal(
            [
                "POST /v1/agents/sessions",
                "POST /v1/agents/sessions/sess_1/events",
                "DELETE /v1/agents/sessions/sess_1"
            ],
            openAi.Requests);
    }

    [Fact]
    public async Task Keeps_the_answer_and_logs_the_session_that_could_not_be_deleted()
    {
        var openAi = new FakeOpenAi(FakeOpenAi.Message(ValidDay), FakeOpenAi.Completed)
        {
            DeleteStatus = HttpStatusCode.Conflict
        };

        var answer = await new DayComposer(Task(openAi)).ComposeAsync(DayRequest, Cancellation);

        Assert.Single(answer.Value!);
        Assert.Contains("sess_1", Assert.Single(_logs.Entries));
    }

    [Fact]
    public async Task Reads_swap_suggestions()
    {
        var openAi = FakeOpenAi.Answering(
            """{"options":[{"foodCode":"balanced","measure":"unit","quantity":1.5}]}""");
        var rice = TestFoods.Rice.Serve("tablespoon", 4);

        var answer = await new SwapSuggester(Task(openAi)).SuggestAsync(
            new SwapRequest(rice, "Lunch", [rice], TestFoods.All), Cancellation);

        Assert.Equal([new DraftItem("balanced", "unit", 1.5m)], answer.Value);
        Assert.Contains("Replace this item: White rice, cooked (white-rice), 4 tablespoons, 128 kcal", openAi.Input);
    }

    [Theory]
    [InlineData("""{"topic":"Plan","text":"Hi","swap":null}""", false)]
    [InlineData(
        """{"topic":"Plan","text":"Hi","swap":{"itemNumber":1,"replacement":{"foodCode":"balanced","measure":"unit","quantity":1}}}""",
        true)]
    public async Task Reads_a_chat_reply_with_or_without_a_swap(string json, bool hasSwap)
    {
        var openAi = FakeOpenAi.Answering(json);

        var answer = await new ChatResponder(Task(openAi)).RespondAsync(ChatRequest(), Cancellation);

        Assert.Equal((ChatTopic.Plan, "Hi", hasSwap), (answer.Value!.Topic, answer.Value.Text, answer.Value.Swap is not null));
    }

    [Fact]
    public async Task Sends_the_conversation_and_the_numbered_items()
    {
        var openAi = FakeOpenAi.Answering("""{"topic":"Plan","text":"Hi","swap":null}""");

        await new ChatResponder(Task(openAi)).RespondAsync(ChatRequest(), Cancellation);

        Assert.Contains("Conversation so far:\nUser: Hello\nAssistant: Hi!\n", openAi.Input.ReplaceLineEndings("\n"));
        Assert.EndsWith("New message from the user:\nSwap the rice", openAi.Input.ReplaceLineEndings("\n"));
        Assert.Contains("1. Lunch at 12:30: White rice, cooked (white-rice), 4 tablespoons", openAi.Input);
    }

    [Fact]
    public async Task Every_object_in_the_schemas_is_closed_and_fully_required()
    {
        var day = FakeOpenAi.Answering(ValidDay);
        var chat = FakeOpenAi.Answering("""{"topic":"Plan","text":"Hi","swap":null}""");
        await new DayComposer(Task(day)).ComposeAsync(DayRequest, Cancellation);
        await new ChatResponder(Task(chat)).RespondAsync(ChatRequest(), Cancellation);

        var objects = new[] { day, chat }
            .SelectMany(openAi => FindObjects(openAi.Schema))
            .ToList();

        Assert.Equal(6, objects.Count);
        Assert.All(objects, schema =>
        {
            Assert.False(schema.GetProperty("additionalProperties").GetBoolean());
            Assert.Equal(
                schema.GetProperty("properties").EnumerateObject().Select(property => property.Name),
                schema.GetProperty("required").EnumerateArray().Select(name => name.GetString()));
        });
    }

    private static IEnumerable<JsonElement> FindObjects(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element
            .EnumerateObject()
            .SelectMany(property => FindObjects(property.Value))
            .Concat(
                element.TryGetProperty("type", out var type) &&
                type.ValueKind == JsonValueKind.String && type.GetString() == "object"
                    ? [element]
                    : []),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(FindObjects),
        _ => []
    };

    private static ChatRequest ChatRequest() => new(
        Goal.LoseWeight,
        [],
        ChatContext.Create(TestPlans.Proposal()),
        TestFoods.All,
        [new ChatTurn(ChatAuthor.User, "Hello"), new ChatTurn(ChatAuthor.Assistant, "Hi!")],
        "Swap the rice");

    private AiTask Task(FakeOpenAi openAi, string agentId = FakeOpenAi.AgentId, int timeoutSeconds = 30) => new(
        new AgentSessions(
            new HttpClient(openAi) { BaseAddress = new Uri("https://openai.test/v1/") },
            new LoggerFactory([_logs]).CreateLogger<AgentSessions>()),
        new AiTaskOptions { AgentId = agentId, TimeoutSeconds = timeoutSeconds });
}
