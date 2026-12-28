using Nutria.Application.Foods.Ports;

namespace Nutria.Api.Apis;

public static class FoodApi
{
    public static IEndpointRouteBuilder MapFoodApi(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("foods", GetAllAsync);

        return routes;
    }

    private static async Task<IResult> GetAllAsync(IFoodRepository foods, CancellationToken cancellationToken)
    {
        var active = await foods.GetActiveAsync(cancellationToken);

        return Results.Ok(active.Select(food => new { food.Code, food.Name, food.Group, food.Unit, food.Per100, food.Measures }));
    }
}
