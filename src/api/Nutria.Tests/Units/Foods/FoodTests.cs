using Nutria.Application.Foods;
using Nutria.Application.Foods.Exceptions;
using Nutria.Application.Profiles;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.Foods;

public class FoodTests
{
    [Fact]
    public void Calculates_a_portion_from_the_household_measure()
    {
        var portion = TestFoods.Rice.Serve("tablespoon", 4);

        Assert.Equal(100, portion.Amount);
        Assert.Equal("tablespoons", portion.MeasureLabel);
        Assert.Equal(new Nutrition(128, new Macros(3, 28, 0)), portion.Nutrition);
    }

    [Theory]
    [InlineData(1, "tablespoon")]
    [InlineData(0.5, "tablespoon")]
    [InlineData(1.5, "tablespoons")]
    public void Labels_the_measure_by_quantity(double quantity, string label)
    {
        var portion = TestFoods.Rice.Serve("tablespoon", (decimal)quantity);

        Assert.Equal(label, portion.MeasureLabel);
    }

    [Theory]
    [InlineData("tablespoon", 0)]
    [InlineData("tablespoon", -1)]
    [InlineData("tablespoon", 101)]
    [InlineData("bucket", 1)]
    public void Rejects_an_invalid_portion(string measure, int quantity)
    {
        var exception = Record.Exception(() => TestFoods.Rice.Serve(measure, quantity));

        Assert.IsType<FoodException>(exception);
    }

    [Fact]
    public void Fits_only_when_no_allergen_is_restricted()
    {
        Assert.False(TestFoods.Yogurt.Fits([Restriction.Eggs, Restriction.Lactose]));
        Assert.True(TestFoods.Yogurt.Fits([Restriction.Eggs]));
        Assert.True(TestFoods.Rice.Fits([Restriction.Lactose]));
    }
}
