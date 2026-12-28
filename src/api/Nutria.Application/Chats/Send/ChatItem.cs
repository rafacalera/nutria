using Nutria.Application.Foods;

namespace Nutria.Application.Chats.Send;

public record ChatItem(int Number, Guid ItemId, string MealName, TimeOnly MealTime, FoodPortion Portion, bool Eaten);
