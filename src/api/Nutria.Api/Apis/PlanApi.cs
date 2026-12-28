using Nutria.Api.Authentication;
using Nutria.Application.Commons.Ports;
using Nutria.Application.Plans.Confirm;
using Nutria.Application.Plans.EditMeal;
using Nutria.Application.Plans.Generate;
using Nutria.Application.Plans.Outputs;
using Nutria.Application.Plans.Ports;
using Nutria.Application.Plans.SuggestSwaps;
using Nutria.Application.Plans.SwapItem;

namespace Nutria.Api.Apis;

public static class PlanApi
{
    public static IEndpointRouteBuilder MapPlanApi(this IEndpointRouteBuilder routes)
    {
        var proposal = routes.MapGroup("plans/proposal");
        proposal.MapPost("", GenerateAsync);
        proposal.MapGet("", GetProposalAsync);
        proposal.MapPut("meals/{mealId:guid}", EditMealAsync);
        proposal.MapPut("items/{itemId:guid}", SwapItemAsync);
        proposal.MapPost("items/{itemId:guid}/suggestions", SuggestSwapsAsync);
        proposal.MapPost("confirm", ConfirmAsync);

        return routes;
    }

    private static async Task<IResult> GenerateAsync(
        Principal principal, ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.SendAsync(new GeneratePlanCommand(principal.UserId), cancellationToken));

    private static async Task<IResult> GetProposalAsync(
        Principal principal, IPlanRepository plans, CancellationToken cancellationToken) =>
        Results.Ok(PlanOutput.Create(await plans.RequireProposalAsync(principal.UserId, cancellationToken)));

    private static async Task<IResult> EditMealAsync(
        Guid mealId,
        EditMealRequest request,
        Principal principal,
        ISender sender,
        CancellationToken cancellationToken) =>
        Results.Ok(await sender.SendAsync(
            new EditPlanMealCommand(mealId, request.Name, request.Time, principal.UserId), cancellationToken));

    private static async Task<IResult> SwapItemAsync(
        Guid itemId, DraftItem replacement, Principal principal, ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.SendAsync(
            new SwapPlanItemCommand(itemId, replacement, principal.UserId), cancellationToken));

    private static async Task<IResult> SuggestSwapsAsync(
        Guid itemId, Principal principal, ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.SendAsync(
            new SuggestPlanSwapsCommand(itemId, principal.UserId), cancellationToken));

    private static async Task<IResult> ConfirmAsync(
        Principal principal, ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.SendAsync(new ConfirmPlanCommand(principal.UserId), cancellationToken));
}
