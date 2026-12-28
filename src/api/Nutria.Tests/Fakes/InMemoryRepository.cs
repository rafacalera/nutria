using Nutria.Application.Chats;
using Nutria.Application.Chats.Ports;
using Nutria.Application.Commons.Aggregates;
using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs;
using Nutria.Application.DayLogs.Ports;
using Nutria.Application.Foods;
using Nutria.Application.Foods.Ports;
using Nutria.Application.Plans;
using Nutria.Application.Plans.Ports;
using Nutria.Application.Profiles;
using Nutria.Application.Profiles.Ports;
using Nutria.Application.Users;
using Nutria.Application.Users.Ports;

namespace Nutria.Tests.Fakes;

/// <summary>Saves the changes of every repository that shares it, as one database session does.</summary>
public class InMemorySession
{
    private readonly List<Action> _pending = [];

    public void Add(Action change) => _pending.Add(change);

    public void SaveChanges()
    {
        _pending.ForEach(change => change());
        _pending.Clear();
    }
}

public abstract class InMemoryRepository<TEntity>(InMemorySession? session) : IRepository<TEntity>
    where TEntity : Entity
{
    private readonly InMemorySession _session = session ?? new InMemorySession();

    public Dictionary<Guid, TEntity> Saved { get; } = [];

    public Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Saved.GetValueOrDefault(id));

    public void Store(TEntity entity) => _session.Add(() => Saved[entity.Id] = entity);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        _session.SaveChanges();
        return Task.CompletedTask;
    }
}

public class InMemoryUserRepository(InMemorySession? session = null)
    : InMemoryRepository<User>(session), IUserRepository;

public class InMemoryProfileRepository(InMemorySession? session = null)
    : InMemoryRepository<Profile>(session), IProfileRepository
{
    public Task<Profile?> GetCurrentAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Saved.Values.Where(profile => profile.UserId == userId).MaxBy(profile => profile.CreatedAt));
}

public class InMemoryPlanRepository(InMemorySession? session = null)
    : InMemoryRepository<Plan>(session), IPlanRepository
{
    public Task<Plan?> GetProposalAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Latest(plan => plan.UserId == userId && plan.Status == PlanStatus.Proposal));

    public Task<Plan?> GetActiveAsync(Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(Latest(plan => plan.UserId == userId && plan.Status == PlanStatus.Active));

    public Task<Plan?> GetValidOnAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        Task.FromResult(Latest(plan =>
            plan.UserId == userId && plan.ValidFrom <= date && (plan.ValidUntil is null || plan.ValidUntil >= date)));

    private Plan? Latest(Func<Plan, bool> filter) => Saved.Values.Where(filter).MaxBy(plan => plan.CreatedAt);
}

public class InMemoryDayLogRepository(InMemorySession? session = null)
    : InMemoryRepository<DayLog>(session), IDayLogRepository
{
    public Task<DayLog?> GetByDateAsync(Guid userId, DateOnly date, CancellationToken cancellationToken) =>
        Task.FromResult(Saved.Values.SingleOrDefault(day => day.UserId == userId && day.Date == date));

    public Task<IReadOnlyList<DayLog>> GetHistoryAsync(Guid userId, int limit, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<DayLog>>(
            [.. Saved.Values.Where(day => day.UserId == userId).OrderByDescending(day => day.Date).Take(limit)]);
}

public class InMemoryChatMessageRepository(InMemorySession? session = null)
    : InMemoryRepository<ChatMessage>(session), IChatMessageRepository
{
    public Task<IReadOnlyList<ChatMessage>> GetRecentAsync(
        Guid userId, int limit, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ChatMessage>>(
            [.. Saved.Values.Where(message => message.UserId == userId).TakeLast(limit)]);
}

public class InMemoryFoodRepository(params Food[] foods) : IFoodRepository
{
    public Task<IReadOnlyList<Food>> GetActiveAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Food>>([.. foods.Where(food => !food.IsRetired)]);

    public Task<Food?> GetByCodeAsync(string code, CancellationToken cancellationToken) =>
        Task.FromResult(foods.SingleOrDefault(food => food.Code == code));
}
