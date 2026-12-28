using Nutria.Application.Profiles;

namespace Nutria.Tests.Units.Profiles;

public class TargetsTests
{
    private static readonly DateOnly Today = new(2026, 12, 28);

    private static readonly BodyProfile DocumentedExample = new(
        Sex.Female,
        BirthDate: new DateOnly(1992, 5, 10),
        HeightCm: 168,
        WeightKg: 74,
        Goal.LoseWeight,
        ActivityLevel.Light);

    [Fact]
    public void Calculates_the_documented_calorie_example()
    {
        var targets = Targets.Calculate(DocumentedExample, mealsPerDay: 4, Today);

        Assert.Equal(1600, targets.Calories);
    }

    [Theory]
    [InlineData(ActivityLevel.Sedentary, Goal.MaintainWeight, 2150)]
    [InlineData(ActivityLevel.Light, Goal.MaintainWeight, 2450)]
    [InlineData(ActivityLevel.Moderate, Goal.MaintainWeight, 2750)]
    [InlineData(ActivityLevel.Intense, Goal.MaintainWeight, 3050)]
    [InlineData(ActivityLevel.Moderate, Goal.LoseWeight, 2200)]
    [InlineData(ActivityLevel.Moderate, Goal.GainMuscle, 3050)]
    [InlineData(ActivityLevel.Moderate, Goal.EatBetter, 2750)]
    public void Adjusts_calories_to_activity_and_goal(ActivityLevel activity, Goal goal, int expected)
    {
        var man = new BodyProfile(Sex.Male, new DateOnly(1996, 1, 1), HeightCm: 180, WeightKg: 80, goal, activity);

        var targets = Targets.Calculate(man, mealsPerDay: 4, Today);

        Assert.Equal(expected, targets.Calories);
    }

    [Theory]
    [InlineData(Sex.Female, 1200)]
    [InlineData(Sex.Male, 1500)]
    public void Never_goes_below_the_minimum_calories(Sex sex, int expected)
    {
        var smallBody = new BodyProfile(
            sex, new DateOnly(1956, 1, 1), HeightCm: 150, WeightKg: 45, Goal.LoseWeight, ActivityLevel.Sedentary);

        var targets = Targets.Calculate(smallBody, mealsPerDay: 4, Today);

        Assert.Equal(expected, targets.Calories);
    }

    [Fact]
    public void Requires_35_ml_of_water_per_kg()
    {
        var targets = Targets.Calculate(DocumentedExample, mealsPerDay: 4, Today);

        Assert.Equal(2590, targets.WaterMl);
    }

    [Fact]
    public void Splits_the_documented_example_into_macros()
    {
        var targets = Targets.Calculate(DocumentedExample, mealsPerDay: 4, Today);

        Assert.Equal(new Macros(ProteinG: 118, CarbsG: 170, FatG: 50), targets.Macros);
    }

    [Theory]
    [InlineData(Goal.LoseWeight, 128)]
    [InlineData(Goal.MaintainWeight, 96)]
    [InlineData(Goal.GainMuscle, 144)]
    [InlineData(Goal.EatBetter, 96)]
    public void Sets_protein_by_goal_and_body_weight(Goal goal, int expectedProteinG)
    {
        var man = new BodyProfile(
            Sex.Male, new DateOnly(1996, 1, 1), HeightCm: 180, WeightKg: 80, goal, ActivityLevel.Moderate);

        var targets = Targets.Calculate(man, mealsPerDay: 4, Today);

        Assert.Equal(expectedProteinG, targets.Macros.ProteinG);
    }

    [Fact]
    public void Caps_protein_at_35_percent_of_the_calories()
    {
        var heavyWoman = new BodyProfile(
            Sex.Female, new DateOnly(1986, 1, 1), HeightCm: 160, WeightKg: 130, Goal.LoseWeight, ActivityLevel.Sedentary);

        var targets = Targets.Calculate(heavyWoman, mealsPerDay: 4, Today);

        Assert.Equal(1850, targets.Calories);
        Assert.Equal(new Macros(ProteinG: 162, CarbsG: 171, FatG: 58), targets.Macros);
    }

    public static TheoryData<int, MealSlot[], int[]> MealSplits => new()
    {
        { 2, [MealSlot.Lunch, MealSlot.Dinner], [800, 800] },
        { 3, [MealSlot.Breakfast, MealSlot.Lunch, MealSlot.Dinner], [400, 640, 560] },
        {
            4,
            [MealSlot.Breakfast, MealSlot.Lunch, MealSlot.AfternoonSnack, MealSlot.Dinner],
            [352, 528, 240, 480]
        },
        {
            5,
            [MealSlot.Breakfast, MealSlot.MorningSnack, MealSlot.Lunch, MealSlot.AfternoonSnack, MealSlot.Dinner],
            [320, 160, 480, 160, 480]
        },
        {
            6,
            [
                MealSlot.Breakfast, MealSlot.MorningSnack, MealSlot.Lunch,
                MealSlot.AfternoonSnack, MealSlot.Dinner, MealSlot.EveningSnack
            ],
            [320, 160, 400, 160, 400, 160]
        }
    };

    [Theory]
    [MemberData(nameof(MealSplits))]
    public void Splits_the_calories_across_the_meals_in_order(
        int mealsPerDay, MealSlot[] expectedSlots, int[] expectedCalories)
    {
        var targets = Targets.Calculate(DocumentedExample, mealsPerDay, Today);

        Assert.Equal(expectedSlots, targets.Meals.Select(meal => meal.Slot));
        Assert.Equal(expectedCalories, targets.Meals.Select(meal => meal.Calories));
    }

    [Fact]
    public void Splits_the_macros_with_the_same_percentages_as_the_calories()
    {
        var targets = Targets.Calculate(DocumentedExample, mealsPerDay: 4, Today);

        var lunch = targets.Meals.Single(meal => meal.Slot == MealSlot.Lunch);
        Assert.Equal(new Macros(ProteinG: 39, CarbsG: 56, FatG: 17), lunch.Macros);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    public void Rejects_a_number_of_meals_outside_2_to_6(int mealsPerDay)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Targets.Calculate(DocumentedExample, mealsPerDay, Today));
    }
}
