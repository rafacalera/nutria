namespace Nutria.Application.Users;

public record Consent(string TextVersion, DateTimeOffset AcceptedAt, DateTimeOffset? RevokedAt = null)
{
    public const string CurrentTextVersion = "1";
}
