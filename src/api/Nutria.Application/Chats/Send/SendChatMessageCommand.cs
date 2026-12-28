using Nutria.Application.Chats.Outputs;
using Nutria.Application.Commons.Commands;

namespace Nutria.Application.Chats.Send;

public record SendChatMessageCommand(string Text, ChatSubject Subject, Guid UserId)
    : Command<IReadOnlyList<ChatMessageOutput>>(UserId);
