using Nutria.Application.DayLogs;
using Nutria.Application.Foods;
using Nutria.Application.Plans;
using Nutria.Application.Profiles;

namespace Nutria.Application.Chats.Send;

public record ChatContext(
    ChatSubject Subject, DateOnly? Date, Targets Targets, Nutrition Eaten, int WaterMl, IReadOnlyList<ChatItem> Items)
{
    public static ChatContext Create(DayLog day) => new(
        ChatSubject.Day,
        day.Date,
        day.Targets,
        day.GetEaten(),
        day.GetWaterMl(),
        [.. day.Meals
            .SelectMany(meal => meal.Items.Select(item => (Meal: meal, Item: item)))
            .Select((entry, index) => new ChatItem(
                index + 1, entry.Item.Id, entry.Meal.Name, entry.Meal.Time, entry.Item.Portion, entry.Item.Eaten))]);

    public static ChatContext Create(Plan proposal) => new(
        ChatSubject.Proposal,
        Date: null,
        proposal.Targets,
        Nutrition.Zero,
        WaterMl: 0,
        [.. proposal
            .GetMeals()
            .SelectMany(meal => meal.Items.Select(item => (Meal: meal, Item: item)))
            .Select((entry, index) => new ChatItem(
                index + 1, entry.Item.Id, entry.Meal.Name, entry.Meal.Time, entry.Item.Portion, Eaten: false))]);
}
