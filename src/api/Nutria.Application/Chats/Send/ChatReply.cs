using Nutria.Application.Plans.Generate;

namespace Nutria.Application.Chats.Send;

public record ChatReply(ChatTopic Topic, string Text, ChatSwap? Swap);

public record ChatSwap(int ItemNumber, DraftItem Replacement);
