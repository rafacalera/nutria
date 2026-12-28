using Nutria.Application.Chats.Send;
using Nutria.Application.Commons;

namespace Nutria.Application.Chats.Ports;

public interface IChatResponder
{
    Task<AiAnswer<ChatReply>> RespondAsync(ChatRequest request, CancellationToken cancellationToken);
}
