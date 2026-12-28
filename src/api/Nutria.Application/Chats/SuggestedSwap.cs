using Nutria.Application.Foods;

namespace Nutria.Application.Chats;

public record SuggestedSwap(
    ChatSubject Subject,
    DateOnly? Date,
    Guid ItemId,
    FoodPortion Original,
    FoodPortion Replacement,
    int CaloriesDifference);
