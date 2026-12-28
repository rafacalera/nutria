using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Foods;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Swaps;
using Nutria.Application.Profiles;
using Nutria.Tests.Fakes;

namespace Nutria.Tests.Units.Plans;

public class SwapFinderTests
{
    private static readonly FoodPortion Rice = TestFoods.Rice.Serve("tablespoon", 4);

    [Fact]
    public async Task Keeps_only_the_valid_options()
    {
        var world = new World(restrictions: Restriction.Gluten);
        world.Ai.Swaps[0] =
        [
            new DraftItem("dry-pasta", "handful", 0.5m),
            new DraftItem("balanced", "unit", 1.3m),
            new DraftItem("balanced", "unit", 1),
            new DraftItem("plain-yogurt", "small pot", 3)
        ];

        var options = await FindAsync(world);

        var option = Assert.Single(options);
        Assert.Equal(("balanced", 2), (option.Portion.FoodCode, option.CaloriesDifference));
        Assert.DoesNotContain(world.Ai.SwapRequests[0].Foods, food => food.Code == "dry-pasta");
    }

    [Fact]
    public async Task Gives_up_after_three_attempts_without_a_valid_option()
    {
        var world = new World();

        var exception = await Record.ExceptionAsync(() => FindAsync(world));

        Assert.IsType<UnavailableException>(exception);
        Assert.Equal(3, world.Ai.SwapRequests.Count);
    }

    private static Task<IReadOnlyList<SwapOption>> FindAsync(World world) =>
        world.Swaps.FindAsync(TestPlans.UserId, Rice, "Lunch", [Rice], TestContext.Current.CancellationToken);
}
