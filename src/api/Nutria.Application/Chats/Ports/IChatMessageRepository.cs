using Nutria.Application.Commons.Ports;

namespace Nutria.Application.Chats.Ports;

public interface IChatMessageRepository : IRepository<ChatMessage>
{
    /// <summary>Returns the latest messages, oldest first.</summary>
    Task<IReadOnlyList<ChatMessage>> GetRecentAsync(Guid userId, int limit, CancellationToken cancellationToken);
}
