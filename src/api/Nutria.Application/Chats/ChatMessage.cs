using Nutria.Application.Chats.Builders;
using Nutria.Application.Chats.Exceptions;
using Nutria.Application.Commons;
using Nutria.Application.Commons.Aggregates;

namespace Nutria.Application.Chats;

public class ChatMessage : Entity
{
    private const int MaximumUserTextLength = 1000;

    private ChatMessage()
    {
    }

    public ChatMessage(ChatMessageBuilder builder) : base(builder)
    {
        UserId = builder.UserId;
        Author = builder.Author;
        Text = builder.Text.Trim();
        SuggestedSwap = builder.SuggestedSwap;
        Source = builder.Source;

        if (Text.Length == 0 || (Author == ChatAuthor.User && Text.Length > MaximumUserTextLength))
            throw new ChatException($"A message needs between 1 and {MaximumUserTextLength} characters.");
    }

    public Guid UserId { get; private set; }
    public ChatAuthor Author { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public SuggestedSwap? SuggestedSwap { get; private set; }
    public AiSource? Source { get; private set; }
}
