using System.Text.Json;
using Nutria.Adapters.Ai;
using Nutria.Application.Chats;
using Nutria.Application.Chats.Ports;
using Nutria.Application.Chats.Send;
using Nutria.Application.Commons;
using Nutria.Application.Plans.Generate;

namespace Nutria.Adapters.Chats;

public class ChatResponder(AiTask task) : IChatResponder
{
    private static readonly JsonElement Schema = JsonSchemas.Parse(
        $$"""
        {
          "type": "object",
          "properties": {
            "topic": { "type": "string", "enum": ["{{string.Join("\", \"", Enum.GetNames<ChatTopic>())}}"] },
            "text": { "type": "string" },
            "swap": {
              "anyOf": [
                {
                  "type": "object",
                  "properties": {
                    "itemNumber": { "type": "integer" },
                    "replacement": {{JsonSchemas.FoodItem}}
                  },
                  "required": ["itemNumber", "replacement"],
                  "additionalProperties": false
                },
                { "type": "null" }
              ]
            }
          },
          "required": ["topic", "text", "swap"],
          "additionalProperties": false
        }
        """);

    public Task<AiAnswer<ChatReply>> RespondAsync(ChatRequest request, CancellationToken cancellationToken) =>
        task.AskAsync<ChatReply>(Describe(request), Schema, cancellationToken);

    private static string Describe(ChatRequest request)
    {
        var context = request.Context;
        var items = string.Join('\n', context.Items.Select(item =>
            $"{item.Number}. {item.MealName} at {item.MealTime:HH\\:mm}: {PromptText.Describe(item.Portion)}" +
            (item.Eaten ? " (already eaten)" : string.Empty)));

        return
            $"""
            Goal: {request.Goal}
            Restrictions: {PromptText.Describe(request.Restrictions)}
            Daily targets: {context.Targets.Calories} kcal, {PromptText.Describe(context.Targets.Macros)}, water {context.Targets.WaterMl} ml
            Eaten so far today: {context.Eaten.Calories} kcal, {PromptText.Describe(context.Eaten.Macros)}, water {context.WaterMl} ml

            {(context.Subject == ChatSubject.Proposal ? "Proposed plan, not in use yet" : "Meals of today")}:
            {items}

            Food list (code | name | group | values per measure, P = protein, C = carbs, F = fat, in g):
            {PromptText.DescribeFoods(request.Foods)}

            Conversation so far:
            {DescribeHistory(request.History)}

            New message from the user:
            {request.Message}
            """;
    }

    private static string DescribeHistory(IReadOnlyList<ChatTurn> history) =>
        history.Count == 0 ? "none" : string.Join('\n', history.Select(turn => $"{turn.Author}: {turn.Text}"));
}
