using Nutria.Application.Chats;
using Nutria.Application.Chats.Builders;
using Nutria.Application.Chats.Exceptions;
using Nutria.Application.Chats.Outputs;
using Nutria.Application.Chats.Send;
using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Profiles;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.Chats;

public class SendChatMessageCommandHandlerTests
{
    private static readonly ChatReply ValidSwap = new(
        ChatTopic.Plan, "Try the ration.", new ChatSwap(1, new DraftItem("balanced", "unit", 1.3m)));

    [Fact]
    public async Task Saves_the_question_and_the_answer_with_its_source()
    {
        var world = WithOpenDay();

        var output = await SendAsync(world, " What is for dinner? ");

        Assert.Equal([(ChatAuthor.User, "What is for dinner?"), (ChatAuthor.Assistant, "Sure.")],
            output.Select(message => (message.Author, message.Text)));
        Assert.Equal(output.Select(message => message.Id), world.Messages.Saved.Keys);
        Assert.Equal("fake-model", world.Messages.Saved[output[1].Id].Source!.Model);
    }

    [Fact]
    public async Task Offers_a_swap_calculated_in_code()
    {
        var world = WithOpenDay();
        world.Ai.Replies[0] = ValidSwap;

        var swap = (await SendAsync(world))[1].SuggestedSwap!;

        var item = world.Days.Saved.Values.Single().Meals[0].Items[0];
        Assert.Equal((ChatSubject.Day, TestPlans.Today, item.Id), (swap.Subject, swap.Date, swap.ItemId));
        Assert.Equal(("balanced", 130, 2),
            (swap.Replacement.FoodCode, swap.Replacement.Nutrition.Calories, swap.CaloriesDifference));
    }

    [Theory]
    [InlineData(1, "dry-pasta", "handful", 0.5)]
    [InlineData(1, "balanced", "unit", 9)]
    [InlineData(99, "balanced", "unit", 1.3)]
    public async Task Asks_again_when_the_swap_is_invalid(int item, string code, string measure, double quantity)
    {
        var world = WithOpenDay();
        world.SaveProfile(World.Adult, TestPlans.Now.AddHours(1), Restriction.Gluten);
        world.Ai.Replies.Insert(
            0, new ChatReply(ChatTopic.Plan, "Try it.", new ChatSwap(item, new DraftItem(code, measure, (decimal)quantity))));

        var answer = (await SendAsync(world))[1];

        Assert.Equal((2, "Sure.", null), (world.Ai.ChatRequests.Count, answer.Text, answer.SuggestedSwap));
    }

    [Theory]
    [InlineData(ChatTopic.Medical, SendChatMessageCommandHandler.MedicalAnswer)]
    [InlineData(ChatTopic.OffTopic, SendChatMessageCommandHandler.OffTopicAnswer)]
    public async Task Replaces_medical_and_off_topic_answers_with_a_fixed_text(ChatTopic topic, string expected)
    {
        var world = WithOpenDay();
        world.Ai.Replies[0] = ValidSwap with { Topic = topic, Text = "Take 500 mg." };

        var answer = (await SendAsync(world))[1];

        Assert.Equal((expected, null), (answer.Text, answer.SuggestedSwap));
    }

    [Fact]
    public async Task Saves_nothing_when_the_ai_never_answers()
    {
        var world = WithOpenDay();
        world.Ai.Replies[0] = null;

        var exception = await Record.ExceptionAsync(() => SendAsync(world));

        Assert.IsType<UnavailableException>(exception);
        Assert.Equal(3, world.Ai.ChatRequests.Count);
        Assert.Empty(world.Messages.Saved);
    }

    [Fact]
    public async Task Talks_about_the_proposal_when_asked()
    {
        var world = new World();
        var proposal = world.SaveProposal();
        world.Ai.Replies[0] = ValidSwap;

        var swap = (await SendAsync(world, subject: ChatSubject.Proposal))[1].SuggestedSwap!;

        Assert.Equal((ChatSubject.Proposal, null, proposal.GetMeals()[0].Items[0].Id), (swap.Subject, swap.Date, swap.ItemId));
    }

    [Fact]
    public async Task Sends_previous_messages_as_history()
    {
        var world = WithOpenDay();
        await SendAsync(world, "First");

        await SendAsync(world, "Second");

        Assert.Equal(["First", "Sure."], world.Ai.ChatRequests[1].History.Select(turn => turn.Text));
    }

    [Fact]
    public async Task Starts_the_history_with_a_question()
    {
        var world = WithOpenDay();
        SaveMessage(world, ChatAuthor.Assistant, "Answer whose question is too old", minutesAgo: 3);
        SaveMessage(world, ChatAuthor.User, "Question", minutesAgo: 2);
        SaveMessage(world, ChatAuthor.Assistant, "Answer", minutesAgo: 1);

        await SendAsync(world);

        Assert.Equal(["Question", "Answer"], world.Ai.ChatRequests[0].History.Select(turn => turn.Text));
    }

    [Fact]
    public async Task Refuses_an_empty_or_too_long_message_before_calling_the_ai()
    {
        var world = WithOpenDay();

        Assert.IsType<ChatException>(await Record.ExceptionAsync(() => SendAsync(world, " ")));
        Assert.IsType<ChatException>(await Record.ExceptionAsync(() => SendAsync(world, new string('a', 1001))));
        Assert.Empty(world.Ai.ChatRequests);
    }

    [Fact]
    public async Task Saves_nothing_when_the_user_deletes_the_data_while_the_ai_works()
    {
        var world = WithOpenDay();
        world.Ai.WhileWorking = world.Profiles.Saved.Clear;

        var exception = await Record.ExceptionAsync(() => SendAsync(world));

        Assert.IsType<ConflictException>(exception);
        Assert.Empty(world.Messages.Saved);
    }

    private static void SaveMessage(World world, ChatAuthor author, string text, int minutesAgo)
    {
        var message = new ChatMessage(
            ChatMessageBuilder
                .Create(author, text)
                .SetUserId(TestPlans.UserId)
                .SetTimestamp(TestPlans.Now.AddMinutes(-minutesAgo)));
        world.Messages.Saved[message.Id] = message;
    }

    private static World WithOpenDay()
    {
        var world = new World();
        world.SaveDay(world.SaveActivePlan(TestPlans.Today), TestPlans.Today);

        return world;
    }

    private static Task<IReadOnlyList<ChatMessageOutput>> SendAsync(
        World world, string text = "Swap the rice", ChatSubject subject = ChatSubject.Day) => World.RunAsync(
        new SendChatMessageCommandHandler(
            world.Sender, world.Messages, world.Ai, world.Diet, world.Days, world.Plans, world.Clock),
        new SendChatMessageCommand(text, subject, TestPlans.UserId));
}
