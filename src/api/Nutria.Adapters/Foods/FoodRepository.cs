using Marten;
using Nutria.Application.Foods;
using Nutria.Application.Foods.Ports;

namespace Nutria.Adapters.Foods;

public class FoodRepository(IDocumentSession session) : IFoodRepository
{
    public async Task<IReadOnlyList<Food>> GetActiveAsync(CancellationToken cancellationToken) =>
        await session
            .Query<Food>()
            .Where(food => !food.IsRetired)
            .OrderBy(food => food.Name)
            .ToListAsync(cancellationToken);

    public Task<Food?> GetByCodeAsync(string code, CancellationToken cancellationToken) =>
        session.LoadAsync<Food>(code, cancellationToken);
}
