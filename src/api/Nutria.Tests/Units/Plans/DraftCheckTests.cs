using Nutria.Application.Plans.Generate;
using Nutria.Application.Profiles;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.Plans;

public class DraftCheckTests
{
    private const int MinimumCalories = 1200;

    [Fact]
    public void Accepts_a_day_on_target()
    {
        var check = Run(lunchUnits: 10, dinnerUnits: 10);

        Assert.Empty(check.Problems);
        Assert.Equal(["Lunch", "Dinner"], check.Meals.Select(meal => meal.Name));
        Assert.Equal([new TimeOnly(12, 30), new TimeOnly(19, 30)], check.Meals.Select(meal => meal.Time));
        Assert.Equal(1000, check.Meals[0].Items.Single().Portion.Nutrition.Calories);
    }

    [Theory]
    [InlineData(10.5, 10.5)]
    [InlineData(9.5, 9.5)]
    public void Accepts_the_edge_of_the_day_tolerance(double lunch, double dinner)
    {
        Assert.Empty(Run(lunch, dinner).Problems);
    }

    [Theory]
    [InlineData(10.6, 10.5)]
    [InlineData(9.4, 9.5)]
    public void Rejects_day_calories_beyond_5_percent(double lunch, double dinner)
    {
        var problem = Assert.Single(Run(lunch, dinner).Problems);

        Assert.StartsWith("Day calories", problem);
    }

    [Fact]
    public void Rejects_a_meal_beyond_15_percent()
    {
        var problems = Run(lunchUnits: 11.6, dinnerUnits: 8.4).Problems;

        Assert.Equal(2, problems.Count);
        Assert.StartsWith("Lunch calories", problems[0]);
        Assert.StartsWith("Dinner calories", problems[1]);
    }

    [Fact]
    public void Rejects_macros_beyond_their_tolerance()
    {
        var targets = TestPlans.Targets with { Macros = new Macros(ProteinG: 134, CarbsG: 283, FatG: 53) };

        var problems = DraftCheck.Run(Draft(10, 10), TestFoods.All, targets, MinimumCalories).Problems;

        Assert.Equal(["Day protein", "Day carbs", "Day fat"], problems.Select(problem => problem.Split(" is ")[0]));
    }

    [Fact]
    public void Never_goes_below_the_minimum_even_inside_the_tolerance()
    {
        var problems = DraftCheck.Run(Draft(9.9, 10), TestFoods.All, TestPlans.Targets, minimumCalories: 2000).Problems;

        Assert.Contains(problems, problem => problem.Contains("minimum"));
    }

    [Fact]
    public void Rejects_foods_outside_the_allowed_list()
    {
        IReadOnlyList<DraftMeal> draft =
        [
            new(MealSlot.Lunch, [new DraftItem("balanced", "unit", 10)]),
            new(MealSlot.Dinner, [new DraftItem("plain-yogurt", "small pot", 1)])
        ];

        var problems = DraftCheck.Run(draft, [TestFoods.Balanced], TestPlans.Targets, MinimumCalories).Problems;

        Assert.Equal(["Dinner: food 'plain-yogurt' is not in the list."], problems);
    }

    [Fact]
    public void Rejects_an_unknown_measure_and_a_non_positive_quantity()
    {
        IReadOnlyList<DraftMeal> draft =
        [
            new(MealSlot.Lunch, [new DraftItem("balanced", "bucket", 10)]),
            new(MealSlot.Dinner, [new DraftItem("balanced", "unit", 0)])
        ];

        var problems = DraftCheck.Run(draft, TestFoods.All, TestPlans.Targets, MinimumCalories).Problems;

        Assert.Equal(2, problems.Count);
    }

    [Fact]
    public void Rejects_missing_repeated_and_empty_meals()
    {
        IReadOnlyList<DraftMeal> missing = [new(MealSlot.Lunch, [new DraftItem("balanced", "unit", 10)])];
        IReadOnlyList<DraftMeal> repeated = [missing[0], missing[0]];
        IReadOnlyList<DraftMeal> empty = [missing[0], new(MealSlot.Dinner, [])];

        Assert.All(
            new[] { missing, repeated, empty },
            draft => Assert.False(DraftCheck.Run(draft, TestFoods.All, TestPlans.Targets, MinimumCalories).Passed));
    }

    private static DraftCheck Run(double lunchUnits, double dinnerUnits) =>
        DraftCheck.Run(Draft(lunchUnits, dinnerUnits), TestFoods.All, TestPlans.Targets, MinimumCalories);

    private static IReadOnlyList<DraftMeal> Draft(double lunchUnits, double dinnerUnits) =>
    [
        new(MealSlot.Lunch, [new DraftItem("balanced", "unit", (decimal)lunchUnits)]),
        new(MealSlot.Dinner, [new DraftItem("balanced", "unit", (decimal)dinnerUnits)])
    ];
}
