namespace Nutria.Application.Foods.Ports;

public interface IFoodRepository
{
    Task<IReadOnlyList<Food>> GetActiveAsync(CancellationToken cancellationToken);

    Task<Food?> GetByCodeAsync(string code, CancellationToken cancellationToken);
}
