using Nutria.Application.Commons;
using Nutria.Application.Commons.Builders;

namespace Nutria.Application.Chats.Builders;

public class ChatMessageBuilder : EntityBuilder
{
    public required ChatAuthor Author { get; init; }
    public required string Text { get; init; }
    public SuggestedSwap? SuggestedSwap { get; private set; }
    public AiSource? Source { get; private set; }

    public static ChatMessageBuilder Create(ChatAuthor author, string text) => new() { Author = author, Text = text };

    public ChatMessageBuilder SetSuggestedSwap(SuggestedSwap? suggestedSwap)
    {
        SuggestedSwap = suggestedSwap;
        return this;
    }

    public ChatMessageBuilder SetSource(AiSource source)
    {
        Source = source;
        return this;
    }

    public ChatMessageBuilder SetUserId(Guid userId)
    {
        UserId = userId;
        return this;
    }

    public ChatMessageBuilder SetTimestamp(DateTimeOffset timestamp)
    {
        Timestamp = timestamp;
        return this;
    }
}
