using Nutria.Application.Commons.Aggregates;
using Nutria.Application.Users.Builders;
using Nutria.Application.Users.Events;
using Nutria.Application.Users.Exceptions;

namespace Nutria.Application.Users;

public class User : Entity
{
    private User()
    {
    }

    public User(UserBuilder builder) : base(builder)
    {
        if (string.IsNullOrWhiteSpace(builder.Name) || string.IsNullOrWhiteSpace(builder.Email))
            throw new UserException("Name and email are required.");

        Name = builder.Name;
        Email = builder.Email;
    }

    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public IReadOnlyList<Consent> Consents { get; private set; } = [];

    public bool HasCurrentConsent() => GetCurrentConsent() is not null;

    public Consent? GetCurrentConsent() => Consents.SingleOrDefault(
        consent => consent.TextVersion == Consent.CurrentTextVersion && consent.RevokedAt is null);

    public void AcceptConsent(string textVersion, DateTimeOffset acceptedAt)
    {
        if (textVersion != Consent.CurrentTextVersion)
            throw new UserException(
                $"Consent must be given to the current text, version {Consent.CurrentTextVersion}.");

        if (HasCurrentConsent())
            return;

        Consents = [.. Consents, new Consent(textVersion, acceptedAt)];

        RaiseEvent(new ConsentAccepted(Id, textVersion, acceptedAt));
    }

    public void RevokeConsent(DateTimeOffset revokedAt)
    {
        var current = GetCurrentConsent();
        if (current is null)
            return;

        Consents = [.. Consents.Select(
            consent => consent == current ? consent with { RevokedAt = revokedAt } : consent)];

        RaiseEvent(new ConsentRevoked(Id, current.TextVersion, revokedAt));
    }
}
