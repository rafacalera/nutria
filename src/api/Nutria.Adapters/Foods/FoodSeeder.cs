using Marten;
using Marten.Schema;
using Nutria.Application.Foods;

namespace Nutria.Adapters.Foods;

public class FoodSeeder : IInitialData
{
    public async Task Populate(IDocumentStore store, CancellationToken cancellation)
    {
        await using var session = store.LightweightSession();

        var stored = await session.Query<Food>().ToListAsync(cancellation);
        session.Store<Food>(FoodSeedFile.Read().GetChanges(stored));

        await session.SaveChangesAsync(cancellation);
    }
}
