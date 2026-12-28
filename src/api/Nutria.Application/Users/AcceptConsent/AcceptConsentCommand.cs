using Nutria.Application.Commons.Commands;

namespace Nutria.Application.Users.AcceptConsent;

public record AcceptConsentCommand(
    string TextVersion,
    string UserName,
    string UserEmail,
    Guid UserId) : Command<ConsentOutput>(UserId);
