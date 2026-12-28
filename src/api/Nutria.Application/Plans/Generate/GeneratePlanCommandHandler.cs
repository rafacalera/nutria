using Nutria.Application.Commons;
using Nutria.Application.Commons.Events;
using Nutria.Application.Commons.Exceptions;
using Nutria.Application.Commons.Extensions;
using Nutria.Application.Commons.Handlers;
using Nutria.Application.Commons.Ports;
using Nutria.Application.Foods;
using Nutria.Application.Plans.Builders;
using Nutria.Application.Plans.Exceptions;
using Nutria.Application.Plans.Outputs;
using Nutria.Application.Plans.Ports;
using Nutria.Application.Profiles;

namespace Nutria.Application.Plans.Generate;

public class GeneratePlanCommandHandler(
    ISender sender,
    DietReader dietReader,
    IPlanRepository plans,
    IDayComposer composer,
    TimeProvider timeProvider) : CommandHandler<GeneratePlanCommand, PlanOutput>(sender)
{
    private const int MaximumAttempts = 3;

    protected override async Task<(PlanOutput Output, IReadOnlyList<Event> Events)> ExecuteAsync(
        GeneratePlanCommand command, CancellationToken cancellationToken)
    {
        var today = timeProvider.GetToday();
        var diet = await dietReader.ReadAsync(command.UserId, cancellationToken);
        if (PlanEligibility.Check(diet.Profile.Body, hasConsent: true, today) is { } block)
            throw new PlanBlockedException(block);

        var targets = Targets.Calculate(diet.Profile.Body, diet.Profile.MealsPerDay, today);
        var (meals, source) = await ComposeAsync(diet, targets, cancellationToken);
        await dietReader.RequireSameProfileAsync(diet, cancellationToken);

        var plan = new Plan(
            PlanBuilder
                .Create(targets, meals, source)
                .SetProfileId(diet.Profile.Id)
                .SetUserId(command.UserId)
                .SetTimestamp(timeProvider.GetUtcNow()));

        await StoreAsNewProposalAsync(plan, today, cancellationToken);

        return (PlanOutput.Create(plan), plan.GetEvents());
    }

    private async Task<(IReadOnlyList<PlanMeal> Meals, AiSource Source)> ComposeAsync(
        Diet diet, Targets targets, CancellationToken cancellationToken)
    {
        var minimumCalories = Targets.MinimumCalories(diet.Profile.Body.Sex);
        FailedDraft? previousAttempt = null;

        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            var answer = await composer.ComposeAsync(
                new DayRequest(
                    diet.Profile.Body.Goal, diet.Profile.Restrictions, targets, minimumCalories, diet.AllowedFoods,
                    previousAttempt),
                cancellationToken);
            if (answer.Value is null)
                continue;

            var check = DraftCheck.Run(answer.Value, diet.AllowedFoods, targets, minimumCalories);
            if (check.Passed)
                return (check.Meals, answer.Source);

            previousAttempt = new FailedDraft(answer.Value, check.Problems);
        }

        throw new UnavailableException("We could not build a plan that meets your targets. Try again.");
    }

    private async Task StoreAsNewProposalAsync(Plan plan, DateOnly today, CancellationToken cancellationToken)
    {
        if (await plans.GetProposalAsync(plan.UserId, cancellationToken) is { } previous)
        {
            previous.Close(today);
            plans.Store(previous);
        }

        plans.Store(plan);
        await plans.SaveChangesAsync(cancellationToken);
    }
}
