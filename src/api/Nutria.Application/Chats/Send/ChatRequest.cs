using Nutria.Application.Foods;
using Nutria.Application.Profiles;

namespace Nutria.Application.Chats.Send;

public record ChatRequest(
    Goal Goal,
    IReadOnlyList<Restriction> Restrictions,
    ChatContext Context,
    IReadOnlyList<Food> Foods,
    IReadOnlyList<ChatTurn> History,
    string Message);

public record ChatTurn(ChatAuthor Author, string Text);
