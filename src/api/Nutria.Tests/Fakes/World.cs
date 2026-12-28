using Nutria.Application.Commons.Commands;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.DayLogs;
using Nutria.Application.DayLogs.Builders;
using Nutria.Application.Foods;
using Nutria.Application.Plans;
using Nutria.Application.Plans.Builders;
using Nutria.Application.Plans.Swaps;
using Nutria.Application.Profiles;
using Nutria.Application.Profiles.Builders;
using Nutria.Application.Users;
using Nutria.Application.Users.Builders;

namespace Nutria.Tests.Fakes;

/// <summary>Everything a handler needs, in memory, for one user who has given consent and saved a profile.</summary>
public class World
{
    public World(BodyProfile? body = null, params Restriction[] restrictions)
    {
        var session = new InMemorySession();
        Users = new InMemoryUserRepository(session);
        Profiles = new InMemoryProfileRepository(session);
        Plans = new InMemoryPlanRepository(session);
        Days = new InMemoryDayLogRepository(session);
        Messages = new InMemoryChatMessageRepository(session);
        Diet = new DietReader(Users, Profiles, Foods);

        User = new User(
            UserBuilder
                .Create()
                .SetUserId(TestPlans.UserId)
                .SetName("Ana")
                .SetEmail("ana@example.com")
                .SetTimestamp(TestPlans.Now));
        User.AcceptConsent("1", TestPlans.Now);
        Users.Saved[User.Id] = User;
        Profile = SaveProfile(body ?? Adult, TestPlans.Now, restrictions);
    }

    public static readonly BodyProfile Adult = new(
        Sex.Female, new DateOnly(1992, 5, 10), 168, 74, Goal.LoseWeight, ActivityLevel.Light);

    public ScriptedAi Ai { get; } = new();
    public RecordingSender Sender { get; } = new();
    public FixedTimeProvider Clock { get; } = new(TestPlans.Now);
    public InMemoryUserRepository Users { get; }
    public InMemoryProfileRepository Profiles { get; }
    public InMemoryPlanRepository Plans { get; }
    public InMemoryDayLogRepository Days { get; }
    public InMemoryChatMessageRepository Messages { get; }
    public InMemoryFoodRepository Foods { get; } = new([.. TestFoods.All, TestFoods.OliveOil, TestFoods.Pasta]);
    public DietReader Diet { get; }
    public User User { get; }
    public Profile Profile { get; private set; }

    public SwapFinder Swaps => new(Diet, Ai);

    public Profile SaveProfile(BodyProfile body, DateTimeOffset now, params Restriction[] restrictions)
    {
        Profile = new Profile(
            ProfileBuilder
                .Create(body)
                .SetRestrictions(restrictions)
                .SetMealsPerDay(4)
                .SetUserId(TestPlans.UserId)
                .SetTimestamp(now));
        Profiles.Saved[Profile.Id] = Profile;

        return Profile;
    }

    public Plan SaveProposal()
    {
        var template = TestPlans.Proposal();
        var plan = new Plan(
            PlanBuilder
                .Create(template.Targets, template.GetMeals(), template.Source)
                .SetProfileId(Profile.Id)
                .SetUserId(TestPlans.UserId)
                .SetTimestamp(TestPlans.Now));
        Plans.Saved[plan.Id] = plan;

        return plan;
    }

    public Plan SaveActivePlan(DateOnly since)
    {
        var plan = SaveProposal();
        plan.Activate(since, TestPlans.Now);

        return plan;
    }

    public DayLog SaveDay(Plan plan, DateOnly date)
    {
        var day = new DayLog(DayLogBuilder.Create(plan, date, TestPlans.Now));
        Days.Saved[day.Id] = day;

        return day;
    }

    public static Task<TOutput> RunAsync<TCommand, TOutput>(ICommandHandler<TCommand, TOutput> handler, TCommand command)
        where TCommand : Command<TOutput> =>
        handler.HandleAsync(command, TestContext.Current.CancellationToken);
}
