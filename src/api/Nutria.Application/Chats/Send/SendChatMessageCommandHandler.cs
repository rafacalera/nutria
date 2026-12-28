using Nutria.Application.Chats.Builders;
using Nutria.Application.Chats.Outputs;
using Nutria.Application.Chats.Ports;
using Nutria.Application.Commons;
using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Commons.Extensions;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs.Ports;
using Nutria.Application.Foods;
using Nutria.Application.Plans.Ports;
using Nutria.Application.Plans.Swaps;

namespace Nutria.Application.Chats.Send;

public class SendChatMessageCommandHandler(
    ISender sender,
    IChatMessageRepository messages,
    IChatResponder responder,
    DietReader dietReader,
    IDayLogRepository days,
    IPlanRepository plans,
    TimeProvider timeProvider) : CommandHandler<SendChatMessageCommand, IReadOnlyList<ChatMessageOutput>>(sender)
{
    public const string MedicalAnswer =
        "I cannot assess symptoms, medicines, or health conditions. Please talk to a nutritionist or doctor. " +
        "I can still help with the meals in your plan.";

    public const string OffTopicAnswer = "I can only help with your meal plan, foods, and swaps.";

    private const int MaximumAttempts = 3;
    private const int HistoryLimit = 20;

    protected override async Task<(IReadOnlyList<ChatMessageOutput> Output, IReadOnlyList<Event> Events)> ExecuteAsync(
        SendChatMessageCommand command, CancellationToken cancellationToken)
    {
        var question = new ChatMessage(
            ChatMessageBuilder
                .Create(ChatAuthor.User, command.Text)
                .SetUserId(command.UserId)
                .SetTimestamp(timeProvider.GetUtcNow()));

        var diet = await dietReader.ReadAsync(command.UserId, cancellationToken);
        var context = await ReadContextAsync(command, cancellationToken);
        var history = await messages.GetRecentAsync(command.UserId, HistoryLimit, cancellationToken);

        var (text, swap, source) = await AnswerAsync(
            new ChatRequest(
                diet.Profile.Body.Goal,
                diet.Profile.Restrictions,
                context,
                diet.AllowedFoods,
                StartWithQuestion(history),
                question.Text),
            cancellationToken);
        await dietReader.RequireSameProfileAsync(diet, cancellationToken);

        var answer = new ChatMessage(
            ChatMessageBuilder
                .Create(ChatAuthor.Assistant, text)
                .SetSuggestedSwap(swap)
                .SetSource(source)
                .SetUserId(command.UserId)
                .SetTimestamp(timeProvider.GetUtcNow()));

        messages.Store(question);
        messages.Store(answer);
        await messages.SaveChangesAsync(cancellationToken);

        return ([ChatMessageOutput.Create(question), ChatMessageOutput.Create(answer)], []);
    }

    /// <summary>
    /// Two questions sent at the same time are stored before both answers, so the limit can cut the history between
    /// them. An answer without its question would only confuse the AI.
    /// </summary>
    private static IReadOnlyList<ChatTurn> StartWithQuestion(IReadOnlyList<ChatMessage> history) =>
        [.. history
            .SkipWhile(message => message.Author == ChatAuthor.Assistant)
            .Select(message => new ChatTurn(message.Author, message.Text))];

    private async Task<ChatContext> ReadContextAsync(
        SendChatMessageCommand command, CancellationToken cancellationToken)
    {
        if (command.Subject == ChatSubject.Proposal)
            return ChatContext.Create(await plans.RequireProposalAsync(command.UserId, cancellationToken));

        var day = await days.GetByDateAsync(command.UserId, timeProvider.GetToday(), cancellationToken) ??
            throw new NotFoundException("There is no plan in use yet.");

        return ChatContext.Create(day);
    }

    private async Task<(string Text, SuggestedSwap? Swap, AiSource Source)> AnswerAsync(
        ChatRequest request, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            var (reply, source) = await responder.RespondAsync(request, cancellationToken);

            if (reply is null)
                continue;

            if (reply.Topic == ChatTopic.Medical)
                return (MedicalAnswer, null, source);

            if (reply.Topic == ChatTopic.OffTopic)
                return (OffTopicAnswer, null, source);

            if (string.IsNullOrWhiteSpace(reply.Text))
                continue;

            if (reply.Swap is null)
                return (reply.Text, null, source);

            if (TryBuildSwap(request, reply.Swap) is { } swap)
                return (reply.Text, swap, source);
        }

        throw new UnavailableException("We could not answer this time. Try again.");
    }

    private static SuggestedSwap? TryBuildSwap(ChatRequest request, ChatSwap swap)
    {
        var item = request.Context.Items.FirstOrDefault(item => item.Number == swap.ItemNumber);
        if (item is null)
            return null;

        try
        {
            var option = SwapCheck.Run(item.Portion, swap.Replacement, request.Foods);

            return new SuggestedSwap(
                request.Context.Subject, request.Context.Date, item.ItemId, item.Portion, option.Portion,
                option.CaloriesDifference);
        }
        catch (EntityException)
        {
            return null;
        }
    }
}
