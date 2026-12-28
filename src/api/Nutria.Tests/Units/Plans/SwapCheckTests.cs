using Nutria.Application.Foods.Exceptions;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Swaps;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.Plans;

public class SwapCheckTests
{
    [Theory]
    [InlineData(1.5, 50)]
    [InlineData(0.5, -50)]
    public void Accepts_up_to_50_kcal_of_difference(double quantity, int difference)
    {
        var original = TestFoods.Balanced.Serve("unit", 1);
        var other = TestFoods.Balanced with { Code = "other" };

        var option = SwapCheck.Run(original, new DraftItem("other", "unit", (decimal)quantity), [other]);

        Assert.Equal(difference, option.CaloriesDifference);
    }

    [Theory]
    [InlineData("other", 1.51)]
    [InlineData("other", 0.49)]
    [InlineData("balanced", 1)]
    [InlineData("missing", 1)]
    public void Refuses_a_distant_repeated_or_unavailable_food(string code, double quantity)
    {
        var original = TestFoods.Balanced.Serve("unit", 1);
        var other = TestFoods.Balanced with { Code = "other" };

        var exception = Record.Exception(
            () => SwapCheck.Run(original, new DraftItem(code, "unit", (decimal)quantity), [TestFoods.Balanced, other]));

        Assert.IsType<SwapException>(exception);
    }

    [Fact]
    public void Refuses_an_unknown_measure()
    {
        var original = TestFoods.Rice.Serve("tablespoon", 4);

        var exception = Record.Exception(
            () => SwapCheck.Run(original, new DraftItem("balanced", "bucket", 1), TestFoods.All));

        Assert.IsType<FoodException>(exception);
    }
}
