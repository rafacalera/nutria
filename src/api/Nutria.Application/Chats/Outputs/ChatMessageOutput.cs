namespace Nutria.Application.Chats.Outputs;

public record ChatMessageOutput(
    Guid Id, ChatAuthor Author, string Text, SuggestedSwap? SuggestedSwap, DateTimeOffset CreatedAt)
{
    public static ChatMessageOutput Create(ChatMessage message) =>
        new(message.Id, message.Author, message.Text, message.SuggestedSwap, message.CreatedAt);
}
