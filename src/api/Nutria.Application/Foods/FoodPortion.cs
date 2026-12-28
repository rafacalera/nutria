namespace Nutria.Application.Foods;

public record FoodPortion(
    string FoodCode,
    string Name,
    FoodGroup Group,
    string Measure,
    string MeasureLabel,
    decimal Quantity,
    decimal Amount,
    FoodUnit Unit,
    Nutrition Nutrition);
