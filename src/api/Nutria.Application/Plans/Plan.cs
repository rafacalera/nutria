using Nutria.Application.Commons;
using Nutria.Application.Commons.Aggregates;
using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Foods;
using Nutria.Application.Plans.Builders;
using Nutria.Application.Plans.Events;
using Nutria.Application.Plans.Exceptions;
using Nutria.Application.Profiles;

namespace Nutria.Application.Plans;

public class Plan : Entity
{
    private Plan()
    {
    }

    public Plan(PlanBuilder builder) : base(builder)
    {
        UserId = builder.UserId;
        ProfileId = builder.ProfileId;
        Type = PlanType.Daily;
        Status = PlanStatus.Proposal;
        Targets = builder.Targets;
        Source = builder.Source;
        Days = [new PlanDay(WeekPosition: null, builder.Meals)];

        RaiseEvent(new PlanProposed(Id, UserId, CreatedAt));
    }

    public Guid UserId { get; private set; }
    public Guid ProfileId { get; private set; }
    public PlanType Type { get; private set; }
    public PlanStatus Status { get; private set; }
    public DateOnly? ValidFrom { get; private set; }
    public DateOnly? ValidUntil { get; private set; }
    public Targets Targets { get; private set; } = null!;
    public AiSource Source { get; private set; } = null!;
    public IReadOnlyList<PlanDay> Days { get; private set; } = [];

    public IReadOnlyList<PlanMeal> GetMeals() => Days[0].Meals;

    public PlanItem GetItem(Guid itemId) => GetMealOf(itemId).Items.First(item => item.Id == itemId);

    public PlanMeal GetMealOf(Guid itemId) =>
        GetMeals().FirstOrDefault(meal => meal.Items.Any(item => item.Id == itemId)) ??
        throw new NotFoundException("This item is not in the plan.");

    public void Activate(DateOnly today, DateTimeOffset now)
    {
        if (Status != PlanStatus.Proposal)
            throw new PlanException("Only a proposal can be confirmed.");

        Status = PlanStatus.Active;
        ValidFrom = today;

        RaiseEvent(new PlanActivated(Id, UserId, now));
    }

    public void Close(DateOnly today)
    {
        if (Status == PlanStatus.Active)
            ValidUntil = today.AddDays(-1);

        Status = PlanStatus.Closed;
    }

    public Plan GetVersionToEdit(DateOnly today, DateTimeOffset now)
    {
        if (Status == PlanStatus.Closed)
            throw new PlanException("This plan is no longer in use.");

        if (Status == PlanStatus.Proposal || ValidFrom >= today)
            return this;

        var next = new Plan(
            PlanBuilder
                .Create(Targets, GetMeals(), Source)
                .SetProfileId(ProfileId)
                .SetUserId(UserId)
                .SetTimestamp(now));

        Close(today);
        next.Activate(today, now);

        return next;
    }

    public void EditMeal(Guid mealId, string name, TimeOnly time)
    {
        var meal = GetMeals().FirstOrDefault(meal => meal.Id == mealId) ??
            throw new NotFoundException("This meal is not in the plan.");

        var checkedName = MealSchedule.CheckName(name);
        MealSchedule.CheckTime(time, GetMeals().Where(other => other.Id != mealId).Select(other => other.Time));

        Replace(meal, meal with { Name = checkedName, Time = time });
    }

    public void ReplaceItem(Guid itemId, FoodPortion portion)
    {
        var meal = GetMealOf(itemId);

        Replace(meal, meal with
        {
            Items = [.. meal.Items.Select(item => item.Id == itemId ? item with { Portion = portion } : item)]
        });
    }

    private void Replace(PlanMeal current, PlanMeal next) =>
        Days = [Days[0] with
        {
            Meals = [.. GetMeals().Select(meal => meal == current ? next : meal).OrderBy(meal => meal.Time)]
        }];
}
