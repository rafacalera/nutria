using Marten;
using Nutria.Adapters.Commons;
using Nutria.Application.Chats;
using Nutria.Application.Chats.Ports;

namespace Nutria.Adapters.Chats;

public class ChatMessageRepository(IDocumentSession session)
    : Repository<ChatMessage>(session), IChatMessageRepository
{
    public async Task<IReadOnlyList<ChatMessage>> GetRecentAsync(
        Guid userId, int limit, CancellationToken cancellationToken)
    {
        var latest = await Session
            .Query<ChatMessage>()
            .Where(message => message.UserId == userId)
            .OrderByDescending(message => message.CreatedAt)
            .ThenBy(message => message.Author)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return [.. latest.Reverse()];
    }
}
