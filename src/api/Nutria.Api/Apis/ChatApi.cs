using Nutria.Api.Authentication;
using Nutria.Application.Chats;
using Nutria.Application.Chats.Outputs;
using Nutria.Application.Chats.Ports;
using Nutria.Application.Chats.Send;
using Nutria.Application.Commons.Ports;

namespace Nutria.Api.Apis;

public static class ChatApi
{
    private const int HistoryLimit = 100;

    public static IEndpointRouteBuilder MapChatApi(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("chat/messages", GetHistoryAsync);
        routes.MapPost("chat/messages", SendAsync);

        return routes;
    }

    private static async Task<IResult> GetHistoryAsync(
        Principal principal, IChatMessageRepository messages, CancellationToken cancellationToken)
    {
        var history = await messages.GetRecentAsync(principal.UserId, HistoryLimit, cancellationToken);

        return Results.Ok(history.Select(ChatMessageOutput.Create));
    }

    private static async Task<IResult> SendAsync(
        SendMessageRequest request, Principal principal, ISender sender, CancellationToken cancellationToken) =>
        Results.Ok(await sender.SendAsync(
            new SendChatMessageCommand(request.Text, request.Subject, principal.UserId), cancellationToken));

    private record SendMessageRequest(string Text, ChatSubject Subject);
}
