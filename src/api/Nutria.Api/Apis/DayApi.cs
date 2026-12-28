using Nutria.Api.Authentication;
using Nutria.Application.Commons.Extensions;
using Nutria.Application.Commons.Ports;
using Nutria.Application.DayLogs;
using Nutria.Application.DayLogs.AddOffPlanMeal;
using Nutria.Application.DayLogs.AddWater;
using Nutria.Application.DayLogs.ChangeItem;
using Nutria.Application.DayLogs.EditMeal;
using Nutria.Application.DayLogs.Open;
using Nutria.Application.DayLogs.Outputs;
using Nutria.Application.DayLogs.Ports;
using Nutria.Application.DayLogs.RemoveOffPlanMeal;
using Nutria.Application.DayLogs.SetMealStatus;
using Nutria.Application.DayLogs.SuggestSwaps;
using Nutria.Application.DayLogs.SwapItem;
using Nutria.Application.DayLogs.UndoWater;
using Nutria.Application.Plans.Generate;

namespace Nutria.Api.Apis;

public static class DayApi
{
    private const int HistoryLimit = 60;

    public static IEndpointRouteBuilder MapDayApi(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("days", GetHistoryAsync);
        routes.MapPost("days/today/open", OpenTodayAsync);

        var day = routes.MapGroup("days/{date}");
        day.MapPost("open", OpenAsync);
        day.MapPut("meals/{mealId:guid}", EditMealAsync);
        day.MapPut("meals/{mealId:guid}/status", SetMealStatusAsync);
        day.MapPost("meals", AddOffPlanMealAsync);
        day.MapDelete("meals/{mealId:guid}", RemoveOffPlanMealAsync);
        day.MapPut("items/{itemId:guid}", ChangeItemAsync);
        day.MapPost("items/{itemId:guid}/suggestions", SuggestSwapsAsync);
        day.MapPost("items/{itemId:guid}/swap", SwapItemAsync);
        day.MapPost("water", AddWaterAsync);
        day.MapDelete("water/last", UndoWaterAsync);

        return routes;
    }

    private static async Task<IResult> GetHistoryAsync(
        Principal principal, IDayLogRepository days, CancellationToken cancellationToken)
    {
        var history = await days.GetHistoryAsync(principal.UserId, HistoryLimit, cancellationToken);

        return Results.Ok(history.Select(DaySummaryOutput.Create));
    }

    private static Task<IResult> OpenTodayAsync(
        Principal principal, ISender sender, TimeProvider timeProvider, CancellationToken cancellationToken) =>
        OpenAsync(timeProvider.GetToday(), principal, sender, cancellationToken);

    private static Task<IResult> OpenAsync(
        DateOnly date, Principal principal, ISender sender, CancellationToken cancellationToken) =>
        SendAsync(sender, new OpenDayCommand(date, principal.UserId), cancellationToken);

    private static Task<IResult> EditMealAsync(
        DateOnly date,
        Guid mealId,
        EditMealRequest request,
        Principal principal,
        ISender sender,
        CancellationToken cancellationToken) =>
        SendAsync(
            sender,
            new EditDayMealCommand(date, mealId, request.Name, request.Time, principal.UserId),
            cancellationToken);

    private static Task<IResult> SetMealStatusAsync(
        DateOnly date,
        Guid mealId,
        SetMealStatusRequest request,
        Principal principal,
        ISender sender,
        CancellationToken cancellationToken) =>
        SendAsync(
            sender, new SetMealStatusCommand(date, mealId, request.Status, principal.UserId), cancellationToken);

    private static Task<IResult> AddOffPlanMealAsync(
        DateOnly date,
        AddOffPlanMealRequest request,
        Principal principal,
        ISender sender,
        CancellationToken cancellationToken) =>
        SendAsync(
            sender,
            new AddOffPlanMealCommand(date, request.Name, request.Time, request.Items, principal.UserId),
            cancellationToken);

    private static Task<IResult> RemoveOffPlanMealAsync(
        DateOnly date, Guid mealId, Principal principal, ISender sender, CancellationToken cancellationToken) =>
        SendAsync(sender, new RemoveOffPlanMealCommand(date, mealId, principal.UserId), cancellationToken);

    private static Task<IResult> ChangeItemAsync(
        DateOnly date,
        Guid itemId,
        ChangeItemRequest request,
        Principal principal,
        ISender sender,
        CancellationToken cancellationToken) =>
        SendAsync(
            sender,
            new ChangeItemCommand(date, itemId, request.Eaten, request.Quantity, principal.UserId),
            cancellationToken);

    private static async Task<IResult> SuggestSwapsAsync(
        DateOnly date, Guid itemId, Principal principal, ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.SendAsync(
            new SuggestDaySwapsCommand(date, itemId, principal.UserId), cancellationToken));

    private static Task<IResult> SwapItemAsync(
        DateOnly date,
        Guid itemId,
        SwapItemRequest request,
        Principal principal,
        ISender sender,
        CancellationToken cancellationToken) =>
        SendAsync(
            sender,
            new SwapDayItemCommand(date, itemId, request.Replacement, request.Scope, principal.UserId),
            cancellationToken);

    private static Task<IResult> AddWaterAsync(
        DateOnly date,
        AddWaterRequest request,
        Principal principal,
        ISender sender,
        CancellationToken cancellationToken) =>
        SendAsync(sender, new AddWaterCommand(date, request.Ml, principal.UserId), cancellationToken);

    private static Task<IResult> UndoWaterAsync(
        DateOnly date, Principal principal, ISender sender, CancellationToken cancellationToken) =>
        SendAsync(sender, new UndoWaterCommand(date, principal.UserId), cancellationToken);

    private static async Task<IResult> SendAsync(
        ISender sender, DayCommand command, CancellationToken cancellationToken) =>
        Results.Ok(await sender.SendAsync(command, cancellationToken));

    private record SetMealStatusRequest(MealStatus Status);

    private record AddOffPlanMealRequest(string Name, TimeOnly Time, IReadOnlyList<DraftItem> Items);

    private record ChangeItemRequest(bool Eaten, decimal Quantity);

    private record SwapItemRequest(DraftItem Replacement, SwapScope Scope);

    private record AddWaterRequest(int Ml);
}
